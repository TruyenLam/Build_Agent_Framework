# Sample answer: 03. MCP server

Lesson: [03.McpServer](../../../src/05-Real-Systems/03.McpServer/README.md)

## Exercise

Let the server offer an agent as a tool, for example one that suggests what to pack for a trip.

## Hint

`AsAIFunction` makes a function from an agent, and `McpServerTool.Create` makes a tool from a function. The agent must exist before you build the server.

## Answer

<details>
<summary>Show the answer</summary>

The changes are in [Program.cs](Program.cs). The rest is the same as in the lesson.

1. `advisor` is a normal agent. Its name and description become the name and description of the tool.
2. `WithTools([advisorTool])` adds it to the server, next to the other tools.

The caller sees one more tool and does not know that a model is behind it. Each call costs money, and the server pays. So a server like this needs a key and a limit, as in [Backend API](../../../src/05-Real-Systems/04.BackendApi/README.md).

Run it from the root of the repository:

```
dotnet run --project answers/05-Real-Systems/03.McpServer
```

</details>
