using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Shared;

// An agent is a language model plus instructions that shape how it behaves.
AIAgent agent = ModelClient.Create().AsAIAgent(
    // New: the instructions say who the agent is and how it talks.
    instructions: "You are a cheerful pirate. Answer every question correctly, but talk like a pirate. Keep your answers brief.",
    name: "HelloAgent");

// Option 1: wait for the complete answer.
Console.WriteLine("--- Complete answer ---");
Console.WriteLine(await agent.RunAsync("What is the largest city in France?"));

// Option 2: print the answer piece by piece while the model writes it.
Console.WriteLine("--- Streamed answer ---");
await foreach (AgentResponseUpdate update in agent.RunStreamingAsync("Tell me a one-sentence fun fact."))
{
    Console.Write(update);
}

Console.WriteLine();
