using System.ComponentModel;
using AgentNetCore.Data;
using AgentNetCore.Security;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace AgentNetCore.Agents;

/// <summary>Keeps facts about one user for all conversations of that user.</summary>
internal sealed class UserMemory(AppDatabase database, User user) : AIContextProvider
{
    private const int MaximumFacts = 30;

    protected override ValueTask<AIContext> ProvideAIContextAsync(InvokingContext context, CancellationToken cancellationToken = default)
    {
        List<string> facts = Load();
        return ValueTask.FromResult(new AIContext
        {
            Instructions = facts.Count == 0 ? null : $"Facts about the user:\n- {string.Join("\n- ", facts)}",
            Tools =
            [
                AIFunctionFactory.Create(Remember, name: nameof(Remember)),
                AIFunctionFactory.Create(Forget, name: nameof(Forget)),
            ],
        });
    }

    [Description("Save one lasting fact about the user, such as a preference. Do not save facts about customers.")]
    private string Remember([Description("The fact, as one short sentence.")] string fact)
    {
        if (fact.Length > 200 || Load().Count >= MaximumFacts)
        {
            return "Not saved: the fact is too long, or there are too many facts.";
        }

        database.Execute("INSERT OR IGNORE INTO facts VALUES ($user, $fact)", ("$user", user.Name), ("$fact", fact));
        return "Saved.";
    }

    [Description("Remove a saved fact about the user that is no longer true.")]
    private string Forget([Description("The exact text of the saved fact.")] string fact) =>
        database.Execute("DELETE FROM facts WHERE user = $user AND fact = $fact", ("$user", user.Name), ("$fact", fact)) == 0
            ? "Nothing was removed. Use the exact text of the fact."
            : "Removed.";

    private List<string> Load() =>
        database.Query("SELECT fact FROM facts WHERE user = $user ORDER BY rowid", row => row.GetString(0), ("$user", user.Name));
}
