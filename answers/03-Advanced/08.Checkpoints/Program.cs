using Microsoft.Agents.AI.Workflows;
using Microsoft.Agents.AI.Workflows.Checkpointing;

// The checkpoints are files, so they are still there after the program stops.
const string OrderId = "order-1001";
DirectoryInfo folder = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "checkpoints"));

using (var store = new FileSystemJsonCheckpointStore(folder))
{
    CheckpointManager checkpoints = CheckpointManager.CreateJson(store);
    CheckpointInfo? latest = await checkpoints.GetLatestCheckpointAsync(OrderId);

    // The first run has no checkpoint. Its second step fails on purpose, as if the power goes out.
    bool powerFails = latest is null;
    var pack = new OrderStep("Pack");
    var pay = new OrderStep("Pay", powerFails); // New: this step fails now.
    var ship = new OrderStep("Ship");

    Workflow workflow = new WorkflowBuilder(pack)
        .AddEdge(pack, pay)
        .AddEdge(pay, ship)
        .WithOutputFrom(ship)
        .Build();

    Console.WriteLine(latest is null ? "Start a new order." : "Continue from the last checkpoint.");
    await using StreamingRun run = latest is null
        ? await InProcessExecution.RunStreamingAsync(workflow, "Order 1001:", checkpoints, OrderId)
        : await InProcessExecution.ResumeStreamingAsync(workflow, latest, checkpoints);

    await foreach (WorkflowEvent workflowEvent in run.WatchStreamAsync())
    {
        if (workflowEvent is SuperStepCompletedEvent { CompletionInfo.Checkpoint: not null })
        {
            Console.WriteLine("  (checkpoint saved)");
        }
        else if (workflowEvent is WorkflowOutputEvent output)
        {
            Console.WriteLine(output.Data);
        }
        else if (workflowEvent is WorkflowErrorEvent)
        {
            Console.WriteLine("The power went out. Run the program again to continue.");
            return;
        }
    }
}

// The order is complete, so the next run starts from the beginning.
folder.Delete(recursive: true);

internal sealed class OrderStep(string name, bool fails = false) : Executor<string, string>(name)
{
    public override ValueTask<string> HandleAsync(
        string message, IWorkflowContext context, CancellationToken cancellationToken = default)
    {
        if (fails)
        {
            throw new InvalidOperationException("The power went out.");
        }

        Console.WriteLine($"{Id} is done");
        return ValueTask.FromResult($"{message} {Id}");
    }
}
