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

// With this wrapper, the framework asks your program before it runs the tool.
AIFunction sendEmail = new ApprovalRequiredAIFunction(AIFunctionFactory.Create(SendEmail, name: nameof(SendEmail)));

AIAgent agent = ModelClient.Create().AsAIAgent(
    instructions: "You write and send short emails for the user. Use the tool to send an email.",
    name: "EmailAgent",
    tools: [sendEmail]);

// The session remembers the request while the program waits for your answer.
AgentSession session = await agent.CreateSessionAsync();
AgentResponse response = await agent.RunAsync("Tell sam@example.com that the meeting moves to 3 pm.", session);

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
