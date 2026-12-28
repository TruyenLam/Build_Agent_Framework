using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Shared;

AIAgent agent = ModelClient.Create().AsAIAgent(
    instructions: "You are a friendly assistant. Keep your answers brief.",
    name: "ConversationAgent");

// A session holds the conversation history. Pass the same session to continue the conversation.
AgentSession session = await agent.CreateSessionAsync();
Console.WriteLine(await agent.RunAsync("My name is Alice and I love hiking.", session));
Console.WriteLine(await agent.RunAsync("What do you remember about me?", session));

// Without that session, the agent starts from nothing.
Console.WriteLine("--- No session ---");
Console.WriteLine(await agent.RunAsync("What do you remember about me?"));

// A session can be saved as JSON and restored later, for example after an app restart.
Console.WriteLine("--- Restored session ---");
JsonElement saved = await agent.SerializeSessionAsync(session);
AgentSession restored = await agent.DeserializeSessionAsync(saved);
Console.WriteLine(await agent.RunAsync("What is my name?", restored));
