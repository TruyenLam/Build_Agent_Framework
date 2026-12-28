using System.Collections.Concurrent;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using AgentNetCore.Agents;
using AgentNetCore.Security;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace AgentNetCore.Chat;

/// <summary>Runs the assistant, tells the user interface about each step, and saves the conversation at the end.</summary>
internal sealed class ChatService(AssistantFactory assistants, ConversationStore store, ErpTools erp, IChatClient model, ILogger<ChatService> logger)
{
    // The conversations that are being answered right now. Two answers at once would overwrite each other.
    private readonly ConcurrentDictionary<string, bool> _busy = new();

    /// <summary>Checks a request before the answer starts. Returns null and a reason if it cannot be answered.</summary>
    public Conversation? Open(User user, ChatRequest request, out int status, out string problem)
    {
        (status, problem) = (400, "Send a message of at most 4000 characters, or a decision.");
        bool isDecision = request.Allowed is not null;
        if (isDecision ? request.ConversationId is null : request.Message?.Trim() is not { Length: > 0 and <= 4000 })
        {
            return null;
        }

        Conversation? conversation = request.ConversationId is null
            ? new Conversation { Id = Guid.NewGuid().ToString("N") }
            : store.Find(user, request.ConversationId);
        if (conversation is null)
        {
            (status, problem) = (404, "There is no conversation with this ID.");
            return null;
        }

        if (isDecision && conversation.Pending.Count == 0)
        {
            (status, problem) = (409, "Nothing waits for a decision.");
            return null;
        }

        if (!_busy.TryAdd(conversation.Id, true))
        {
            (status, problem) = (409, "This conversation is still being answered.");
            return null;
        }

        return conversation;
    }

    public async IAsyncEnumerable<ChatEvent> AnswerAsync(
        User user, Conversation conversation, ChatRequest request, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using IAsyncEnumerator<ChatEvent> steps = RunAsync(user, conversation, request, cancellationToken).GetAsyncEnumerator(cancellationToken);
        try
        {
            while (true)
            {
                ChatEvent? step;
                try
                {
                    step = await steps.MoveNextAsync() ? steps.Current : null;
                }
                catch (Exception error) when (!cancellationToken.IsCancellationRequested)
                {
                    // The details are only for our own log. The last saved state of the conversation stays as it was.
                    logger.LogError(error, "The answer failed.");
                    step = new ChatEvent("error", "The answer could not be written. Please try again.");
                }

                if (step is null)
                {
                    yield break;
                }

                yield return step;
                if (step.Type == "error")
                {
                    yield break;
                }
            }
        }
        finally
        {
            _busy.TryRemove(conversation.Id, out _);
        }
    }

    private async IAsyncEnumerable<ChatEvent> RunAsync(
        User user, Conversation conversation, ChatRequest request, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        AIAgent assistant = assistants.Create(user);
        AgentSession session = conversation.Session is { } saved
            ? await assistant.DeserializeSessionAsync(saved, cancellationToken: cancellationToken)
            : await assistant.CreateSessionAsync(cancellationToken);

        List<ChatMessage> input = [];
        if (conversation.Pending.Count > 0)
        {
            // A new message instead of a decision means no.
            bool allowed = request.Allowed == true;
            input.Add(new ChatMessage(ChatRole.User, [.. conversation.Pending.Select(item => (AIContent)Decide(item, allowed))]));
            foreach (ChatPart part in conversation.Messages[^1].Parts.Where(part => part.Approval == ApprovalState.Waiting))
            {
                part.Approval = allowed ? ApprovalState.Allowed : ApprovalState.Denied;
            }

            conversation.Pending = [];
        }

        if (request.Allowed is null)
        {
            input.Add(new ChatMessage(ChatRole.User, request.Message));
            conversation.Messages.Add(new ChatEntry("user", [new ChatPart { Text = request.Message }]));
            conversation.Messages.Add(new ChatEntry("assistant", []));
        }

        List<ChatPart> parts = conversation.Messages[^1].Parts;

        // After a no, the framework sends the refused tool again. It belongs to an earlier message, so it is not a new step.
        HashSet<string?> earlier = [.. conversation.Messages.SkipLast(1).SelectMany(message => message.Parts).Select(part => part.ToolCallId)];
        await foreach (AgentResponseUpdate update in assistant.RunStreamingAsync(input, session, cancellationToken: cancellationToken))
        {
            foreach (AIContent content in update.Contents)
            {
                switch (content)
                {
                    case TextContent { Text.Length: > 0 } text:
                        if (parts.LastOrDefault() is { ToolCallId: null } last)
                        {
                            last.Text += text.Text;
                        }
                        else
                        {
                            parts.Add(new ChatPart { Text = text.Text });
                        }

                        yield return new ChatEvent("text", text.Text);
                        break;

                    case FunctionCallContent call when !earlier.Contains(call.CallId) && parts.All(part => part.ToolCallId != call.CallId):
                        parts.Add(CreatePart(call, approval: null));
                        yield return new ChatEvent("tool", Tool: parts[^1]);
                        break;

                    case ToolApprovalRequestContent { ToolCall: FunctionCallContent call } approval:
                        conversation.Pending.Add(approval);
                        if (AssistantFactory.NeedsApproval(call.Name))
                        {
                            parts.RemoveAll(part => part.ToolCallId == call.CallId);
                            parts.Add(CreatePart(call, ApprovalState.Waiting));
                            yield return new ChatEvent("tool", Tool: parts[^1]);
                        }

                        break;

                    case FunctionResultContent result when parts.Find(part => part.ToolCallId == result.CallId) is { } part:
                        part.Result = result.Exception is null ? result.Result?.ToString() : "The tool failed.";
                        yield return new ChatEvent("tool", Tool: part);
                        break;
                }
            }
        }

        if (conversation.Title.Length == 0)
        {
            conversation.Title = await CreateTitleAsync(request.Message!, cancellationToken);
        }

        conversation.Session = await assistant.SerializeSessionAsync(session, cancellationToken: cancellationToken);
        yield return new ChatEvent("done", Conversation: store.Save(user, conversation));
    }

    private static ToolApprovalResponseContent Decide(ToolApprovalRequestContent request, bool allowed)
    {
        // When the model asks for several tools at once, the framework waits with all of them. Harmless tools always get a yes.
        bool isHarmless = request.ToolCall is FunctionCallContent call && !AssistantFactory.NeedsApproval(call.Name);
        return isHarmless || allowed
            ? request.CreateResponse(true)
            : request.CreateResponse(false, "The user said no. Do not try again.");
    }

    private ChatPart CreatePart(FunctionCallContent call, string? approval)
    {
        string Argument(string name) => call.Arguments?.TryGetValue(name, out object? value) == true ? value?.ToString() ?? "" : "";
        return new ChatPart
        {
            ToolCallId = call.CallId,
            ToolName = call.Name,
            Arguments = call.Arguments?.ToDictionary(item => item.Key, item => item.Value?.ToString()),
            Approval = approval,
            Details = approval is null ? null : erp.DescribeIssue(Argument("orderNumber"), Argument("material")),
        };
    }

    private async Task<string> CreateTitleAsync(string message, CancellationToken cancellationToken)
    {
        string fallback = message.Length <= 40 ? message : message[..40] + "…";
        try
        {
            AIAgent namer = model.AsAIAgent(instructions: "Give this message a title of at most five words, in the language of the message. Do not answer it.", name: "Namer");
            AgentResponse<ConversationTitle> response = await namer.RunAsync<ConversationTitle>(message, cancellationToken: cancellationToken);
            return response.Result.Title is { Length: > 0 and <= 80 } title ? title : fallback;
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested)
        {
            // A missing title is no reason to lose the answer.
            logger.LogWarning(error, "The title could not be written.");
            return fallback;
        }
    }

    [Description("The title of a conversation.")]
    private sealed record ConversationTitle([property: Description("At most five words.")] string Title);
}
