using System.ComponentModel;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Shared;

// The descriptions are sent to the model. It reads them to decide when to call the tool.
[Description("Get the weather for a given location.")]
static string GetWeather([Description("The city to get the weather for.")] string location)
{
    // This line shows you when the tool really runs. The weather itself is made up.
    Console.WriteLine($"[tool] GetWeather(\"{location}\")");
    return $"The weather in {location} is cloudy with a high of 15°C.";
}

AIAgent agent = ModelClient.Create().AsAIAgent(
    instructions: "You are a helpful assistant. Use your tools to answer questions about the weather.",
    name: "WeatherAgent",
    tools: [AIFunctionFactory.Create(GetWeather, name: nameof(GetWeather))]);

// The model asks for the tool, the framework runs it, and the model writes the final answer.
Console.WriteLine(await agent.RunAsync("What is the weather like in Amsterdam?"));
