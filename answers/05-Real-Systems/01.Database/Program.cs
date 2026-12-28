using DatabaseLesson;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Shared;

// A small shop database in one file. The program makes it again at each start.
string file = Path.Combine(AppContext.BaseDirectory, "shop.db");
ShopDatabase.Create(file);

// New: this class has one fixed query. The model fills in only the values.
using var database = new SalesQueries(file);

AIAgent agent = ModelClient.Create().AsAIAgent(
    instructions: """
        You answer questions about a camping shop. Today is 1 December 2026.
        Use the GetSales tool. Never invent a number. If the tool cannot answer a question, say so. Keep your answers brief.
        """,
    name: "ShopAnalyst",
    tools: [AIFunctionFactory.Create(database.GetSales, name: nameof(database.GetSales))]);

string[] questions =
[
    "What did we sell in Hamburg in 2026?",
    "Which product did we sell most often since January 2025, in all cities?",
    "Which products are out of stock?", // The fixed query cannot answer this one.
];

foreach (string question in questions)
{
    Console.WriteLine($"You: {question}");
    Console.WriteLine($"Agent: {await agent.RunAsync(question)}");
    Console.WriteLine();
}
