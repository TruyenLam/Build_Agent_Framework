# 02. Sequential agents

Level: Advanced

## Goal

Let one agent write a text and another agent improve it.

## New words

- **Sequential:** one after the other.
- **Turn token:** a signal that tells the agents to start.

## Run it

In Visual Studio, right-click `02.SequentialAgents` in Solution Explorer, choose **Set as Startup Project**, and press **Ctrl+F5**.

Or use the command line, from the root of the repository:

```
dotnet run --project src/03-Advanced/02.SequentialAgents
```

Read [Program.cs](Program.cs) next to this page.

## How it works

- Two agents with one clear job each are easier to understand and change than one agent with many instructions.
- `BuildSequential` makes a workflow in which the agents run one after the other. The reviewer sees the request and the writer's answer.
- Until the turn token arrives, the agents only collect messages.
- `AgentResponseUpdateEvent` carries a piece of text and the name of the agent that wrote it.

Each agent asks the model separately, so two agents take longer than one and cost more on paid services.

## Try it yourself

Add a third agent that translates the slogan into your own language.

Try it first. If you are stuck, there is a [hint and the sample answer](../../../answers/03-Advanced/02.SequentialAgents/README.md).

## Next

Next lesson: [Advanced, 03. Hosting](../../03-Advanced/03.Hosting/README.md)

To read more: [Sequential orchestration](https://learn.microsoft.com/en-us/agent-framework/workflows/orchestrations/sequential)
