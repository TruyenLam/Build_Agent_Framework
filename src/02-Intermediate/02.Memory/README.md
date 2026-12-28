# 02. Memory

Level: Intermediate

## Goal

Let an agent remember facts about you in every conversation, even after you close the program.

## New words

- **Memory:** facts that an agent keeps from one conversation to the next. A session holds only one conversation.
- **Context provider:** a class that gives the agent extra information or tools before each answer.

## Run it

In Visual Studio, right-click `02.Memory` in Solution Explorer, choose **Set as Startup Project**, and press **Ctrl+F5**.

Or use the command line, from the root of the repository:

```
dotnet run --project src/02-Intermediate/02.Memory
```

Run it twice. The second time, the agent knows you are a vegetarian from the start.

Read [Program.cs](Program.cs) next to this page.

## How it works

1. You tell the agent that you are a vegetarian. The model calls the `Remember` tool, which saves the fact in `memory.json`. The line that starts with `[memory]` shows that moment.
2. The second conversation has a new session, so the agent cannot see the first one.
3. Before each answer, the framework calls `ProvideAIContextAsync`. `FactMemory` reads the file and adds the facts to the instructions.

If the `[memory]` line is missing, the model did not save the fact. Run the program again.

`FactMemory` keeps one file for one person. All sessions share the same context provider, so a program with several users must save the facts of each user separately.

The file contains personal facts, so store it safely. Also remember that the agent reads these facts with every question. If someone can save a false fact or a hidden instruction, it affects all later conversations.

To start again, delete `memory.json`. The program prints where it is.

## Try it yourself

Add a second tool, `Forget`, that removes a fact. Then tell the agent that you eat meat again.

Try it first. If you are stuck, there is a [hint and the sample answer](../../../answers/02-Intermediate/02.Memory/README.md).

## Next

Next lesson: [Intermediate, 03. Agent harness](../../02-Intermediate/03.AgentHarness/README.md)

To read more: [Memory and persistence](https://learn.microsoft.com/en-us/agent-framework/get-started/memory) and [context providers](https://learn.microsoft.com/en-us/agent-framework/concepts/agents/conversations/context-providers)
