# 03. Agent harness

Level: Intermediate

## Goal

Give an agent a bigger task. It makes a plan, waits for your approval, and then does the work.

## New words

- **Harness:** a ready-made set of tools and instructions around a model that helps it finish longer tasks.
- **Mode:** the way the agent works at this moment. This lesson has two: plan and execute.

## Run it

In Visual Studio, right-click `03.AgentHarness` in Solution Explorer, choose **Set as Startup Project**, and press **Ctrl+F5**.

Or use the command line, from the root of the repository:

```
dotnet run --project src/02-Intermediate/03.AgentHarness
```

When the program shows the plan, press **Enter** to accept it.

Read [Program.cs](Program.cs) next to this page.

## How it works

- `AsHarnessAgent` makes an agent that already has a to-do list and modes. In the earlier lessons, you added each tool yourself.
- In plan mode, the agent puts the steps on its to-do list. The list is part of the session, and `TodoProvider` lets your program read it.
- `SetModeAsync` switches the agent to execute mode after you accept the plan. The agent has no tool to do that itself, because `DisableModeSetTool` is `true`.
- In execute mode, the agent does the steps and marks each one as complete.

An agent can only do what its tools allow. This one has no tool to book a table or buy food, so all its work is text. When we first tested this lesson, the model still wrote that it had made a reservation. That is why the instructions now say what it cannot do. A checked box only means that the model says it is done.

A mode is an instruction, not a lock. A model can ignore it, so use your own code to protect anything important.

The harness can do more, such as write files, search the web and use skills. This lesson turns off the extras it does not need.

A harness sends long instructions and often calls the model several times for one task, so it costs more than a simple agent.

## Try it yourself

Plan something of your own, such as a weekend trip. Then let the person type a change to the plan, and send it to the agent before you switch to execute mode.

Try it first. If you are stuck, there is a [hint and the sample answer](../../../answers/02-Intermediate/03.AgentHarness/README.md).

## Next

Next lesson: [Intermediate, 04. Answers from your own documents (RAG)](../../02-Intermediate/04.Rag/README.md)

To read more: [Agent harness](https://learn.microsoft.com/en-us/agent-framework/get-started/harness) and [planning and to-do lists](https://learn.microsoft.com/en-us/agent-framework/agents/planning-and-todos)
