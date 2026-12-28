# 08. Background agents

Level: Intermediate

## Goal

Let one agent give work to other agents, which work at the same time.

## New words

- **Background agent:** an agent that works on a task while the main agent continues.

## Run it

In Visual Studio, right-click `08.BackgroundAgents` in Solution Explorer, choose **Set as Startup Project**, and press **Ctrl+F5**.

Or use the command line, from the root of the repository:

```
dotnet run --project src/02-Intermediate/08.BackgroundAgents
```

Read [Program.cs](Program.cs) next to this page.

## How it works

- There are two experts, each with one clear job. The main agent sees their names and descriptions.
- `BackgroundAgentsProvider` gives the main agent tools to start a task, wait for it and read the result. The lines that start with `[guide]` show these calls.
- Starting a task does not wait for the answer, so both experts work at the same time.
- At the end, the main agent combines both results.

An expert sees only the text that the main agent sends it, not your conversation. The main agent decides itself which experts to use and in what order. If you already know the steps, use a workflow, which you will meet in the next lesson.

This costs more than one agent. Each expert calls the model, and the main agent calls it again for every step.

Background agents are experimental, so their code may change. The project file turns off the warning about that, `MAAI001`.

## Try it yourself

Add a third expert that knows the public transport of a city.

Try it first. If you are stuck, there is a [hint and the sample answer](../../../answers/02-Intermediate/08.BackgroundAgents/README.md).

## Next

Next lesson: [Advanced, 01. First workflow](../../03-Advanced/01.FirstWorkflow/README.md)

To read more: [Background agents](https://learn.microsoft.com/en-us/agent-framework/agents/background-agents)
