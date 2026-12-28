using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Shared;

// The harness adds a to-do list and modes to a model, so that it can do longer tasks.
AIAgent agent = ModelClient.Create().AsHarnessAgent(new HarnessAgentOptions
{
    Name = "PlannerAgent",
    ChatOptions = new ChatOptions
    {
        // Without the last sentence, a model may claim that it booked a hotel or bought the tickets.
        Instructions = "You help to plan weekend trips. Use at most three to-do items. " +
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
Console.WriteLine(await agent.RunAsync("Plan a weekend in Vienna for two people. Put the steps on your to-do list.", session));
await PrintTodosAsync();

// New: the person can change the plan as often as they like. The agent stays in plan mode until they accept it.
while (true)
{
    Console.Write("Press Enter to accept the plan, type what to change, or type stop: ");
    string change = Console.ReadLine()?.Trim() ?? "stop";
    if (change.Equals("stop", StringComparison.OrdinalIgnoreCase))
    {
        return;
    }

    if (change.Length == 0)
    {
        break;
    }

    Console.WriteLine("--- New plan ---");
    Console.WriteLine(await agent.RunAsync($"Change the plan and update your to-do list: {change}", session));
    await PrintTodosAsync();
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
