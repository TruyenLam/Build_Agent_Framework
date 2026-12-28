using System.ComponentModel;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Shared;

AIAgent agent = ModelClient.Create().AsAIAgent(
    instructions: "You extract recipe details from text.",
    name: "RecipeAgent");

// RunAsync<T> asks the model for JSON that matches the type, then converts it for you.
AgentResponse<Recipe> response = await agent.RunAsync<Recipe>(
    // New: this text does not say how long it takes.
    "To make pancakes for four people, whisk flour, milk and eggs, then fry them until they are golden.");

// Result is a normal C# object, so the rest of your program can use it safely.
Recipe recipe = response.Result;
Console.WriteLine($"Name:        {recipe.Name}");
Console.WriteLine($"Servings:    {recipe.Servings}");
Console.WriteLine($"Minutes:     {recipe.Minutes?.ToString() ?? "not in the text"}");
Console.WriteLine($"Ingredients: {string.Join(", ", recipe.Ingredients)}");

[Description("Details of a recipe.")]
internal sealed record Recipe(
    [property: Description("The name of the dish.")] string Name,
    [property: Description("How many people it serves.")] int Servings,
    // New: "int?" can be empty, and the description says when to leave it empty.
    [property: Description("Total cooking time in minutes, or null if the text does not say it. Never guess.")] int? Minutes,
    [property: Description("The ingredients, without amounts.")] string[] Ingredients);
