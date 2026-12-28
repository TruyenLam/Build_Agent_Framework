using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Shared;

IChatClient model = ModelClient.Create();

AIAgent reception = model.AsAIAgent(
    instructions: "You are the receptionist of a hotel. Hand the guest over to the right colleague. " +
        // New: say what to do when nobody fits. Otherwise the model may choose a wrong colleague.
        "If no colleague can help, say that you are sorry and that the hotel cannot answer this. Never answer the question yourself.",
    name: "Reception",
    description: "Finds the right colleague for a guest.");

AIAgent restaurant = model.AsAIAgent(
    instructions: "You work in the hotel restaurant. Breakfast is from 7 to 10. Answer in one sentence.",
    name: "Restaurant",
    description: "Answers questions about food and meals.");

AIAgent housekeeping = model.AsAIAgent(
    instructions: "You work in housekeeping. Extra towels are in the cupboard on each floor. Answer in one sentence.",
    name: "Housekeeping",
    description: "Answers questions about rooms, towels and cleaning.");

// New: one more colleague.
AIAgent parking = model.AsAIAgent(
    instructions: "You manage the hotel car park. Parking costs 15 euros a night. The entrance is behind the hotel. Answer in one sentence.",
    name: "Parking",
    description: "Answers questions about parking and cars.");

// New: nobody in the hotel knows the answer to the last question.
foreach (string question in new[] { "Where can I park my car?", "Who won the football match last night?" })
{
    // The descriptions tell the receptionist what each colleague can do.
    Workflow workflow = AgentWorkflowBuilder
        .CreateHandoffBuilderWith(reception)
        .WithHandoffs(reception, [restaurant, housekeeping, parking])
        .Build();

    Console.WriteLine($"Guest: {question}");

    var input = new List<ChatMessage> { new(ChatRole.User, question) };
    await using StreamingRun run = await InProcessExecution.RunStreamingAsync(workflow, input);
    await run.TrySendMessageAsync(new TurnToken(emitEvents: true));

    await foreach (WorkflowEvent workflowEvent in run.WatchStreamAsync())
    {
        if (workflowEvent is WorkflowOutputEvent output && output.Is(out List<ChatMessage>? messages))
        {
            foreach (ChatMessage message in messages.Where(message => message.Role == ChatRole.Assistant && message.Text.Length > 0))
            {
                Console.WriteLine($"[{message.AuthorName}] {message.Text}");
            }
        }
        else if (workflowEvent is WorkflowErrorEvent error)
        {
            Console.Error.WriteLine($"The workflow failed: {error.Exception?.Message}");
            Environment.ExitCode = 1;
        }
    }
}
