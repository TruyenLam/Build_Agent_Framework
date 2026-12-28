using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelProxy;

const long DailyTokens = 50_000;
const int MaximumAnswerTokens = 2_000;

// Only these fields go to the service. Others could cost extra money, such as a web search or a second model.
string[] allowedFields =
    ["messages", "tools", "tool_choice", "parallel_tool_calls", "response_format", "temperature", "top_p", "stop", "seed", "stream"];

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Only the proxy knows the real key. The apps get a key of the proxy.
string endpoint = builder.Configuration["AI_ENDPOINT"] is { Length: > 0 } address ? address : "https://openrouter.ai/api/v1";
string model = builder.Configuration["AI_MODEL"] is { Length: > 0 } name ? name : "deepseek/deepseek-v4.1-flash-1214";
string realKey = builder.Configuration["AI_API_KEY"] is { Length: > 0 } key
    ? key
    : throw new InvalidOperationException("Set the AI_API_KEY environment variable to your API key. See docs/setup.md.");

// Show our own lines in the log, and not a line for each step of ASP.NET Core.
builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);

// New: the number of used tokens is in a file, so a restart does not set it back to zero.
string data = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "data")).FullName;
var clients = new Clients(builder.Configuration["CLIENT_KEYS"], Path.Combine(data, "usage.db"));
using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };

WebApplication app = builder.Build();

// The address and the JSON are the same as those of the model service. An app only needs another address and another key.
app.MapPost("/v1/chat/completions", async (HttpContext context, CancellationToken cancellationToken) =>
{
    if (clients.Find(context.Request.Headers.Authorization) is not { } client)
    {
        return Error(401, "This key is not known.");
    }

    if (clients.GetTokensToday(client) >= DailyTokens)
    {
        return Error(429, "The tokens of this app are used up for today.");
    }

    JsonObject? request;
    try
    {
        request = await context.Request.ReadFromJsonAsync<JsonObject>(cancellationToken);
    }
    catch (JsonException)
    {
        request = null;
    }

    if (request?["model"]?.ToString() != model)
    {
        return Error(400, $"Send JSON with the model {model}.");
    }

    var allowed = new JsonObject { ["model"] = model };
    foreach (string field in allowedFields.Where(request.ContainsKey))
    {
        allowed[field] = request[field]?.DeepClone();
    }

    // Limit the length of the answer, because the answer costs the most.
    int wanted = request["max_tokens"] is JsonValue value && value.TryGetValue(out int number) && number > 0 ? number : MaximumAnswerTokens;
    allowed["max_tokens"] = Math.Min(wanted, MaximumAnswerTokens);

    // In a stream, the service tells the number of tokens only if we ask for it.
    bool stream = request["stream"] is JsonValue flag && flag.TryGetValue(out bool on) && on;
    if (stream)
    {
        allowed["stream_options"] = new JsonObject { ["include_usage"] = true };
    }

    var clock = Stopwatch.StartNew();
    using var forward = new HttpRequestMessage(HttpMethod.Post, $"{endpoint.TrimEnd('/')}/chat/completions") { Content = JsonContent.Create(allowed) };
    forward.Headers.Authorization = new AuthenticationHeaderValue("Bearer", realKey);

    // ResponseHeadersRead means: do not wait for the complete answer.
    using HttpResponseMessage answer = await http.SendAsync(forward, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
    if (!answer.IsSuccessStatusCode)
    {
        // The message of the service can contain details about our account, so it only goes to our own log.
        app.Logger.LogWarning("The model service answered {Status}: {Text}", (int)answer.StatusCode, await answer.Content.ReadAsStringAsync(cancellationToken));
        return Error(502, "The model service did not accept the request.");
    }

    context.Response.ContentType = stream ? "text/event-stream" : "application/json";
    long tokens = 0;
    try
    {
        if (stream)
        {
            // Send each line on at once, and look for the number of tokens on the way.
            using var reader = new StreamReader(await answer.Content.ReadAsStreamAsync(cancellationToken));
            while (await reader.ReadLineAsync(cancellationToken) is { } line)
            {
                // The number comes at the end. Until then, count each line as one token, in case the app closes the connection.
                tokens = line.StartsWith("data: {", StringComparison.Ordinal) ? ReadTokens(line["data: ".Length..]) ?? tokens + 1 : tokens;
                await context.Response.WriteAsync(line + "\n", cancellationToken);
                await context.Response.Body.FlushAsync(cancellationToken);
            }
        }
        else
        {
            string text = await answer.Content.ReadAsStringAsync(cancellationToken);
            tokens = ReadTokens(text) ?? 0;
            await context.Response.WriteAsync(text, cancellationToken);
        }
    }
    finally
    {
        clients.AddTokens(client, tokens);
    }

    app.Logger.LogInformation("{Client}: {Tokens} tokens in {Seconds:F1} s, {Total} today", client, tokens, clock.Elapsed.TotalSeconds, clients.GetTokensToday(client));
    return Results.Empty;
});

app.Run();

// The same shape of error as the model service, so that the libraries of the apps understand it.
static IResult Error(int status, string message) =>
    Results.Json(new { error = new { message, type = "proxy_error" } }, statusCode: status);

static long? ReadTokens(string json) =>
    JsonNode.Parse(json)?["usage"] is JsonObject usage ? usage["total_tokens"]?.GetValue<long>() : null;
