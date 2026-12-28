using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Shared;

IChatClient model = ModelClient.Create();

AIAgent writer = model.AsAIAgent(
    instructions: "Write one short advertising slogan for the product the user describes.",
    name: "Writer");

AIAgent reviewer = model.AsAIAgent(
    instructions: "Improve the slogan you are given. Reply with the improved slogan only.",
    name: "Reviewer");

// Each agent sees the conversation so far, including the previous agent's answer.
Workflow workflow = AgentWorkflowBuilder.BuildSequential([writer, reviewer]);

var input = new List<ChatMessage> { new(ChatRole.User, "A water bottle that keeps drinks cold for two days.") };
await using StreamingRun run = await InProcessExecution.RunStreamingAsync(workflow, input);

// Agents wait for a turn token, so they can collect several messages before they answer.
await run.TrySendMessageAsync(new TurnToken(emitEvents: true));

string? currentAgent = null;
await foreach (WorkflowEvent workflowEvent in run.WatchStreamAsync())
{
    if (workflowEvent is AgentResponseUpdateEvent response)
    {
        if (response.Update.AuthorName != currentAgent)
        {
            currentAgent = response.Update.AuthorName;
            Console.Write($"{Environment.NewLine}[{currentAgent}] ");
        }

        Console.Write(response.Update.Text);
    }
    else if (workflowEvent is WorkflowErrorEvent error)
    {
        Console.Error.WriteLine($"The workflow failed: {error.Exception?.Message}");
        Environment.ExitCode = 1;
    }
}

Console.WriteLine();
