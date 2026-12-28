using System.ComponentModel;
using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace SupportAssistant;

/// <summary>Keeps facts about one customer for all later conversations.</summary>
internal sealed class CustomerMemory(string file) : AIContextProvider
{
    protected override ValueTask<AIContext> ProvideAIContextAsync(
        InvokingContext context, CancellationToken cancellationToken = default)
    {
        List<string> facts = Load();

        return ValueTask.FromResult(new AIContext
        {
            Instructions = facts.Count == 0 ? null : $"Facts about the customer:\n- {string.Join("\n- ", facts)}",
            Tools = [AIFunctionFactory.Create(Remember, name: nameof(Remember))],
        });
    }

    [Description("Save one lasting fact about the customer for later conversations.")]
    private string Remember([Description("The fact, as one short sentence.")] string fact)
    {
        List<string> facts = Load();
        if (!facts.Contains(fact))
        {
            facts.Add(fact);
            File.WriteAllText(file, JsonSerializer.Serialize(facts));
            Console.WriteLine($"[memory] {fact}");
        }

        return "Saved.";
    }

    private List<string> Load() =>
        File.Exists(file) ? JsonSerializer.Deserialize<List<string>>(File.ReadAllText(file)) ?? [] : [];
}
