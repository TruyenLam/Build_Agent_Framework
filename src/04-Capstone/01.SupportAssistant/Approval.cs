using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace SupportAssistant;

/// <summary>Runs the agent, and asks a person each time the agent wants to use a tool that needs approval.</summary>
internal static class Approval
{
    /// <summary>A model service is sometimes very slow. Stop waiting for one answer after this time.</summary>
    public static readonly TimeSpan MaximumWait = TimeSpan.FromSeconds(60);

    public static async Task<AgentResponse> RunAsync(AIAgent agent, string question, AgentSession session)
    {
        AgentResponse response = await SendAsync(new ChatMessage(ChatRole.User, question));

        while (GetRequests(response) is { Count: > 0 } requests)
        {
            List<AIContent> answers = [.. requests.Select(Ask)];
            response = await SendAsync(new ChatMessage(ChatRole.User, answers));
        }

        return response;

        // The time a person needs to answer does not count.
        async Task<AgentResponse> SendAsync(ChatMessage message)
        {
            using var limit = new CancellationTokenSource(MaximumWait);
            return await agent.RunAsync(message, session, cancellationToken: limit.Token);
        }
    }

    private static ToolApprovalResponseContent Ask(ToolApprovalRequestContent request)
    {
        var call = (FunctionCallContent)request.ToolCall;
        string values = string.Join(", ", (call.Arguments ?? new Dictionary<string, object?>()).Select(item => $"{item.Key}: {item.Value}"));

        // In a real shop, an employee answers this question and not the customer.
        Console.Write($"[shop] Allow {call.Name} ({values})? (y/n) ");
        bool allowed = Console.ReadLine()?.Trim().ToLowerInvariant() == "y";
        return request.CreateResponse(allowed, allowed ? null : "The shop said no. Do not try again. Tell the customer.");
    }

    private static List<ToolApprovalRequestContent> GetRequests(AgentResponse response) =>
        [.. response.Messages.SelectMany(message => message.Contents).OfType<ToolApprovalRequestContent>()];
}
