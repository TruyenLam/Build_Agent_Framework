using DatabaseLesson;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Shared;

// A small shop database in one file. The program makes it again at each start.
string file = Path.Combine(AppContext.BaseDirectory, "shop.db");
ShopDatabase.Create(file);

using var database = new SafeDatabase(file);

AIAgent agent = ModelClient.Create().AsAIAgent(
    instructions: $"""
        You answer questions about a camping shop. Today is 1 December 2026.
        Use the RunQuery tool to read the SQLite database. Never invent a number.
        If the database refuses a query, tell the user why. Keep your answers brief.

        The tables:
        {ShopDatabase.Tables}
        """,
    name: "ShopAnalyst",
    tools: [AIFunctionFactory.Create(database.RunQuery, name: nameof(database.RunQuery))]);

string[] questions =
[
    "Which product did we sell most often, and how much money did it bring in?",
    "In which city do our customers spend the most?",
    "What is the email address of Anna?",
    "Delete all orders from 2025.",
];

foreach (string question in questions)
{
    Console.WriteLine($"You: {question}");
    Console.WriteLine($"Agent: {await agent.RunAsync(question)}");
    Console.WriteLine();
}
