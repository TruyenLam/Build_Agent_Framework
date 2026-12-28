using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Shared;

// Each folder in "skills" is one skill. At first the agent sees only its name and description.
var skills = new AgentSkillsProvider(
    Path.Combine(AppContext.BaseDirectory, "skills"),
    options: new AgentSkillsProviderOptions
    {
        // These skills are our own files, so the agent may read them without asking.
        DisableLoadSkillApproval = true,
        DisableReadSkillResourceApproval = true,
    });

AIAgent agent = ModelClient.Create()
    .AsAIAgent(new ChatClientAgentOptions
    {
        Name = "OfficeAgent",
        ChatOptions = new ChatOptions { Instructions = "You are a helpful office assistant." },
        AIContextProviders = [skills],
    })
    .AsBuilder()
    .Use(ShowToolCall)
    .Build();

// New: this question fits the second skill, in skills/meeting-invitation.
Console.WriteLine(await agent.RunAsync(
    "Write an invitation for a meeting about the new website, on Tuesday at 10 am in room 2. It takes 30 minutes."));

// Middleware from the previous lesson. Here it only shows which skill files the agent opens.
static ValueTask<object?> ShowToolCall(
    AIAgent agent, FunctionInvocationContext context,
    Func<FunctionInvocationContext, CancellationToken, ValueTask<object?>> next, CancellationToken cancellationToken)
{
    Console.WriteLine($"[skill] {context.Function.Name}: {string.Join(", ", context.Arguments.Values)}");
    return next(context, cancellationToken);
}
