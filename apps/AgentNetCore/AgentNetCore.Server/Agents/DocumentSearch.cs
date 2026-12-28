using Microsoft.Agents.AI;

namespace AgentNetCore.Agents;

/// <summary>Finds the documents that share the most words with the question.</summary>
internal sealed class DocumentSearch(string folder)
{
    public TextSearchProvider CreateProvider() => new(SearchAsync, new TextSearchProviderOptions
    {
        SearchTime = TextSearchProviderOptions.TextSearchBehavior.BeforeAIInvoke,

        // Also search with the last questions, so that "And how long does it take?" still finds the right document.
        RecentMessageMemoryLimit = 2,
    });

    private async Task<IEnumerable<TextSearchProvider.TextSearchResult>> SearchAsync(
        string question, CancellationToken cancellationToken)
    {
        HashSet<string> questionWords = GetWords(question);
        var found = new List<(int Score, TextSearchProvider.TextSearchResult Result)>();

        foreach (string file in Directory.GetFiles(folder, "*.md"))
        {
            string text = await File.ReadAllTextAsync(file, cancellationToken);
            int score = GetWords(text).Count(questionWords.Contains);
            if (score > 0)
            {
                found.Add((score, new() { SourceName = Path.GetFileName(file), Text = text }));
            }
        }

        return found.OrderByDescending(item => item.Score).Take(2).Select(item => item.Result);
    }

    private static HashSet<string> GetWords(string text) =>
        text.Split([' ', '.', ',', '?', '!', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Where(word => word.Length > 3)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
}
