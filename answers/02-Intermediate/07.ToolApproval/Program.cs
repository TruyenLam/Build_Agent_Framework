using System.ComponentModel;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Shared;

// This tool only prints a line. Imagine that it really sends an email.
[Description("Send an email.")]
static string SendEmail(
    [Description("The email address of the receiver.")] string to,
    [Description("The text of the email.")] string text)
{
    Console.WriteLine($"[tool] Email sent to {to}");
    return "The email is sent.";
}

// New: this tool only reads, so it may run without a question. The contacts are made up.
[Description("List the names and email addresses of the user's contacts.")]
static string ListContacts()
{
    Console.WriteLine("[tool] ListContacts()");
    return "Sam Carter: sam@example.com\nLena Vogel: lena@example.com";
}

// With this wrapper, the framework asks your program before it runs the tool.
AIFunction sendEmail = new ApprovalRequiredAIFunction(AIFunctionFactory.Create(SendEmail, name: nameof(SendEmail)));

AIAgent agent = ModelClient.Create().AsAIAgent(
    instructions: "You write and send short emails for the user. Look up the address in the contacts, and use the tool to send an email.",
    name: "EmailAgent",
    tools: [AIFunctionFactory.Create(ListContacts, name: nameof(ListContacts)), sendEmail]);

// The session remembers the request while the program waits for your answer.
AgentSession session = await agent.CreateSessionAsync();
AgentResponse response = await agent.RunAsync("Tell Lena that the meeting moves to 3 pm.", session);

while (GetRequests(response) is { Count: > 0 } requests)
{
    var answers = new List<AIContent>();
    foreach (ToolApprovalRequestContent request in requests)
    {
        var call = (FunctionCallContent)request.ToolCall;
        Console.WriteLine($"The agent wants to call {call.Name}:");
        foreach ((string name, object? value) in call.Arguments ?? new Dictionary<string, object?>())
        {
            Console.WriteLine($"  {name}: {value}");
        }

        Console.Write("Allow this? (y/n) ");
        bool allowed = Console.ReadLine()?.Trim().ToLowerInvariant() == "y";

        // The reason tells the model what to do after a no. Without it, a model may ask again and again.
        answers.Add(request.CreateResponse(allowed, allowed ? null : "The user said no. Do not try again. Ask what to change."));
    }

    // Send your decisions back. The framework then runs the tool, or tells the model that you said no.
    response = await agent.RunAsync(new ChatMessage(ChatRole.User, answers), session);
}

Console.WriteLine(response);

static List<ToolApprovalRequestContent> GetRequests(AgentResponse response) =>
    [.. response.Messages.SelectMany(message => message.Contents).OfType<ToolApprovalRequestContent>()];
