using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Shared;

// The shop and its rules are made up, so the model cannot know them.
string folder = Path.Combine(AppContext.BaseDirectory, "documents");

AIAgent agent = ModelClient.Create().AsAIAgent(new ChatClientAgentOptions
{
    Name = "ShopAgent",
    ChatOptions = new ChatOptions
    {
        Instructions = "You answer questions from customers of a camping shop. " +
            "Use only the documents you are given, and name the document. If the answer is not there, say that you do not know.",
    },

    // Search the documents before each answer, and add what was found to the question.
    AIContextProviders =
    [
        new TextSearchProvider(SearchAsync, new TextSearchProviderOptions
        {
            SearchTime = TextSearchProviderOptions.TextSearchBehavior.BeforeAIInvoke,
        }),
    ],
});

// New: the answer is in the new document, opening-hours.md.
Console.WriteLine(await agent.RunAsync("When is the shop open?"));

// New: the same wish in two ways. Only the first one shares a word with returns.md: "product".
Console.WriteLine(await agent.RunAsync("How do I send back a product?"));
Console.WriteLine(await agent.RunAsync("Can I send something back?"));

// A simple search: count the words that the question and the document share, and keep the best two documents.
async Task<IEnumerable<TextSearchProvider.TextSearchResult>> SearchAsync(string question, CancellationToken cancellationToken)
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

    TextSearchProvider.TextSearchResult[] best = [.. found.OrderByDescending(item => item.Score).Take(2).Select(item => item.Result)];
    Console.WriteLine($"[search] {(best.Length == 0 ? "nothing found" : string.Join(", ", best.Select(result => result.SourceName)))}");
    return best;
}

// Short words such as "do" and "the" say little about the subject, so the search skips them.
static HashSet<string> GetWords(string text) =>
    text.Split([' ', '.', ',', '?', '!', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
        .Where(word => word.Length > 3)
        .ToHashSet(StringComparer.OrdinalIgnoreCase);
