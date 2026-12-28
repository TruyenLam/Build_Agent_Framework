# 03. Conversations

Level: Basics

## Goal

Make an agent remember what you said before.

## New words

- **Session:** the history of one conversation.

## Run it

In Visual Studio, right-click `03.Conversations` in Solution Explorer, choose **Set as Startup Project**, and press **Ctrl+F5**.

Or use the command line, from the root of the repository:

```
dotnet run --project src/01-Basics/03.Conversations
```

Read [Program.cs](Program.cs) next to this page.

## How it works

A session keeps the history and sends it along with each new question.

- `CreateSessionAsync` starts an empty conversation. Pass the same session to each `RunAsync` call to continue it.
- Without the session, the agent does not know who Alice is.
- `SerializeSessionAsync` turns the session into JSON, which you can store in a file or a database. `DeserializeSessionAsync` restores it.

The history grows with every message, so long conversations become slower and cost more on paid services. A saved session contains everything the user wrote, so store it as carefully as other personal data.

## Try it yourself

Make a loop that reads questions with `Console.ReadLine()` until you type `exit`. You now have your own chat program.

Try it first. If you are stuck, there is a [hint and the sample answer](../../../answers/01-Basics/03.Conversations/README.md).

## Next

Next lesson: [Intermediate, 01. Structured output](../../02-Intermediate/01.StructuredOutput/README.md)

To read more: [Multi-turn conversations](https://learn.microsoft.com/en-us/agent-framework/get-started/multi-turn)
