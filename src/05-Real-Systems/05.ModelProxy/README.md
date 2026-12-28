# 05. Model proxy

Level: Real systems

## Goal

Put your own server between your apps and the model service, so that the real API key stays in one place.

## New words

- **Proxy:** a server that receives a request, checks it and sends it on to another server.
- **Token:** a small piece of text. Model services count tokens to calculate the price.

## Run it

In Visual Studio, right-click `05.ModelProxy` in Solution Explorer, choose **Set as Startup Project**, and press **Ctrl+F5**.

Or use the command line, from the root of the repository:

```
dotnet run --project src/05-Real-Systems/05.ModelProxy
```

The proxy prints a key for this run. Now let another lesson use the proxy. Open a **second** PowerShell window in the root of the repository:

```
$env:AI_ENDPOINT = "http://localhost:5084/v1"
$env:AI_API_KEY = "<paste the key of the proxy here>"
dotnet run --project src/01-Basics/01.FirstAgent
```

These two lines count only in that window. Do not change the settings of Windows itself, or the proxy would try to call itself.

Read [Program.cs](Program.cs) and [Clients.cs](Clients.cs) next to this page.

## How it works

```
lesson or app -- key of the proxy --> proxy -- real key --> model service
```

The proxy has the same address and the same JSON as the model service. That is why the first lesson works without any change in its code.

For each request, the proxy:

1. checks the key of the app
2. checks whether the app still has tokens for today
3. copies only the fields that it knows, and limits the length of the answer
4. sends the request on with the real key
5. sends the answer back piece by piece, and counts the tokens

- **A list of what is allowed** is safer than a list of what is forbidden. A model service can get new fields, and some cost extra money.
- **If you lose a key** of the proxy, you replace only that key. The real key stays secret.
- **The limit is not exact.** Several requests at the same moment can go a little over it. Set a limit at the model service too.
- The log shows who used how many tokens. It does not show the messages, because they can be private.

The [backend API](../04.BackendApi/README.md) offers **your agent** to other apps. This proxy offers **the model** to your own programs. A company often has both.

## Try it yourself

Save the number of used tokens in a SQLite file, so that a restart does not set it back to zero.

Try it first. If you are stuck, there is a [hint and the sample answer](../../../answers/05-Real-Systems/05.ModelProxy/README.md).

## Next

You have finished all lessons. Now see how the parts work together in a complete application: [AgentNetCore](../../../apps/AgentNetCore/README.md)

To read more: [HttpClient guidelines](https://learn.microsoft.com/en-us/dotnet/fundamentals/networking/http/httpclient-guidelines) and the [OpenRouter API](https://openrouter.ai/docs/api-reference/overview)
