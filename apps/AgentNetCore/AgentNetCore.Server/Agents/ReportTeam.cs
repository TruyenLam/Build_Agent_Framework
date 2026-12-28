using System.ComponentModel;
using AgentNetCore.Data;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;

namespace AgentNetCore.Agents;

/// <summary>Three specialists. The assistant can ask the analyst alone, or let all three write a report one after the other.</summary>
internal sealed class ReportTeam(IChatClient model, FactoryData data)
{
    [Description("Ask the data analyst a question about two years of sales and production: revenue, pieces, market, style, colour, size, sewing line, defects, fabric use and time.")]
    public async Task<string> AskAnalyst(
        [Description("The complete question. The analyst does not see the conversation.")] string question, CancellationToken cancellationToken) =>
        (await CreateAnalyst().RunAsync(question, cancellationToken: cancellationToken)).Text;

    [Description("Let the team write a short report about sales or production. This takes up to a minute, so use it only when the user asks for a report.")]
    public async Task<string> WriteReport(
        [Description("What the report is about, in one or two sentences.")] string subject, CancellationToken cancellationToken)
    {
        AIAgent writer = model.AsAIAgent(
            instructions: "Write a business report from the facts of the analyst. Use a title, three short sections and at most 200 words. Use only numbers that the analyst gave.",
            name: "Writer");
        AIAgent reviewer = model.AsAIAgent(
            instructions: "Check the report against the facts of the analyst. Correct wrong numbers and unclear sentences. Reply with the final report only.",
            name: "Reviewer");

        Workflow workflow = AgentWorkflowBuilder.BuildSequential([CreateAnalyst(), writer, reviewer]);
        await using StreamingRun run = await InProcessExecution.RunStreamingAsync(
            workflow, new List<ChatMessage> { new(ChatRole.User, subject) }, cancellationToken: cancellationToken);
        await run.TrySendMessageAsync(new TurnToken(emitEvents: true));

        string report = "The report could not be written.";
        await foreach (WorkflowEvent workflowEvent in run.WatchStreamAsync(cancellationToken))
        {
            if (workflowEvent is WorkflowOutputEvent output && output.Is(out List<ChatMessage>? messages))
            {
                report = messages.LastOrDefault(message => message.AuthorName == "Reviewer" && message.Text.Length > 0)?.Text ?? report;
            }
            else if (workflowEvent is WorkflowErrorEvent error)
            {
                throw new InvalidOperationException("The report workflow failed.", error.Exception);
            }
        }

        return report;
    }

    private AIAgent CreateAnalyst() => model.AsAIAgent(
        instructions: $"""
            You are a data analyst for a clothing factory. The data ends on 31 December 2026, and today is 4 January 2027. All money is in dollars.
            Use the RunQuery tool to read a DuckDB database. Start with the big picture, then compare the parts. Use at most six queries.
            Name only facts that the data shows. The data can show where and when something changed, but not always why.
            Answer with the most important numbers in at most six sentences.

            The tables:
            {data.Describe()}
            """,
        name: "Analyst",
        tools: [AIFunctionFactory.Create(data.RunQuery, name: nameof(data.RunQuery))]);
}
