using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Lessons.Tests;

/// <summary>
/// A local stand-in for an OpenAI-compatible chat API. It gives fixed answers,
/// so the tests need no API key and no real model. A test can also give a script: one item
/// for each request that offers tools, which is a tool to call, or null to answer with text.
/// </summary>
internal sealed class FakeModelServer : IAsyncDisposable
{
    private readonly WebApplication _app;

    private readonly ConcurrentQueue<ToolCall?> _script;

    private FakeModelServer(WebApplication app, IEnumerable<ToolCall?> script)
    {
        _app = app;
        _script = new ConcurrentQueue<ToolCall?>(script);
    }

    public ConcurrentQueue<JsonNode> Requests { get; } = new();

    /// <summary>The keys that came with the requests.</summary>
    public ConcurrentQueue<string> Keys { get; } = new();

    /// <summary>The number of tokens that each answer reports.</summary>
    public int TokensPerAnswer { get; set; } = 15;

    public string Endpoint => $"{_app.Urls.First()}/v1";

    public static async Task<FakeModelServer> StartAsync(params ToolCall?[] script)
    {
        WebApplicationBuilder builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        WebApplication app = builder.Build();
        app.Urls.Add("http://127.0.0.1:0");

        var server = new FakeModelServer(app, script);
        app.MapPost("/v1/chat/completions", server.CompleteAsync);
        await app.StartAsync();
        return server;
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    private async Task CompleteAsync(HttpContext http)
    {
        JsonNode request = (await JsonNode.ParseAsync(http.Request.Body))!;
        Keys.Enqueue(http.Request.Headers.Authorization.ToString());
        Requests.Enqueue(request);

        JsonObject message = request["tools"] is not null && _script.TryDequeue(out ToolCall? step)
            ? step is null ? CreateText(request) : CreateToolCall(step)
            : CreateAnswer(request);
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
            ["usage"] = new JsonObject { ["prompt_tokens"] = 0, ["completion_tokens"] = TokensPerAnswer, ["total_tokens"] = TokensPerAnswer },
        };

        http.Response.ContentType = stream ? "text/event-stream" : "application/json";
        await http.Response.WriteAsync(stream ? $"data: {body.ToJsonString()}\n\ndata: [DONE]\n\n" : body.ToJsonString());
    }

    private static JsonObject CreateAnswer(JsonNode request)
    {
        string lastRole = request["messages"]!.AsArray()[^1]!["role"]!.GetValue<string>();

        // Ask for the first tool once, then answer with whatever the tool returned.
        return request["tools"] is JsonArray { Count: > 0 } tools && lastRole != "tool"
            ? CreateToolCall(new ToolCall(
                tools[0]!["function"]!["name"]!.GetValue<string>(), """{"location":"Amsterdam"}"""))
            : CreateText(request);
    }

    private static JsonObject CreateToolCall(ToolCall call) => new()
    {
        ["role"] = "assistant",
        ["content"] = null,
        ["tool_calls"] = new JsonArray(new JsonObject
        {
            ["index"] = 0,
            ["id"] = $"call-{Guid.NewGuid():N}",
            ["type"] = "function",
            ["function"] = new JsonObject { ["name"] = call.Name, ["arguments"] = call.Arguments },
        }),
    };

    private static JsonObject CreateText(JsonNode request)
    {
        JsonArray messages = request["messages"]!.AsArray();
        JsonNode last = messages[^1]!;

        string text = request["response_format"] is JsonNode format
            ? format.ToJsonString().Contains("solved")
                ? """{"subject":"Refund of a tent","summary":"The customer got a refund.","solved":true}"""
                : """{"name":"Pancakes","servings":4,"minutes":20,"ingredients":["flour","milk","eggs"]}"""
            : last["role"]!.GetValue<string>() == "tool" ? $"Tool said: {ReadText(last)}" : $"Fake answer after {messages.Count} messages.";

        return new JsonObject { ["role"] = "assistant", ["content"] = text };
    }

    private static string ReadText(JsonNode message) => message["content"] switch
    {
        JsonArray parts => string.Concat(parts.Select(part => part!["text"]!.GetValue<string>())),
        JsonNode value when value.GetValueKind() == JsonValueKind.String => value.GetValue<string>(),
        _ => string.Empty,
    };
}

/// <summary>A tool that the fake model asks for, with its arguments as JSON.</summary>
internal sealed record ToolCall(string Name, string Arguments);
