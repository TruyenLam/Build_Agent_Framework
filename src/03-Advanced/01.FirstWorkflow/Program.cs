using Microsoft.Agents.AI.Workflows;

// A workflow is a graph of steps called executors. This one needs no language model.
Func<string, string> toUpper = text => text.ToUpperInvariant();
var uppercase = toUpper.BindAsExecutor("Uppercase");
var reverse = new ReverseTextExecutor();

// The edge sends the output of the first executor to the second one.
Workflow workflow = new WorkflowBuilder(uppercase)
    .AddEdge(uppercase, reverse)
    .WithOutputFrom(reverse)
    .Build();

await using Run run = await InProcessExecution.RunAsync(workflow, "Hello, World!");

// Events tell you what happened inside the workflow.
foreach (WorkflowEvent workflowEvent in run.NewEvents)
{
    if (workflowEvent is ExecutorCompletedEvent completed)
    {
        Console.WriteLine($"{completed.ExecutorId}: {completed.Data}");
    }
}

// Use a class instead of a function when a step needs its own state or services.
internal sealed class ReverseTextExecutor() : Executor<string, string>("Reverse")
{
    public override ValueTask<string> HandleAsync(
        string message, IWorkflowContext context, CancellationToken cancellationToken = default)
        => ValueTask.FromResult(string.Concat(message.Reverse()));
}
