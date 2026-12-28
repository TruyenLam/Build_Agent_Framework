using System.ClientModel;
using System.Text;
using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Shared;
using SupportAssistant;

// Show and read all letters and symbols correctly.
Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

// A real program knows the customer after the sign-in.
const string Customer = "anna";

string data = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "data")).FullName;
string conversationFile = Path.Combine(data, $"{Customer}-conversation.json");

// New: the refunds are in a file for the whole shop.
var orders = new OrderTools(Customer, new RefundFile(Path.Combine(data, "refunds.json")));
var documents = new DocumentSearch(Path.Combine(AppContext.BaseDirectory, "documents"));
var memory = new CustomerMemory(Path.Combine(data, $"{Customer}-memory.json"));

IChatClient model = ModelClient.Create();

AIAgent assistant = model.AsAIAgent(new ChatClientAgentOptions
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

// A second agent, with one clear job: it writes a short report for the people in the shop.
AIAgent reporter = model.AsAIAgent(
    instructions: "You write a report about a support conversation for a colleague. Use only what was said. " +
        "The subject names the product and the problem in at most six words. The summary has at most two sentences.",
    name: "Reporter");

// Continue the last conversation if the program was closed before the customer typed "exit".
AgentSession session;
if (File.Exists(conversationFile))
{
    using JsonDocument saved = JsonDocument.Parse(await File.ReadAllTextAsync(conversationFile));
    session = await assistant.DeserializeSessionAsync(saved.RootElement);
    Console.WriteLine("Welcome back! We continue your last conversation.");
}
else
{
    session = await assistant.CreateSessionAsync();
    Console.WriteLine("Welcome to the camping shop! How can I help you?");
}

Console.WriteLine("Type exit to end the conversation.");

while (true)
{
    Console.Write("You: ");
    string? question = Console.ReadLine();
    if (question is null)
    {
        // The input was closed. The conversation stays saved for the next time.
        return;
    }

    if (question.Trim().Equals("exit", StringComparison.OrdinalIgnoreCase))
    {
        break;
    }

    if (string.IsNullOrWhiteSpace(question))
    {
        continue;
    }

    try
    {
        AgentResponse response = await Approval.RunAsync(assistant, question, session);
        Console.WriteLine($"Assistant: {response.Text}");

        JsonElement state = await assistant.SerializeSessionAsync(session);
        await File.WriteAllTextAsync(conversationFile, state.GetRawText());
    }
    catch (Exception error) when (IsServiceProblem(error))
    {
        // The last saved conversation is still there, so the customer loses at most one question.
        Console.WriteLine($"The model service did not answer. Please start the program again later. ({error.Message})");
        return;
    }
}

// The history of the conversation is in the session.
List<ChatMessage> history = assistant.GetService<InMemoryChatHistoryProvider>()?.GetMessages(session) ?? [];
string conversation = string.Join("\n", history.Where(message => message.Text.Length > 0).Select(message => $"{message.Role}: {message.Text}"));

if (conversation.Length > 0)
{
    try
    {
        using var limit = new CancellationTokenSource(Approval.MaximumWait);
        AgentResponse<Report> report = await reporter.RunAsync<Report>(conversation, cancellationToken: limit.Token);
        Console.WriteLine("--- Report for the shop ---");
        Console.WriteLine($"Subject: {report.Result.Subject}");
        Console.WriteLine($"Summary: {report.Result.Summary}");
        Console.WriteLine($"Solved:  {(report.Result.Solved ? "yes" : "no")}");
    }
    catch (Exception error) when (IsServiceProblem(error) || error is JsonException)
    {
        Console.WriteLine("The report could not be written. The conversation stays saved. Type exit next time to try again.");
        return;
    }
}

File.Delete(conversationFile);

static bool IsServiceProblem(Exception error) =>
    error is HttpRequestException or ClientResultException or OperationCanceledException;
