namespace AgentNetCore.Chat;

/// <summary>A message as the user interface shows it. It is a list of parts, because an answer can mix text and tools.</summary>
internal sealed record ChatEntry(string Role, List<ChatPart> Parts);

/// <summary>Either a piece of text, or a tool with its arguments, its result and perhaps the decision of the user.</summary>
internal sealed class ChatPart
{
    public string? Text { get; set; }

    public string? ToolCallId { get; init; }

    public string? ToolName { get; init; }

    public Dictionary<string, string?>? Arguments { get; init; }

    public string? Result { get; set; }

    /// <summary>Null when the tool needs no approval.</summary>
    public string? Approval { get; set; }

    /// <summary>What the user must know before the decision. It comes from the database, not from the model.</summary>
    public string? Details { get; init; }
}

/// <summary>The states of an approval.</summary>
internal static class ApprovalState
{
    public const string Waiting = "waiting";
    public const string Allowed = "allowed";
    public const string Denied = "denied";
}

/// <summary>What the user interface sends: a new message, or the decision about a tool.</summary>
internal sealed record ChatRequest(string? ConversationId, string? Message, bool? Allowed);

/// <summary>One step of the answer, sent while the agent works. Text is only the new piece.</summary>
internal sealed record ChatEvent(string Type, string? Text = null, ChatPart? Tool = null, ConversationInfo? Conversation = null);

internal sealed record ConversationInfo(string Id, string Title, DateTime UpdatedAt);
