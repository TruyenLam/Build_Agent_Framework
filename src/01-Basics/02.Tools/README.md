# 02. Tools

Level: Basics

## Goal

Give an agent a method that it can call.

## New words

- **Tool:** a C# method that the agent may call. A model cannot look up live data by itself.
- **Description:** a text in the `[Description]` attribute that tells the model what a tool is for.

## Run it

In Visual Studio, right-click `02.Tools` in Solution Explorer, choose **Set as Startup Project**, and press **Ctrl+F5**.

Or use the command line, from the root of the repository:

```
dotnet run --project src/01-Basics/02.Tools
```

Read [Program.cs](Program.cs) next to this page.

## How it works

1. The agent sends your question to the model, with the name and description of each tool.
2. The model replies that it wants to call `GetWeather` for Amsterdam.
3. The framework runs your method and sends the result back.
4. The model uses the result to write its answer.

The line that starts with `[tool]` shows the moment your method runs. If it is missing, the model answered without the tool. Small models sometimes do that, so run the program again.

The model chooses the values it passes to your method. Check them before you use a tool for anything important, such as deleting a file.

## Try it yourself

Add a second tool that returns the current time. Then ask the agent what time it is.

Try it first. If you are stuck, there is a [hint and the sample answer](../../../answers/01-Basics/02.Tools/README.md).

## Next

Next lesson: [Basics, 03. Conversations](../../01-Basics/03.Conversations/README.md)

To read more: [Add tools](https://learn.microsoft.com/en-us/agent-framework/get-started/add-tools)
