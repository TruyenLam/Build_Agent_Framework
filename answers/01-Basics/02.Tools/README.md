# Sample answer: 02. Tools

Lesson: [02.Tools](../../../src/01-Basics/02.Tools/README.md)

## Exercise

Add a second tool that returns the current time. Then ask the agent what time it is.

## Hint

Write a second method like `GetWeather`, but without a parameter. Give it a `[Description]`, and add it to the `tools` list. Does the agent still know what its tools are for? Look at the instructions.

## Answer

<details>
<summary>Show the answer</summary>

The complete program is in [Program.cs](Program.cs). The new parts have a comment that starts with "New".

1. `GetCurrentTime` returns the date and time as text. It has no parameters, so the model has nothing to choose.
2. The tool is in the `tools` list, next to the first one.
3. The instructions now also mention the time.

You never tell the program which tool belongs to which question. The model reads the descriptions and chooses. A model has no clock of its own, so without this tool it can only guess the time.

Run it from the root of the repository:

```
dotnet run --project answers/01-Basics/02.Tools
```

Look for a line like this one: `[tool] GetCurrentTime()`

</details>
