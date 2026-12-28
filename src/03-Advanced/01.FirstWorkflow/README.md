# 01. First workflow

Level: Advanced

## Goal

Build a program from steps that always run in the order you choose.

## New words

- **Workflow:** a set of connected steps. An agent decides for itself what to do next, but a workflow follows your plan.
- **Executor:** one step in a workflow.
- **Edge:** a connection that sends the result of one step to the next.
- **Event:** a message about something that happened in the workflow.

## Run it

In Visual Studio, right-click `01.FirstWorkflow` in Solution Explorer, choose **Set as Startup Project**, and press **Ctrl+F5**.

Or use the command line, from the root of the repository:

```
dotnet run --project src/03-Advanced/01.FirstWorkflow
```

Read [Program.cs](Program.cs) next to this page.

## How it works

```
"Hello, World!" -> Uppercase -> Reverse -> "!DLROW ,OLLEH"
```

- This workflow uses no language model, so you can see clearly how the steps connect.
- A small step can be a function, which `BindAsExecutor` turns into an executor.
- A step with its own state or services can be a class that inherits from `Executor<TInput, TOutput>`.
- The loop at the end prints one line for each completed step.

Use a workflow when you know the steps in advance. Use an agent when you do not.

## Try it yourself

Add a third step that puts three exclamation marks after the text.

Try it first. If you are stuck, there is a [hint and the sample answer](../../../answers/03-Advanced/01.FirstWorkflow/README.md).

## Next

Next lesson: [Advanced, 02. Sequential agents](../../03-Advanced/02.SequentialAgents/README.md)

To read more: [Workflows](https://learn.microsoft.com/en-us/agent-framework/get-started/workflows)
