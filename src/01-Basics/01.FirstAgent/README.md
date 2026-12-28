# 01. First agent

Level: Basics

## Goal

Create an agent and ask it two questions.

## New words

- **Agent:** a language model with instructions, and later also tools and memory.
- **Instructions:** a text that tells the agent how to behave. It applies to every question.
- **Streaming:** showing the answer while the model is still writing it.

## Run it

In Visual Studio, right-click `01.FirstAgent` in Solution Explorer, choose **Set as Startup Project**, and press **Ctrl+F5**.

Or use the command line, from the root of the repository:

```
dotnet run --project src/01-Basics/01.FirstAgent
```

Read [Program.cs](Program.cs) next to this page.

## How it works

- `AsAIAgent` turns the model from the previous lesson into an agent.
- `RunAsync` waits for the whole answer.
- `RunStreamingAsync` gives you the answer in small pieces. Each `AgentResponseUpdate` is one piece.

## Try it yourself

Change the instructions so that the agent answers like a pirate.

Try it first. If you are stuck, there is a [hint and the sample answer](../../../answers/01-Basics/01.FirstAgent/README.md).

## Next

Next lesson: [Basics, 02. Tools](../../01-Basics/02.Tools/README.md)

To read more: [Your first agent](https://learn.microsoft.com/en-us/agent-framework/get-started/your-first-agent)
