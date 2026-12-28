using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Shared;

AIAgent agent = ModelClient.Create().AsAIAgent(
    instructions: "You write short invitations of at most two sentences. Reply with the invitation only.",
    name: "Writer");

var writer = new WriteStep(agent, await agent.CreateSessionAsync());
var publish = new PublishStep();

// A request port is a step where the workflow waits for an answer from outside. It sends a draft and gets a review.
RequestPort<string, Review> person = RequestPort.Create<string, Review>("Person");

// The review decides the next step: back to the writer, or on to publish.
Workflow workflow = new WorkflowBuilder(writer)
    .AddEdge(writer, person)
    .AddEdge<Review>(person, writer, review => review?.Change.Length > 0)
    .AddEdge<Review>(person, publish, review => review?.Change.Length == 0)
    .WithOutputFrom(publish)
    .Build();

var start = new Review(Draft: "", Change: "Invite my colleagues to a picnic in the park on Friday at noon.");
await using StreamingRun run = await InProcessExecution.RunStreamingAsync(workflow, start);

await foreach (WorkflowEvent workflowEvent in run.WatchStreamAsync())
{
    if (workflowEvent is RequestInfoEvent request && request.Request.TryGetDataAs(out string? draft))
    {
        Console.WriteLine($"Draft: {draft}");
        Console.Write("Press Enter to accept it, or type what to change: ");
        string change = Console.ReadLine() ?? "";
        await run.SendResponseAsync(request.Request.CreateResponse(new Review(draft, change)));
    }
    else if (workflowEvent is WorkflowOutputEvent output)
    {
        Console.WriteLine(output.Data);
    }
    else if (workflowEvent is WorkflowErrorEvent error)
    {
        Console.Error.WriteLine($"The workflow failed: {error.Exception?.Message}");
        Environment.ExitCode = 1;
    }
}

// An empty change means that the person accepts the draft.
internal sealed record Review(string Draft, string Change);

internal sealed class WriteStep(AIAgent agent, AgentSession session) : Executor<Review, string>("Writer")
{
    // The session remembers the earlier drafts, so a short remark such as "make it funnier" is enough.
    public override async ValueTask<string> HandleAsync(
        Review message, IWorkflowContext context, CancellationToken cancellationToken = default)
        => (await agent.RunAsync(message.Change, session, cancellationToken: cancellationToken)).Text;
}

internal sealed class PublishStep() : Executor<Review, string>("Publish")
{
    public override ValueTask<string> HandleAsync(
        Review message, IWorkflowContext context, CancellationToken cancellationToken = default)
        => ValueTask.FromResult($"Published: {message.Draft}");
}
