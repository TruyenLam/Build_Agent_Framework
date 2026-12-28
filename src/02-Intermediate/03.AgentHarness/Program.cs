using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Shared;

// The harness adds a to-do list and modes to a model, so that it can do longer tasks.
AIAgent agent = ModelClient.Create().AsHarnessAgent(new HarnessAgentOptions
{
    Name = "PlannerAgent",
    ChatOptions = new ChatOptions
    {
        // Without the last sentence, a model may claim that it booked a table or bought the food.
        Instructions = "You help to plan meals. Use at most three to-do items. " +
            "Do not ask questions. Make reasonable choices yourself, and keep your answers brief. " +
            "You can only write text. You cannot book, buy or send anything, so never say that you did.",
    },

    AgentModeProviderOptions = new AgentModeProviderOptions
    {
        Modes =
        [
            new("plan", "Put the steps on the to-do list. Do not do the steps yet."),
            new("execute", "Do every step on the to-do list and mark each step as complete."),
        ],
        DefaultMode = "plan",

        // Only this program may change the mode. The agent cannot switch to execute mode by itself.
        DisableModeSetTool = true,
    },

    // These extras are on by default. This lesson does not need them.
    DisableFileMemory = true,
    DisableWebSearch = true,
    DisableAgentSkillsProvider = true,
});

AgentModeProvider modes = agent.GetService<AgentModeProvider>()!;
TodoProvider todos = agent.GetService<TodoProvider>()!;
AgentSession session = await agent.CreateSessionAsync();

Console.WriteLine("--- Plan ---");
Console.WriteLine(await agent.RunAsync("Write a birthday menu for six people, with a shopping list. Put the steps on your to-do list.", session));
await PrintTodosAsync();

Console.Write("Press Enter to accept the plan, or type anything else to stop: ");
if (!string.IsNullOrEmpty(Console.ReadLine()))
{
    return;
}

await modes.SetModeAsync(session, "execute");

Console.WriteLine("--- Execute ---");
Console.WriteLine(await agent.RunAsync("The plan is good. Do every step and write the result.", session));
await PrintTodosAsync();

async Task PrintTodosAsync()
{
    foreach (TodoItem todo in await todos.GetAllTodosAsync(session))
    {
        Console.WriteLine($"[{(todo.IsComplete ? "x" : " ")}] {todo.Title}");
    }
}
