using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Shared;

IChatClient model = ModelClient.Create();

AIAgent writer = model.AsAIAgent(
    instructions: "You write a name and a one-sentence description for a new product. Improve them when the critic asks.",
    name: "Writer");

AIAgent critic = model.AsAIAgent(
    // New: the limit was 20 words.
    instructions: "You check the product text. If it is longer than 10 words or unclear, ask for one change. " +
        "If it is good, reply with only the word APPROVED.",
    name: "Critic");

// The manager decides who speaks next and when the chat ends.
Workflow workflow = AgentWorkflowBuilder
    .CreateGroupChatBuilderWith(agents => new ApprovalManager(agents) { MaximumIterationCount = 6 })
    .AddParticipants([writer, critic])
    .Build();

var input = new List<ChatMessage> { new(ChatRole.User, "A lamp that slowly gets brighter in the morning.") };
await using StreamingRun run = await InProcessExecution.RunStreamingAsync(workflow, input);
await run.TrySendMessageAsync(new TurnToken(emitEvents: true));

await foreach (WorkflowEvent workflowEvent in run.WatchStreamAsync())
{
    if (workflowEvent is WorkflowOutputEvent output && output.Is(out List<ChatMessage>? messages))
    {
        ChatMessage[] turns = [.. messages.Where(message => message.Role == ChatRole.Assistant)];
        foreach (ChatMessage message in turns)
        {
            Console.WriteLine($"[{message.AuthorName}] {message.Text}");
        }

        // New: count the turns, and say how the chat ended.
        bool approved = turns.LastOrDefault()?.Text.Contains("APPROVED") == true;
        Console.WriteLine($"{turns.Length} turns, {(approved ? "approved" : "stopped at the maximum")}");
    }
    else if (workflowEvent is WorkflowErrorEvent error)
    {
        Console.Error.WriteLine($"The workflow failed: {error.Exception?.Message}");
        Environment.ExitCode = 1;
    }
}

// "Round robin" means that the agents take turns in a fixed order. This manager also stops after an approval.
internal sealed class ApprovalManager(IReadOnlyList<AIAgent> agents) : RoundRobinGroupChatManager(agents)
{
    protected override async ValueTask<bool> ShouldTerminateAsync(
        IReadOnlyList<ChatMessage> history, CancellationToken cancellationToken = default)
    {
        bool approved = history.LastOrDefault() is { AuthorName: "Critic" } last && last.Text.Contains("APPROVED");

        // The base class checks the maximum number of turns.
        return approved || await base.ShouldTerminateAsync(history, cancellationToken);
    }
}
