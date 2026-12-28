# 03. MCP server

Level: Real systems

## Goal

Offer your tools to every AI program, and not only to your own agent.

## New words

- **MCP (Model Context Protocol):** a common language between AI programs and tools.
- **MCP server:** a program that offers tools.
- **MCP client:** a program that uses them, such as an agent, Visual Studio or Claude.

## Run it

In Visual Studio, right-click `03.McpServer` in Solution Explorer, choose **Set as Startup Project**, and press **Ctrl+F5**.

Or use the command line, from the root of the repository:

```
dotnet run --project src/05-Real-Systems/03.McpServer
```

The program starts a server and then uses it itself. After the answer, the server stays open. Press **Ctrl+C** to stop it.

Read [Program.cs](Program.cs) and [ShopTools.cs](ShopTools.cs) next to this page.

## How it works

Until now, each tool was a method in the same program as the agent. With MCP, the tools are in a server, and any AI program can use them.

1. `[McpServerTool]` marks a method as a tool, and `MapMcp` puts the server at `/mcp`.
2. The client knows only the address. `ListToolsAsync` asks the server which tools it has. The lines that start with `[mcp]` show them.
3. The agent gets these tools in the same way as its own tools. The line that starts with `[server]` shows that the method runs in the server.

**Safety on the side of the client:** `ReserveProduct` changes data, so this agent does not get it. `ReadOnly` is only a promise by the server. Connect only to servers that you trust. Their descriptions go to your model, so a bad server can try to give your agent instructions.

**Safety on the side of the server:** any program can call it, so each tool checks its values itself. `AllowedHosts` stops websites that try to reach the server through your browser. There is no sign-in, so keep this server on your own computer. The next lesson shows how to ask for a key.

To use the server from Visual Studio or another AI program, add an MCP server of the type HTTP with the address `http://localhost:5082/mcp`.

## Try it yourself

Let the server offer an agent as a tool, for example one that suggests what to pack for a trip.

Try it first. If you are stuck, there is a [hint and the sample answer](../../../answers/05-Real-Systems/03.McpServer/README.md).

## Next

Next lesson: [Real systems, 04. Backend API](../../05-Real-Systems/04.BackendApi/README.md)

To read more: [MCP tools in Agent Framework](https://learn.microsoft.com/en-us/agent-framework/agents/tools/local-mcp-tools) and the [MCP SDK for C#](https://csharp.sdk.modelcontextprotocol.io/)
