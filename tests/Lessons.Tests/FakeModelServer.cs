using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Lessons.Tests;

/// <summary>
/// A local stand-in for an OpenAI-compatible chat API. It gives fixed answers,
/// so the tests need no API key and no real model.
/// </summary>
internal sealed class FakeModelServer : IAsyncDisposable
{
    private readonly WebApplication _app;

    private FakeModelServer(WebApplication app) => _app = app;

    public ConcurrentQueue<JsonNode> Requests { get; } = new();

    public string Endpoint => $"{_app.Urls.First()}/v1";

    public static async Task<FakeModelServer> StartAsync()
    {
        WebApplicationBuilder builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        WebApplication app = builder.Build();
        app.Urls.Add("http://127.0.0.1:0");

        var server = new FakeModelServer(app);
        app.MapPost("/v1/chat/completions", server.CompleteAsync);
        await app.StartAsync();
        return server;
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    private async Task CompleteAsync(HttpContext http)
    {
        JsonNode request = (await JsonNode.ParseAsync(http.Request.Body))!;
        Requests.Enqueue(request);

        JsonObject message = CreateAnswer(request);
        string finishReason = message.ContainsKey("tool_calls") ? "tool_calls" : "stop";
        bool stream = request["stream"]?.GetValue<bool>() ?? false;

        var body = new JsonObject
        {
            ["id"] = "fake-1",
            ["object"] = stream ? "chat.completion.chunk" : "chat.completion",
            ["created"] = 0,
            ["model"] = "fake",
            ["choices"] = new JsonArray(new JsonObject
            {
                ["index"] = 0,
                [stream ? "delta" : "message"] = message,
                ["finish_reason"] = finishReason,
            }),
        };

        http.Response.ContentType = stream ? "text/event-stream" : "application/json";
        await http.Response.WriteAsync(stream ? $"data: {body.ToJsonString()}\n\ndata: [DONE]\n\n" : body.ToJsonString());
    }

    private static JsonObject CreateAnswer(JsonNode request)
    {
        JsonArray messages = request["messages"]!.AsArray();
        JsonNode last = messages[^1]!;
        string lastRole = last["role"]!.GetValue<string>();

        // Ask for the first tool once, then answer with whatever the tool returned.
        if (request["tools"] is JsonArray { Count: > 0 } tools && lastRole != "tool")
        {
            return new JsonObject
            {
                ["role"] = "assistant",
                ["content"] = null,
                ["tool_calls"] = new JsonArray(new JsonObject
                {
                    ["index"] = 0,
                    ["id"] = "call-1",
                    ["type"] = "function",
                    ["function"] = new JsonObject
                    {
                        ["name"] = tools[0]!["function"]!["name"]!.GetValue<string>(),
                        ["arguments"] = """{"location":"Amsterdam"}""",
                    },
                }),
            };
        }

        string text = request["response_format"] is not null
            ? """{"name":"Pancakes","servings":4,"minutes":20,"ingredients":["flour","milk","eggs"]}"""
            : lastRole == "tool" ? $"Tool said: {ReadText(last)}" : $"Fake answer after {messages.Count} messages.";

        return new JsonObject { ["role"] = "assistant", ["content"] = text };
    }

    private static string ReadText(JsonNode message) => message["content"] switch
    {
        JsonArray parts => string.Concat(parts.Select(part => part!["text"]!.GetValue<string>())),
        JsonNode value when value.GetValueKind() == JsonValueKind.String => value.GetValue<string>(),
        _ => string.Empty,
    };
}
