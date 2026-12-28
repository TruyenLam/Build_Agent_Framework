# 05. Handoff

Level: Advanced

## Goal

Let one agent pass a question on to the colleague who knows the answer.

## New words

- **Handoff:** one agent gives the conversation to another agent, which then answers the user.

## Run it

In Visual Studio, right-click `05.Handoff` in Solution Explorer, choose **Set as Startup Project**, and press **Ctrl+F5**.

Or use the command line, from the root of the repository:

```
dotnet run --project src/03-Advanced/05.Handoff
```

Read [Program.cs](Program.cs) next to this page.

## How it works

- `WithHandoffs` says who may hand over to whom. Here the receptionist can choose the restaurant or housekeeping.
- The framework gives the receptionist one tool for each colleague. The description of the colleague tells the model when to use that tool.
- The chosen agent sees the conversation and answers the guest itself.

Each colleague has its own instructions, and could have its own tools. That keeps each agent small.

In [08. Background agents](../../02-Intermediate/08.BackgroundAgents/README.md), the main agent stays in charge and combines the results. With a handoff, the other agent takes over.

A model makes the choice, so it can choose wrong. Clear descriptions that do not overlap help most.

## Try it yourself

Add a colleague who knows about parking. Then ask something that nobody can answer, and see what happens.

Try it first. If you are stuck, there is a [hint and the sample answer](../../../answers/03-Advanced/05.Handoff/README.md).

## Next

Next lesson: [Advanced, 06. Group chat](../../03-Advanced/06.GroupChat/README.md)

To read more: [Handoff orchestration](https://learn.microsoft.com/en-us/agent-framework/workflows/orchestrations/handoff)
