# 08. Checkpoints

Level: Advanced

## Goal

Stop a workflow halfway and continue later, without repeating the finished steps.

## New words

- **Checkpoint:** a saved copy of the state of a workflow after a step.
- **Resume:** continue from a checkpoint.

## Run it

In Visual Studio, right-click `08.Checkpoints` in Solution Explorer, choose **Set as Startup Project**, and press **Ctrl+F5**.

Or use the command line, from the root of the repository:

```
dotnet run --project src/03-Advanced/08.Checkpoints
```

Use **Ctrl+F5** and not F5, because the first run fails on purpose and the debugger would stop there. Run the program twice:

1. The first run packs and pays, and then the power goes out.
2. The second run continues with shipping. It does not pay again.

A third run starts a new order.

Read [Program.cs](Program.cs) next to this page.

## How it works

- This workflow uses no language model, so you can see clearly what is saved.
- `FileSystemJsonCheckpointStore` keeps the checkpoints as files. `CheckpointManager` writes one after each step.
- `order-1001` is the name of this run. `GetLatestCheckpointAsync` uses it to find the last checkpoint.
- `ResumeStreamingAsync` continues from there. The workflow must have the same steps with the same names as before.

A checkpoint is saved after a step ends. If the power goes out during a step, that step runs again from its beginning. For a payment, that could mean paying twice, so a real payment step first checks whether the order is already paid.

Checkpoints contain the data of your workflow, so store them safely. Load only checkpoints that your own program wrote.

## Try it yourself

Make the `Pay` step fail instead of `Ship`. Which steps does the second run repeat?

Try it first. If you are stuck, there is a [hint and the sample answer](../../../answers/03-Advanced/08.Checkpoints/README.md).

## Next

Next lesson: [Capstone, 01. Support assistant](../../04-Capstone/01.SupportAssistant/README.md)

To read more: [Checkpoints](https://learn.microsoft.com/en-us/agent-framework/workflows/checkpoints)
