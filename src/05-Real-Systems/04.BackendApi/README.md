# 04. Backend API

Level: Real systems

## Goal

Build one server with an agent that websites, mobile apps and other programs can use.

## New words

- **API key:** a secret text that tells the server which app is calling.
- **Rate limit:** the largest number of requests that an app may send in a certain time.
- **Server-sent events:** a way to send an answer in small pieces over one open connection.
- **OpenAPI:** a description of an API that other programs can read.

## Run it

In Visual Studio, right-click `04.BackendApi` in Solution Explorer, choose **Set as Startup Project**, and press **Ctrl+F5**.

Or use the command line, from the root of the repository:

```
dotnet run --project src/05-Real-Systems/04.BackendApi
```

The server prints an API key for this run. Copy it into [chat.http](chat.http) in Visual Studio, and send the requests one by one.

Without Visual Studio, use a second PowerShell window:

```
$headers = @{ "X-Api-Key" = "<paste the key here>" }
Invoke-RestMethod http://localhost:5083/v1/chat -Method Post -Headers $headers -ContentType application/json -Body '{ "message": "Hello!" }'
```

Read [Program.cs](Program.cs), [ApiKeys.cs](ApiKeys.cs) and [Conversations.cs](Conversations.cs) next to this page.

## How it works

In [Hosting](../../03-Advanced/03.Hosting/README.md), anyone could call the server. This lesson adds what a server needs when other apps use it:

| Question | Answer in the code |
|---|---|
| Who is calling? | Each app has a key. `ApiKeyHandler` finds the name of the app |
| Whose conversation is it? | The name of the app is part of the session key |
| How often? | At most 20 requests a minute for each app |
| What can I call? | `/openapi/v1.json` describes the API |
| What went wrong? | Every error has the same standard shape |

- `POST /v1/chat` sends the complete answer. That is easy for programs that work in the background.
- `POST /v1/chat/stream` sends the answer piece by piece as events. That is better for apps in which a person waits.
- Other platforms need no C#. Any language that can send a web request can use the server. Many tools can also generate code from the OpenAPI description.
- `v1` is in the address, so you can later add a `v2` without breaking the old apps.

To give two apps their own keys, set `CLIENT_KEYS` to `web=<key>;mobile=<key>` as an environment variable. Never put the keys in the code. Someone can take a key out of a mobile app or a web page, so there a person should sign in, and your own server should keep the key.

Before you go online, also use HTTPS, and a session store that keeps the conversations after a restart.

## Try it yourself

Add an endpoint that deletes a conversation. An app must not be able to delete the conversation of another app.

Try it first. If you are stuck, there is a [hint and the sample answer](../../../answers/05-Real-Systems/04.BackendApi/README.md).

## Next

Next lesson: [Real systems, 05. Model proxy](../../05-Real-Systems/05.ModelProxy/README.md)

To read more: [OpenAPI in ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/overview) and [rate limiting](https://learn.microsoft.com/en-us/aspnet/core/performance/rate-limit)
