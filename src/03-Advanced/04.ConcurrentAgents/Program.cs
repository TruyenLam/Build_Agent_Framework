using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Shared;

IChatClient model = ModelClient.Create();

AIAgent[] reviewers =
[
    model.AsAIAgent("You are a customer. Say in one sentence what you like about the idea.", name: "Customer"),
    model.AsAIAgent("You are an accountant. Name the biggest cost of the idea in one sentence.", name: "Accountant"),
    model.AsAIAgent("You are a safety expert. Name the biggest risk of the idea in one sentence.", name: "SafetyExpert"),
];

// All agents get the same question and work at the same time.
Workflow workflow = AgentWorkflowBuilder.BuildConcurrent(reviewers);

var input = new List<ChatMessage> { new(ChatRole.User, "A shop that rents electric bikes to tourists.") };
await using StreamingRun run = await InProcessExecution.RunStreamingAsync(workflow, input);
await run.TrySendMessageAsync(new TurnToken(emitEvents: true));

await foreach (WorkflowEvent workflowEvent in run.WatchStreamAsync())
{
    // The output arrives when every agent is ready. It holds one answer from each agent.
    if (workflowEvent is WorkflowOutputEvent output && output.Is(out List<ChatMessage>? answers))
    {
        foreach (ChatMessage answer in answers.Where(message => message.Role == ChatRole.Assistant))
        {
            Console.WriteLine($"[{answer.AuthorName}] {answer.Text}");
        }
    }
    else if (workflowEvent is WorkflowErrorEvent error)
    {
        Console.Error.WriteLine($"The workflow failed: {error.Exception?.Message}");
        Environment.ExitCode = 1;
    }
}
