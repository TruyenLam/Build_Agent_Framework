using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Shared;

AIAgent agent = ModelClient.Create().AsAIAgent(
    instructions: "You are a friendly assistant. Keep your answers brief.",
    name: "ConversationAgent");

// Create the session once, before the loop. A new session in each round would forget everything.
AgentSession session = await agent.CreateSessionAsync();
Console.WriteLine("Ask me something, or type exit to stop.");

while (true)
{
    Console.Write("You: ");
    string? question = Console.ReadLine();

    // ReadLine returns null when the input is closed, for example with Ctrl+Z and Enter.
    if (question is null || question.Trim().Equals("exit", StringComparison.OrdinalIgnoreCase))
    {
        break;
    }

    // An empty line is not a question, so do not send it to the model.
    if (string.IsNullOrWhiteSpace(question))
    {
        continue;
    }

    Console.WriteLine($"Agent: {await agent.RunAsync(question, session)}");
}
