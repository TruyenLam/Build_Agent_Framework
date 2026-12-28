# 01. Structured output

Level: Intermediate

## Goal

Turn a piece of text into data that your program can use.

## New words

- **Structured output:** an answer with a fixed shape, instead of free text.

## Run it

In Visual Studio, right-click `01.StructuredOutput` in Solution Explorer, choose **Set as Startup Project**, and press **Ctrl+F5**.

Or use the command line, from the root of the repository:

```
dotnet run --project src/02-Intermediate/01.StructuredOutput
```

Read [Program.cs](Program.cs) next to this page.

## How it works

- `Recipe`, at the bottom of the program, describes the data you want. The framework sends the shape and the descriptions to the model.
- `RunAsync<Recipe>` asks the model for an answer in that shape.
- `response.Result` converts the JSON answer to a `Recipe` object.

The values can still be wrong, so check them before you rely on them.

## Try it yourself

Use a text that does not mention the cooking time. What does the model put in `Minutes`?

Try it first. If you are stuck, there is a [hint and the sample answer](../../../answers/02-Intermediate/01.StructuredOutput/README.md).

## Next

Next lesson: [Intermediate, 02. Memory](../../02-Intermediate/02.Memory/README.md)

To read more: [Agents](https://learn.microsoft.com/en-us/agent-framework/concepts/agents/)
