using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting;
using Shared;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Register the model and the agent once. ASP.NET Core then gives them to every request that needs them.
builder.Services.AddSingleton(ModelClient.Create());
builder.AddChatClientAgent("assistant", instructions: "You are a friendly assistant. Keep your answers brief.");

// New: a second agent with its own name and instructions. It uses the same model.
builder.AddChatClientAgent("travel", instructions: "You are a travel guide. Give one practical tip in at most two sentences.");

// The conversations are only in memory, so they are gone when the server stops.
builder.Services.AddSingleton<AgentSessionStore, InMemoryAgentSessionStore>();

WebApplication app = builder.Build();

// New: both endpoints work the same way, so they share one method.
app.MapPost("/chat", (ChatRequest request, [FromKeyedServices("assistant")] AIAgent agent, AgentSessionStore sessions, CancellationToken cancellationToken) =>
    AnswerAsync(request, agent, "assistant", sessions, cancellationToken));

app.MapPost("/travel", (ChatRequest request, [FromKeyedServices("travel")] AIAgent agent, AgentSessionStore sessions, CancellationToken cancellationToken) =>
    AnswerAsync(request, agent, "travel", sessions, cancellationToken));

app.Run();

static async Task<IResult> AnswerAsync(
    ChatRequest request, AIAgent agent, string agentName, AgentSessionStore sessions, CancellationToken cancellationToken)
{
    if (string.IsNullOrWhiteSpace(request.Message))
    {
        return Results.BadRequest("Send a message.");
    }

    // The server chooses the ID, so that nobody can guess the ID of another conversation.
    string id = request.ConversationId ?? Guid.NewGuid().ToString("N");

    // New: the name of the agent is part of the key. The ID of a chat with one agent means nothing to the other agent.
    AgentSessionStoreKey key = new AgentSessionStoreKey(id).WithPartition(AgentSessionStoreKey.AgentIdPartitionName, agentName);

    AgentSession? session = request.ConversationId is null
        ? await agent.CreateSessionAsync(cancellationToken)
        : await sessions.GetSessionAsync(agent, key, cancellationToken);

    if (session is null)
    {
        return Results.NotFound("There is no conversation with this ID.");
    }

    AgentResponse response = await agent.RunAsync(request.Message, session, cancellationToken: cancellationToken);
    await sessions.SaveSessionAsync(agent, key, session, cancellationToken);

    return Results.Ok(new ChatReply(response.Text, id));
}

internal sealed record ChatRequest(string? Message, string? ConversationId);

internal sealed record ChatReply(string Answer, string ConversationId);
