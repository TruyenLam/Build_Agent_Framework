using System.Text.Json;
using AgentNetCore.Data;
using AgentNetCore.Security;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace AgentNetCore.Chat;

/// <summary>A conversation of one user. Session is what the agent remembers, Messages is what the user sees.</summary>
internal sealed class Conversation
{
    public required string Id { get; init; }

    public string Title { get; set; } = "";

    public JsonElement? Session { get; set; }

    public List<ChatEntry> Messages { get; init; } = [];

    /// <summary>The tools that wait for a decision of the user.</summary>
    public List<ToolApprovalRequestContent> Pending { get; set; } = [];
}

/// <summary>Keeps the conversations in SQLite. Every query asks for the user too, so nobody can open the conversation of another user.</summary>
internal sealed class ConversationStore(AppDatabase database)
{
    // These options know the content types of the agent framework.
    private static readonly JsonSerializerOptions s_json = AgentAbstractionsJsonUtilities.DefaultOptions;

    public List<ConversationInfo> List(User user) => database.Query(
        "SELECT id, title, updated_at FROM conversations WHERE user = $user ORDER BY updated_at DESC LIMIT 100",
        row => new ConversationInfo(row.GetString(0), row.GetString(1), row.GetDateTime(2)),
        ("$user", user.Name));

    public Conversation? Find(User user, string id) => database.Query(
        "SELECT id, title, session, messages, pending FROM conversations WHERE id = $id AND user = $user",
        row => new Conversation
        {
            Id = row.GetString(0),
            Title = row.GetString(1),
            Session = JsonSerializer.Deserialize<JsonElement>(row.GetString(2)),
            Messages = JsonSerializer.Deserialize<List<ChatEntry>>(row.GetString(3))!,
            Pending = [.. JsonSerializer.Deserialize<List<AIContent>>(row.GetString(4), s_json)!.OfType<ToolApprovalRequestContent>()],
        },
        ("$id", id), ("$user", user.Name)).SingleOrDefault();

    public ConversationInfo Save(User user, Conversation conversation)
    {
        DateTime now = DateTime.UtcNow;
        database.Execute(
            """
            INSERT INTO conversations VALUES ($id, $user, $title, $session, $messages, $pending, $now)
            ON CONFLICT (id) DO UPDATE SET title = $title, session = $session, messages = $messages, pending = $pending, updated_at = $now
            WHERE user = $user
            """,
            ("$id", conversation.Id), ("$user", user.Name), ("$title", conversation.Title),
            ("$session", conversation.Session?.GetRawText() ?? "null"),
            ("$messages", JsonSerializer.Serialize(conversation.Messages)),
            ("$pending", JsonSerializer.Serialize(conversation.Pending.ToList<AIContent>(), s_json)),
            ("$now", now.ToString("O")));
        return new ConversationInfo(conversation.Id, conversation.Title, now);
    }

    public bool Delete(User user, string id) =>
        database.Execute("DELETE FROM conversations WHERE id = $id AND user = $user", ("$id", id), ("$user", user.Name)) == 1;
}
