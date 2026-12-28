# 04. Concurrent agents

Level: Advanced

## Goal

Ask several agents the same question at the same time and collect their answers.

## New words

- **Concurrent:** at the same time.

## Run it

In Visual Studio, right-click `04.ConcurrentAgents` in Solution Explorer, choose **Set as Startup Project**, and press **Ctrl+F5**.

Or use the command line, from the root of the repository:

```
dotnet run --project src/03-Advanced/04.ConcurrentAgents
```

Read [Program.cs](Program.cs) next to this page.

## How it works

```
         +-> Customer -----+
question +-> Accountant ---+-> all answers
         +-> SafetyExpert -+
```

- `BuildConcurrent` makes a workflow in which every agent gets the same question.
- The agents do not see the answers of the others, so they do not influence each other.
- `WorkflowOutputEvent` arrives when all agents are ready. It holds one answer from each agent.

The program takes about as long as the slowest agent, but you still pay for every agent.

Use this when the parts do not need each other. Use sequential agents when one needs the result of another.

## Try it yourself

Add an agent that looks at the idea as a competitor would. Does the program become much slower?

Try it first. If you are stuck, there is a [hint and the sample answer](../../../answers/03-Advanced/04.ConcurrentAgents/README.md).

## Next

Next lesson: [Advanced, 05. Handoff](../../03-Advanced/05.Handoff/README.md)

To read more: [Concurrent orchestration](https://learn.microsoft.com/en-us/agent-framework/workflows/orchestrations/concurrent)
