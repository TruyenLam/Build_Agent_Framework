using System.ComponentModel;
using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Shared;

// The facts are in a file next to the program, so they are still there when you run it again.
string file = Path.Combine(AppContext.BaseDirectory, "memory.json");

AIAgent agent = ModelClient.Create().AsAIAgent(new ChatClientAgentOptions
{
    Name = "MemoryAgent",
    ChatOptions = new ChatOptions
    {
        Instructions = "You are a friendly assistant. Keep your answers brief. " +
            "When the user tells you a lasting fact about themselves, save it with the Remember tool. " +
            "When a saved fact is no longer true, remove it with the Forget tool.",
    },
    AIContextProviders = [new FactMemory(file)],
});

Console.WriteLine("--- First conversation ---");
AgentSession first = await agent.CreateSessionAsync();
Console.WriteLine(await agent.RunAsync("Hi! I am a vegetarian.", first));

// A new session has no history. The agent can only know the fact from its memory.
Console.WriteLine("--- Second conversation ---");
AgentSession second = await agent.CreateSessionAsync();
Console.WriteLine(await agent.RunAsync("Suggest one dish for my dinner tonight.", second));

// New: the fact is no longer true.
Console.WriteLine("--- Third conversation ---");
AgentSession third = await agent.CreateSessionAsync();
Console.WriteLine(await agent.RunAsync("I am not a vegetarian any more. I eat meat again.", third));

Console.WriteLine($"The memory is in {file}");

// The framework asks a context provider for extra information before the agent answers.
internal sealed class FactMemory(string file) : AIContextProvider
{
    protected override ValueTask<AIContext> ProvideAIContextAsync(
        InvokingContext context, CancellationToken cancellationToken = default)
    {
        List<string> facts = Load();

        return ValueTask.FromResult(new AIContext
        {
            Instructions = facts.Count == 0
                ? "You know nothing about the user yet."
                : $"Facts about the user from earlier conversations:\n- {string.Join("\n- ", facts)}",
            Tools =
            [
                AIFunctionFactory.Create(Remember, name: nameof(Remember)),
                AIFunctionFactory.Create(Forget, name: nameof(Forget)),
            ],
        });
    }

    [Description("Save one lasting fact about the user for later conversations.")]
    private string Remember([Description("The fact, as one short sentence.")] string fact)
    {
        Console.WriteLine($"[memory] {fact}");

        List<string> facts = Load();
        if (!facts.Contains(fact))
        {
            facts.Add(fact);
            File.WriteAllText(file, JsonSerializer.Serialize(facts));
        }

        return "Saved.";
    }

    // New: the model must repeat the fact exactly, so a wrong text removes nothing.
    [Description("Remove one saved fact that is no longer true.")]
    private string Forget([Description("The exact text of the saved fact.")] string fact)
    {
        List<string> facts = Load();
        if (facts.RemoveAll(saved => saved.Equals(fact, StringComparison.OrdinalIgnoreCase)) == 0)
        {
            return $"Nothing was removed. The saved facts are: {string.Join(" | ", facts)}";
        }

        Console.WriteLine($"[memory] Removed: {fact}");
        File.WriteAllText(file, JsonSerializer.Serialize(facts));
        return "Removed.";
    }

    private List<string> Load() =>
        File.Exists(file) ? JsonSerializer.Deserialize<List<string>>(File.ReadAllText(file)) ?? [] : [];
}
