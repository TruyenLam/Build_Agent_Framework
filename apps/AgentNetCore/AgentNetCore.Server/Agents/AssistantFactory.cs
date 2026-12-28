using System.Text.Json;
using AgentNetCore.Data;
using AgentNetCore.Security;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace AgentNetCore.Agents;

/// <summary>Builds the assistant for one user. The user decides which facts it knows and what its tools may do.</summary>
internal sealed class AssistantFactory(IChatClient model, AppDatabase database, ErpTools erp, ReportTeam team)
{
    private const int MaximumToolCalls = 15;

    private static readonly string s_folder = AppContext.BaseDirectory;

    /// <summary>These tools run only after the user has said yes.</summary>
    public static bool NeedsApproval(string tool) => tool == nameof(IssueTool.IssueMaterial);

    public AIAgent Create(User user)
    {
        int toolCalls = 0;
        var issues = new IssueTool(database, user);

        AITool[] tools =
        [
            AIFunctionFactory.Create(erp.FindProducts, name: nameof(erp.FindProducts)),
            AIFunctionFactory.Create(erp.FindMaterials, name: nameof(erp.FindMaterials)),
            AIFunctionFactory.Create(erp.FindOrders, name: nameof(erp.FindOrders)),
            AIFunctionFactory.Create(erp.GetBillOfMaterials, name: nameof(erp.GetBillOfMaterials)),
            AIFunctionFactory.Create(team.AskAnalyst, name: nameof(team.AskAnalyst)),
            AIFunctionFactory.Create(team.WriteReport, name: nameof(team.WriteReport)),
            new ApprovalRequiredAIFunction(AIFunctionFactory.Create(issues.IssueMaterial, name: nameof(issues.IssueMaterial))),
        ];

        var skills = new AgentSkillsProvider(Path.Combine(s_folder, "skills"), options: new AgentSkillsProviderOptions
        {
            DisableLoadSkillApproval = true,
            DisableReadSkillResourceApproval = true,
        });

        return model
            .AsAIAgent(new ChatClientAgentOptions
            {
                Name = "Assistant",
                ChatOptions = new ChatOptions
                {
                    Instructions = $"""
                        You help the employees of Heron Garments, a clothing factory. Today is 4 January 2027, and all money is in dollars. You talk to {user.Name}, who is {(user.IsManager ? "a manager" : "a member of the staff")}.
                        Use the tools for finished products, materials, orders, sales and production, and the documents for the rules of the factory.
                        Fabric and trims are different in each size and style, so never calculate a need yourself. Read it from the bill of materials.
                        Never invent a number, and never say that you did something that you did not do with a tool.
                        When the user wants to issue a material, find the exact name and the open quantity in the bill of materials, and then call the IssueMaterial tool at once. The program itself asks the user for a yes.
                        When the user tells you a lasting fact or preference about themselves, save it with the Remember tool.
                        Keep your answers brief. You may use Markdown. Give a report from the WriteReport tool in full, without changes.
                        """,
                    Tools = tools,
                },
                AIContextProviders = [new DocumentSearch(Path.Combine(s_folder, "documents")).CreateProvider(), new UserMemory(database, user), skills],
            })
            .AsBuilder()
            .Use(CheckToolCall)
            .Build();

        // Middleware: write down each tool call, and stop an agent that does not find an end.
        async ValueTask<object?> CheckToolCall(
            AIAgent agent, FunctionInvocationContext context,
            Func<FunctionInvocationContext, CancellationToken, ValueTask<object?>> next, CancellationToken cancellationToken)
        {
            if (Interlocked.Increment(ref toolCalls) > MaximumToolCalls)
            {
                return "Refused: too many tool calls. Answer with what you know.";
            }

            database.Execute(
                "INSERT INTO audit (at, user, tool, arguments) VALUES ($at, $user, $tool, $arguments)",
                ("$at", DateTime.UtcNow.ToString("O")), ("$user", user.Name), ("$tool", context.Function.Name),
                ("$arguments", JsonSerializer.Serialize(context.Arguments.ToDictionary(item => item.Key, item => item.Value?.ToString()))));
            return await next(context, cancellationToken);
        }
    }
}
