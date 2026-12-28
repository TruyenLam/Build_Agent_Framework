using System.Collections.Concurrent;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting;
using Microsoft.Extensions.AI;
using Shared;
using SupportAssistant;

// A real program knows the customer after the sign-in. Here, every caller is Anna.
const string Customer = "anna";
string data = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "data")).FullName;

var orders = new OrderTools(Customer, new RefundFile(Path.Combine(data, "refunds.json")));
var documents = new DocumentSearch(Path.Combine(AppContext.BaseDirectory, "documents"));
var memory = new CustomerMemory(Path.Combine(data, $"{Customer}-memory.json"));

AIAgent assistant = ModelClient.Create().AsAIAgent(new ChatClientAgentOptions
{
    Name = "SupportAssistant",
    ChatOptions = new ChatOptions
    {
        Instructions = """
            You help the customers of a camping shop. Keep your answers brief and friendly.
            Use the tools for orders, addresses and refunds, and the documents for the rules of the shop.
            If you cannot find the answer, say so. Never promise something that you did not do with a tool.
            When the customer tells you a lasting fact about themselves, save it with the Remember tool.
            """,
        Tools = orders.All,
    },
    AIContextProviders = [documents.CreateProvider(), memory],
});

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<AgentSessionStore, InMemoryAgentSessionStore>();
WebApplication app = builder.Build();

// The questions that wait for an employee, by conversation. In the console, the program itself waited for the answer.
// A web request cannot wait for hours, so the server keeps the question and answers the customer at once.
var waiting = new ConcurrentDictionary<string, List<ToolApprovalRequestContent>>();

// The conversations that are being answered right now. Two answers at once would overwrite each other.
var busy = new ConcurrentDictionary<string, bool>();

// For the customer: ask a question.
app.MapPost("/chat", async (ChatRequest request, AgentSessionStore sessions, CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.Message))
    {
        return Results.BadRequest("Send a message.");
    }

    string id = request.ConversationId ?? Guid.NewGuid().ToString("N");
    return await RunAsync(id, isNew: request.ConversationId is null, sessions, cancellationToken, () =>
        waiting.ContainsKey(id) ? null : new ChatMessage(ChatRole.User, request.Message));
});

// For the employee: see what waits, and decide. In a real program, only employees may use these two addresses.
app.MapGet("/approvals", () => waiting.Select(item => new Approval(item.Key, [.. item.Value.Select(Describe)])));

app.MapPost("/approvals/{id}", async (string id, Decision decision, AgentSessionStore sessions, CancellationToken cancellationToken) =>
    await RunAsync(id, isNew: false, sessions, cancellationToken, () =>
    {
        if (!waiting.TryGetValue(id, out List<ToolApprovalRequestContent>? requests))
        {
            return null;
        }

        string? reason = decision.Allowed ? null : "The shop said no. Do not try again. Tell the customer.";
        return new ChatMessage(ChatRole.User, [.. requests.Select(request => (AIContent)request.CreateResponse(decision.Allowed, reason))]);
    }));

app.Run();

// Loads the conversation, sends one message to the agent, and saves the conversation again.
async Task<IResult> RunAsync(
    string id, bool isNew, AgentSessionStore sessions, CancellationToken cancellationToken, Func<ChatMessage?> createMessage)
{
    if (!busy.TryAdd(id, true))
    {
        return Results.Conflict("This conversation is still being answered.");
    }

    try
    {
        var key = new AgentSessionStoreKey(id);
        AgentSession? session = isNew
            ? await assistant.CreateSessionAsync(cancellationToken)
            : await sessions.GetSessionAsync(assistant, key, cancellationToken);

        if (session is null)
        {
            return Results.NotFound("There is no conversation with this ID.");
        }

        if (createMessage() is not { } message)
        {
            return Results.Conflict(waiting.ContainsKey(id) ? "An employee must decide first." : "Nothing waits for a decision.");
        }

        AgentResponse response = await assistant.RunAsync(message, session, cancellationToken: cancellationToken);
        await sessions.SaveSessionAsync(assistant, key, session, cancellationToken);

        // Remove the question only now. If the model service fails, the employee can decide again.
        waiting.TryRemove(id, out _);

        List<ToolApprovalRequestContent> requests =
            [.. response.Messages.SelectMany(item => item.Contents).OfType<ToolApprovalRequestContent>()];
        if (requests.Count == 0)
        {
            return Results.Ok(new ChatReply(response.Text, id, WaitsForEmployee: false));
        }

        waiting[id] = requests;
        return Results.Ok(new ChatReply("An employee looks at your request.", id, WaitsForEmployee: true));
    }
    finally
    {
        busy.TryRemove(id, out _);
    }
}

static string Describe(ToolApprovalRequestContent request)
{
    var call = (FunctionCallContent)request.ToolCall;
    return $"{call.Name} ({string.Join(", ", (call.Arguments ?? new Dictionary<string, object?>()).Select(item => $"{item.Key}: {item.Value}"))})";
}

internal sealed record ChatRequest(string? Message, string? ConversationId);

internal sealed record ChatReply(string Answer, string ConversationId, bool WaitsForEmployee);

internal sealed record Approval(string ConversationId, string[] Actions);

internal sealed record Decision(bool Allowed);
