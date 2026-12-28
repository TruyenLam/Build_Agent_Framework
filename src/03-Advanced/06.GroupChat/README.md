# 06. Group chat

Level: Advanced

## Goal

Let two agents discuss a text until it is good enough.

## New words

- **Group chat:** a conversation in which several agents take turns and see all messages.
- **Manager:** the code that decides who speaks next and when the chat ends.

## Run it

In Visual Studio, right-click `06.GroupChat` in Solution Explorer, choose **Set as Startup Project**, and press **Ctrl+F5**.

Or use the command line, from the root of the repository:

```
dotnet run --project src/03-Advanced/06.GroupChat
```

Read [Program.cs](Program.cs) next to this page.

## How it works

- `RoundRobinGroupChatManager` lets the agents speak in a fixed order: writer, critic, writer, and so on.
- `ApprovalManager` adds one rule: stop when the critic says APPROVED.
- `MaximumIterationCount` ends the chat after six turns, even without approval. Always set a maximum. Two agents can go on for a long time, and every turn costs money.

In a sequence, each agent speaks once. Choose a group chat when the agents need several rounds.

An approval by an agent is an opinion of a model, not proof. If the text matters, let a person decide, as in the next lesson.

## Try it yourself

Make the critic stricter, for example with at most ten words. How many turns do the agents need now?

Try it first. If you are stuck, there is a [hint and the sample answer](../../../answers/03-Advanced/06.GroupChat/README.md).

## Next

Next lesson: [Advanced, 07. Human approval in a workflow](../../03-Advanced/07.HumanApproval/README.md)

To read more: [Group chat orchestration](https://learn.microsoft.com/en-us/agent-framework/workflows/orchestrations/group-chat)
