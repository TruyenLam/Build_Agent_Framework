using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting;

namespace BackendApi;

/// <summary>Opens and saves conversations. Each conversation belongs to one app.</summary>
internal sealed class Conversations([FromKeyedServices("assistant")] AIAgent agent, AgentSessionStore store)
{
    public AIAgent Agent => agent;

    /// <summary>Starts a new conversation, or finds an old one. Returns null if this app has no conversation with that ID.</summary>
    public async Task<Conversation?> OpenAsync(string client, string? id, CancellationToken cancellationToken)
    {
        string conversationId = id ?? Guid.NewGuid().ToString("N");

        // The name of the app comes from its key and not from the request, so an app cannot read the conversations of another app.
        AgentSessionStoreKey key = new AgentSessionStoreKey(conversationId).WithPartition("client", client);
        AgentSession? session = id is null
            ? await agent.CreateSessionAsync(cancellationToken)
            : await store.GetSessionAsync(agent, key, cancellationToken);

        return session is null ? null : new Conversation(conversationId, key, session);
    }

    /// <summary>New: deletes a conversation of this app. Returns false if this app has no conversation with that ID.</summary>
    public async Task<bool> DeleteAsync(string client, string id, CancellationToken cancellationToken)
    {
        // OpenAsync uses the name of the app, so nobody can delete the conversation of another app.
        if (await OpenAsync(client, id, cancellationToken) is not { } conversation)
        {
            return false;
        }

        await store.DeleteSessionAsync(agent, conversation.Key, cancellationToken);
        return true;
    }

    public async Task SaveAsync(Conversation conversation, CancellationToken cancellationToken) =>
        await store.SaveSessionAsync(agent, conversation.Key, conversation.Session, cancellationToken);
}

internal sealed record Conversation(string Id, AgentSessionStoreKey Key, AgentSession Session);
