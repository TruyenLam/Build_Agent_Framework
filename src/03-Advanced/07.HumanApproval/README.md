# 07. Human approval in a workflow

Level: Advanced

## Goal

Pause a workflow until a person accepts the result or asks for a change.

## New words

- **Human in the loop:** a person takes part in the workflow at a fixed point.
- **Request port:** a step in which the workflow waits for an answer from outside.

## Run it

In Visual Studio, right-click `07.HumanApproval` in Solution Explorer, choose **Set as Startup Project**, and press **Ctrl+F5**.

Or use the command line, from the root of the repository:

```
dotnet run --project src/03-Advanced/07.HumanApproval
```

The program shows a draft. Type a change, such as `make it funnier`, or press **Enter** to accept it.

Read [Program.cs](Program.cs) next to this page.

## How it works

```
Writer -> Person -> Publish
  ^          |
  +- change -+
```

1. `WriteStep` asks an agent for a draft.
2. The request port sends the draft out of the workflow as a `RequestInfoEvent`, and the workflow waits.
3. Your program asks the person and calls `SendResponseAsync` with the review.
4. The two edges after the person have a condition. A change goes back to the writer, and an empty change goes on to `PublishStep`.

In [07. Tool approval](../../02-Intermediate/07.ToolApproval/README.md), the model decides when it needs a tool, and only then does a person see a question. Here the plan is fixed: nothing is published without a person.

The person can answer in the console here. In a real program, the question could go to a web page, and the answer could come a day later. For that, the workflow must survive a restart, which is the subject of the next lesson.

## Try it yourself

Let the workflow stop without publishing when the person types `cancel`.

Try it first. If you are stuck, there is a [hint and the sample answer](../../../answers/03-Advanced/07.HumanApproval/README.md).

## Next

Next lesson: [Advanced, 08. Checkpoints](../../03-Advanced/08.Checkpoints/README.md)

To read more: [Human in the loop](https://learn.microsoft.com/en-us/agent-framework/workflows/human-in-the-loop)
