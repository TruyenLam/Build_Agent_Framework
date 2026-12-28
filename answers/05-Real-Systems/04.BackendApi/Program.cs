using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Threading.RateLimiting;
using BackendApi;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting;
using Microsoft.AspNetCore.Authentication;
using Shared;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(ModelClient.Create());
builder.AddChatClientAgent("assistant", instructions: "You are a friendly assistant. Keep your answers brief.");
builder.Services.AddSingleton<AgentSessionStore, InMemoryAgentSessionStore>();
builder.Services.AddSingleton<Conversations>();

// 1. Who is calling? Each app has its own key.
builder.Services.AddSingleton(new ApiKeys(builder.Configuration["CLIENT_KEYS"]));
builder.Services.AddAuthentication(ApiKeyHandler.SchemeName).AddScheme<AuthenticationSchemeOptions, ApiKeyHandler>(ApiKeyHandler.SchemeName, null);
builder.Services.AddAuthorization();

// 2. How often? Each app may send 20 requests a minute, so one app cannot use up the model credit alone.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("PerClient", http => RateLimitPartition.GetFixedWindowLimiter(
        http.User.Identity?.Name ?? "",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
});

// 3. What can they call? This writes a description of the API that tools for other languages can read.
builder.Services.AddOpenApi();

// 4. What if something fails? Send a standard error, without details of our code.
builder.Services.AddProblemDetails();

WebApplication app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapOpenApi();

RouteGroupBuilder api = app.MapGroup("/v1").RequireAuthorization().RequireRateLimiting("PerClient");

// For apps that wait for the complete answer.
api.MapPost("/chat", async (ChatRequest request, Conversations conversations, HttpContext http, CancellationToken cancellationToken) =>
{
    if (Check(request) is { } problem)
    {
        return problem;
    }

    if (await conversations.OpenAsync(http.User.Identity!.Name!, request.ConversationId, cancellationToken) is not { } conversation)
    {
        return Results.Problem("There is no conversation with this ID.", statusCode: StatusCodes.Status404NotFound);
    }

    AgentResponse response = await conversations.Agent.RunAsync(request.Message!, conversation.Session, cancellationToken: cancellationToken);
    await conversations.SaveAsync(conversation, cancellationToken);
    return Results.Ok(new ChatReply(response.Text, conversation.Id));
}).Produces<ChatReply>().ProducesProblem(400).ProducesProblem(404);

// For apps that show the answer while the model writes it.
api.MapPost("/chat/stream", async (ChatRequest request, Conversations conversations, HttpContext http, CancellationToken cancellationToken) =>
{
    if (Check(request) is { } problem)
    {
        return problem;
    }

    return await conversations.OpenAsync(http.User.Identity!.Name!, request.ConversationId, cancellationToken) is { } conversation
        ? TypedResults.ServerSentEvents(StreamAsync(conversations, conversation, request.Message!, cancellationToken))
        : Results.Problem("There is no conversation with this ID.", statusCode: StatusCodes.Status404NotFound);
}).ProducesProblem(400).ProducesProblem(404);

// New: let an app remove a conversation, for example when a user asks for it.
api.MapDelete("/conversations/{id}", async (string id, Conversations conversations, HttpContext http, CancellationToken cancellationToken) =>
    await conversations.DeleteAsync(http.User.Identity!.Name!, id, cancellationToken)
        ? Results.NoContent()
        : Results.Problem("There is no conversation with this ID.", statusCode: StatusCodes.Status404NotFound))
    .Produces(204).ProducesProblem(404);

app.Run();

// A caller can send anything, so check the size before it costs money.
static IResult? Check(ChatRequest request) => request.Message?.Trim().Length switch
{
    null or 0 => Results.Problem("Send a message.", statusCode: StatusCodes.Status400BadRequest),
    > 4000 => Results.Problem("The message is longer than 4000 characters.", statusCode: StatusCodes.Status400BadRequest),
    _ => null,
};

// Each piece of text is one event. The last event gives the ID of the conversation.
static async IAsyncEnumerable<SseItem<string>> StreamAsync(
    Conversations conversations, Conversation conversation, string message, [EnumeratorCancellation] CancellationToken cancellationToken)
{
    await foreach (AgentResponseUpdate update in conversations.Agent.RunStreamingAsync(message, conversation.Session, cancellationToken: cancellationToken))
    {
        if (update.Text.Length > 0)
        {
            yield return new SseItem<string>(update.Text, "text");
        }
    }

    await conversations.SaveAsync(conversation, cancellationToken);
    yield return new SseItem<string>(conversation.Id, "done");
}

internal sealed record ChatRequest(string? Message, string? ConversationId);

internal sealed record ChatReply(string Answer, string ConversationId);
