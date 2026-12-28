using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Shared;

IChatClient model = ModelClient.Create();

// The main agent reads the names and descriptions to decide who gets which task.
AIAgent food = model.AsAIAgent(
    instructions: "Suggest one local dish for the city you are given. Answer in one sentence.",
    name: "FoodExpert",
    description: "Knows the local food of a city.");

AIAgent sights = model.AsAIAgent(
    instructions: "Suggest one place to visit in the city you are given. Answer in one sentence.",
    name: "SightsExpert",
    description: "Knows the places to visit in a city.");

// New: the third expert. Its description must differ clearly from the other two.
AIAgent transport = model.AsAIAgent(
    instructions: "Say in one sentence how a visitor best uses the public transport of the city you are given.",
    name: "TransportExpert",
    description: "Knows the public transport of a city.");

AIAgent guide = model
    .AsAIAgent(new ChatClientAgentOptions
    {
        Name = "TravelGuide",
        ChatOptions = new ChatOptions
        {
            Instructions = "You make short travel tips. Start one background task for each expert, " +
                "wait until both are complete, and combine their results in three sentences.",
        },
        AIContextProviders = [new BackgroundAgentsProvider([food, sights, transport])],
    })
    .AsBuilder()
    .Use(ShowToolCall)
    .Build();

// The background tasks belong to the session, so this lesson needs one.
AgentSession session = await guide.CreateSessionAsync();
Console.WriteLine(await guide.RunAsync("Give me a tip for one day in Lisbon.", session));

// Middleware that shows when the main agent starts, checks and reads the tasks.
static ValueTask<object?> ShowToolCall(
    AIAgent agent, FunctionInvocationContext context,
    Func<FunctionInvocationContext, CancellationToken, ValueTask<object?>> next, CancellationToken cancellationToken)
{
    Console.WriteLine($"[guide] {context.Function.Name}: {string.Join(", ", context.Arguments.Values)}");
    return next(context, cancellationToken);
}
