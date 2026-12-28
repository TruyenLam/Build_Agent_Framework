# AgentNetCore

A complete application that uses what the course teaches: an assistant for the employees of Heron Garments, a made-up clothing factory. It works like a small ERP system: it knows the orders, the fabric and trims, and the finished goods.

![A question to the assistant, and fabric that waits for a yes before it leaves the stock](screenshot.jpg)

- **The server** is C#. It holds the agents, the data, the rules and the API.
- **The user interface** uses [assistant-ui](https://www.assistant-ui.com/), a library for chat windows. The library is written for React, so this part is TypeScript. It is small, and it only shows what the server sends.

## New words

- **ERP (enterprise resource planning):** the program of a company for orders, stock, production and money.
- **Trims:** everything in a garment that is not fabric, such as buttons, zippers and labels.
- **Bill of materials:** the list of fabric and trims for a product, and how much of each it needs.
- **Issue a material:** give it from the warehouse to production.
- **React:** a library for user interfaces in the browser.
- **TypeScript:** JavaScript with types. It looks familiar if you know C#.
- **Node.js:** the program that builds the user interface. You do not need it to run the finished application.
- **npm:** the package manager of Node.js, like NuGet for .NET.

## Run it

You need the [API key](../../docs/setup.md) from the course, and [Node.js](https://nodejs.org/) version 22.12 or newer. The lessons do not need Node.js.

1. Build the user interface. You do this once, and again after each change to it. In PowerShell, from the root of the repository:

   ```
   cd apps/AgentNetCore/AgentNetCore.Web
   npm install
   npm run build
   ```

2. Start the server. In Visual Studio, right-click `AgentNetCore.Server`, choose **Set as Startup Project**, and press **Ctrl+F5**. Or use the command line, from the root of the repository:

   ```
   dotnet run --project apps/AgentNetCore/AgentNetCore.Server
   ```

3. Open `http://localhost:5090` and choose a person.

Then try these:

- "Which materials are too low?"
- "Please issue the fabric for order 1001." The assistant reads the bill of materials and waits for your decision.
- "Issue 400 metres of fabric for order 1001." Try it as Mia and then as Noah. The order needs only 374 metres, and only a manager may issue more.
- "Which sewing line uses too much fabric, and since when?"
- "Why did revenue fall in autumn 2026?"
- "Write a report about sales in 2026." This takes up to a minute.
- "I like short answers." Start a new conversation and look at the answers.
- "Write an email to Marlow and Pine about order 1002."

## How it works

```
browser -- /api/chat --> ChatService --> assistant --> tools --> SQLite, DuckDB
        <-- events ----                     |
                                            +--> analyst, writer, reviewer
other AI programs -- /mcp --> ErpTools
```

1. The browser sends a message to `/api/chat`.
2. [ChatService](AgentNetCore.Server/Chat/ChatService.cs) loads the conversation and runs the assistant.
3. Each piece of text and each tool goes to the browser as an event.
4. At the end, the server saves the conversation. If you stop an answer, the server does not save it.

Every part comes from a lesson:

| Part | Lesson | Code |
|---|---|---|
| Tools for orders, materials and finished goods | [Tools](../../src/01-Basics/02.Tools/README.md) | [ErpTools.cs](AgentNetCore.Server/Agents/ErpTools.cs) |
| Saved conversations | [Conversations](../../src/01-Basics/03.Conversations/README.md) | [ConversationStore.cs](AgentNetCore.Server/Chat/ConversationStore.cs) |
| The title of a conversation | [Structured output](../../src/02-Intermediate/01.StructuredOutput/README.md) | [ChatService.cs](AgentNetCore.Server/Chat/ChatService.cs) |
| Facts about the user | [Memory](../../src/02-Intermediate/02.Memory/README.md) | [UserMemory.cs](AgentNetCore.Server/Agents/UserMemory.cs) |
| The rules of the factory | [RAG](../../src/02-Intermediate/04.Rag/README.md) | [DocumentSearch.cs](AgentNetCore.Server/Agents/DocumentSearch.cs) |
| A log of all tool calls, and a limit | [Middleware](../../src/02-Intermediate/05.Middleware/README.md) | [AssistantFactory.cs](AgentNetCore.Server/Agents/AssistantFactory.cs) |
| Emails in the style of the factory | [Agent Skills](../../src/02-Intermediate/06.AgentSkills/README.md) | [SKILL.md](AgentNetCore.Server/skills/customer-email/SKILL.md) |
| A yes before material leaves the stock | [Tool approval](../../src/02-Intermediate/07.ToolApproval/README.md) | [ChatService.cs](AgentNetCore.Server/Chat/ChatService.cs) |
| Three agents that write a report | [Sequential agents](../../src/03-Advanced/02.SequentialAgents/README.md) | [ReportTeam.cs](AgentNetCore.Server/Agents/ReportTeam.cs) |
| The factory database | [Database](../../src/05-Real-Systems/01.Database/README.md) | [AppDatabase.cs](AgentNetCore.Server/Data/AppDatabase.cs) |
| Two years of sales and production | [Data analysis](../../src/05-Real-Systems/02.DataAnalysis/README.md) | [FactoryData.cs](AgentNetCore.Server/Data/FactoryData.cs) |
| Tools for other AI programs | [MCP server](../../src/05-Real-Systems/03.McpServer/README.md) | [Program.cs](AgentNetCore.Server/Program.cs) |
| API keys, limits and events | [Backend API](../../src/05-Real-Systems/04.BackendApi/README.md) | [Program.cs](AgentNetCore.Server/Program.cs) |

To let the application use the [model proxy](../../src/05-Real-Systems/05.ModelProxy/README.md), start the proxy and set `AI_ENDPOINT` and `AI_API_KEY` in the window of the server, as that lesson shows.

Five choices are worth a closer look:

- **The model does not decide about the stock.** It only asks to issue a material. The user must say yes, and then `IssueMaterial` checks the order, the stock, the bill of materials and the role of the user.
- **The model does not calculate the fabric.** The need depends on the size and the wastage, so the database calculates it.
- **The question to the user comes from the database.** The order, the need and the stock on the card are not written by the model, so a mistake of the model is easy to see.
- **A waiting decision survives a restart.** It is saved with the conversation, so you can decide tomorrow.
- **The page loads nothing from other addresses.** A bad text could make the assistant show a picture whose address contains private data. The `Content-Security-Policy` in `Program.cs` stops that.

## The user interface

| File | What it does |
|---|---|
| [api.ts](AgentNetCore.Web/src/api.ts) | Calls the server and reads the events |
| [Workspace.tsx](AgentNetCore.Web/src/Workspace.tsx) | Holds the messages and gives them to assistant-ui |
| [Thread.tsx](AgentNetCore.Web/src/Thread.tsx) | Shows the messages, the tools and the buttons |
| [styles.css](AgentNetCore.Web/src/styles.css) | Colours and layout |

While you change it, start the server, run `npm run dev` in `AgentNetCore.Web` and open the address that it prints. The page then changes as soon as you save a file.

## Use it from another program

Set `CLIENT_KEYS` to `web=<key>` before you start the server. Each key needs at least 16 characters. Then send the key in the header `X-Api-Key`, to the API at `/api` or to the MCP server at `/mcp`. The API is described at `/openapi/v1.json`.

## Start again

The application saves its data in `AgentNetCore.Server/bin/Debug/net10.0/data`. Stop the server and delete that folder to start with fresh data.

## Before you use something like this for real

- Replace the demo sign-in. It has no password, and it works only while you develop.
- Use HTTPS.
- Decide how long you keep conversations and the log of tool calls. Both can contain private data.
- Tell the users that their messages go to a model service.

## Next

See how several agents work together like the departments of a company: [AgentCompany](../AgentCompany/README.md)
