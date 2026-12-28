# 03. Hosting

Level: Advanced

## Goal

Put an agent behind a web address, so that a website or another program can use it.

## New words

- **Hosting:** running an agent inside a server that answers requests from other programs.
- **Endpoint:** one address of a server, such as `/chat`.
- **Session store:** the place where the server keeps the conversations between requests.

## Run it

In Visual Studio, right-click `03.Hosting` in Solution Explorer, choose **Set as Startup Project**, and press **Ctrl+F5**.

Or use the command line, from the root of the repository:

```
dotnet run --project src/03-Advanced/03.Hosting
```

The program is now a server and keeps running. Send it a question:

1. In Visual Studio, open [chat.http](chat.http) and choose **Send request** above the first request.
2. Copy the `conversationId` from the answer into the second request and send that one.

Without Visual Studio, use a second PowerShell window:

```
$first = Invoke-RestMethod http://localhost:5080/chat -Method Post -ContentType application/json -Body '{ "message": "My name is Alice." }'
Invoke-RestMethod http://localhost:5080/chat -Method Post -ContentType application/json -Body (@{ message = "What is my name?"; conversationId = $first.conversationId } | ConvertTo-Json)
```

Press **Ctrl+C** in the window of the server to stop it.

Read [Program.cs](Program.cs) next to this page.

## How it works

- This is an ASP.NET Core project. `AddChatClientAgent` registers the agent under the name `assistant`, and `[FromKeyedServices("assistant")]` gives it to the endpoint.
- Each request stands alone, so the server must find the right conversation. The first request gets a new ID, and the next requests send that ID back.
- `GetSessionAsync` loads the conversation and `SaveSessionAsync` saves it after the answer.
- `InMemoryAgentSessionStore` forgets everything when the server stops. A real application uses a store that saves to a database or to cloud storage.

**This server is only for your own computer.** It does not check who is calling, so anyone who can reach it can spend your model credit, and anyone who has a conversation ID can read that conversation. Before you put an agent online, add sign-in, connect each conversation to its user, and limit the number of requests.

The hosting package is a preview, and the session store is experimental, so their code may change. The project file turns off the warning about that, `MAAI001`.

## Try it yourself

Add a second agent with other instructions, and give it its own endpoint. Add its name to the session key with `WithPartition`, so that the two agents never share a conversation.

Try it first. If you are stuck, there is a [hint and the sample answer](../../../answers/03-Advanced/03.Hosting/README.md).

## Next

Next lesson: [Advanced, 04. Concurrent agents](../../03-Advanced/04.ConcurrentAgents/README.md)

To read more: [Host your agent](https://learn.microsoft.com/en-us/agent-framework/get-started/hosting) and [self-hosting](https://learn.microsoft.com/en-us/agent-framework/hosting/self-hosting)
