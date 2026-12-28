using System.ComponentModel;
using System.Threading.Channels;
using AgentCompany.Company;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace AgentCompany.Office;

/// <summary>One thing that happened. The user interface shows it at once.</summary>
internal sealed record OfficeEvent(string Type, string? Text = null, OfficeTask? Task = null, OfficeMessage? Message = null, Proposal? Proposal = null);

/// <summary>The work on one question of the user. It creates the agents, and carries every message between them.</summary>
internal sealed class OfficeRun(IChatClient model, CompanyDatabase database, Factory factory, Proposals proposals, OfficeLog log, OfficeTask task, ChannelWriter<OfficeEvent> events, ILogger logger)
{
    // Every message costs money, so the number of messages has a limit. The code counts, because a model can forget to stop.
    private const int MaximumMessages = 20;

    // The coordinator asks Production, Production asks Purchasing, Purchasing asks Accounting: that is the longest chain.
    private const int MaximumDepth = 3;

    private readonly DepartmentTools _tools = new(database, factory, proposals, task.Id, proposal => events.TryWrite(new OfficeEvent("proposal", Proposal: proposal)));

    private int _messages;

    /// <summary>Lets the coordinator work on the question, and returns the final answer.</summary>
    public async Task<string> RunAsync(IReadOnlyList<OfficeTask> earlier, CancellationToken cancellationToken)
    {
        AIAgent coordinator = CreateAgent(
            Departments.Coordinator,
            """
            You lead the office of Heron Garments, a small clothing factory, and answer the questions of the owner.
            You have no data yourself. Ask only the departments that you need, with short questions. When questions do not depend on each other, ask them in the same step.
            A department does not see this conversation, so give it the facts that it needs, but only facts that the owner or a department has told you.
            Always give the pieces for each size, S, M, L and XL, because the fabric and the stock depend on the size.
            Ask Finished Goods first what is free, so that Production makes only the rest. Production finds out by itself which materials are missing and when they arrive. Ask Accounting last, when you know the price and the extra costs.
            If two answers do not fit together, ask again once. Look for a way to reach what the owner wants, such as a faster supplier.
            If the owner only asks a question, answer it, and do not ask for proposals.
            If the owner wants something done or prepared, and you already know the facts, do not ask for them again. Choose one plan, and tell the departments exactly what to propose:
            Purchasing the material, quantity and supplier, Production the product, pieces for each size and first week, and Sales the customer, product, pieces for each size, price and date. Ask all of them that the plan needs.
            The owner decides about proposals with a button, so never say that a proposal is already carried out.
            Answer with a clear yes, no or result first, then the reasons with numbers in at most five bullet points. You may use Markdown.
            """,
            parent: null, waiting: []);

        // The coordinator remembers the last questions. The departments only see what somebody asks them.
        List<ChatMessage> conversation = [];
        foreach (OfficeTask item in earlier.Where(item => item.Answer.Length > 0).TakeLast(5))
        {
            conversation.Add(new ChatMessage(ChatRole.User, item.Question));
            conversation.Add(new ChatMessage(ChatRole.Assistant, item.Answer));
        }

        string decisions = string.Join("\n", proposals.List().Select(item => $"{item.Id}. {item.Description}: {item.Status}"));
        conversation.Add(new ChatMessage(ChatRole.User, decisions.Length == 0 ? task.Question : $"{task.Question}\n\nThe proposals until now:\n{decisions}"));

        string answer = "";
        await foreach (AgentResponseUpdate update in coordinator.RunStreamingAsync(conversation, cancellationToken: cancellationToken))
        {
            if (update.Contents.OfType<FunctionCallContent>().Any() && answer.Length > 0)
            {
                // The coordinator was only thinking aloud before it asked somebody. The answer comes later.
                answer = "";
                events.TryWrite(new OfficeEvent("clear"));
            }

            if (update.Text.Length > 0)
            {
                answer += update.Text;
                events.TryWrite(new OfficeEvent("text", update.Text));
            }
        }

        return answer;
    }

    /// <summary>Brings a question to a department and the answer back. This is how all agents talk to each other.</summary>
    private async Task<string> AskAsync(string sender, OfficeMessage? parent, string[] waiting, string receiver, string question, CancellationToken cancellationToken)
    {
        if (Array.Find(Departments.All, item => item.Name.Equals(receiver, StringComparison.OrdinalIgnoreCase)) is not { } department)
        {
            return $"There is no such department. Choose one of: {string.Join(", ", Departments.All.Select(item => item.Name))}.";
        }

        // If Sales waits for Production, Production cannot ask Sales, or both would wait for ever.
        if (department.Name == sender || waiting.Contains(department.Name))
        {
            return $"{department.Name} is waiting for your answer, so you cannot ask it now. Answer with what you know.";
        }

        if (waiting.Length >= MaximumDepth || Interlocked.Increment(ref _messages) > MaximumMessages)
        {
            return "No more questions are possible for this task. Answer with what you know, and say what is missing.";
        }

        OfficeMessage message = log.Ask(task.Id, parent?.Id, sender, department.Name, question);
        events.TryWrite(new OfficeEvent("message", Message: message));

        // Each question gets a new agent, so two colleagues can ask the same department at the same time.
        // Its memory is what it has already answered in this task.
        List<ChatMessage> conversation = [];
        foreach (OfficeMessage item in log.AnsweredBy(task.Id, department.Name))
        {
            conversation.Add(new ChatMessage(ChatRole.User, $"{item.Sender} asks: {item.Question}"));
            conversation.Add(new ChatMessage(ChatRole.Assistant, item.Answer));
        }

        conversation.Add(new ChatMessage(ChatRole.User, $"{sender} asks: {question}"));

        AIAgent agent = CreateAgent(
            department.Name,
            $"""
            You are the {department.Name} department of Heron Garments, a small clothing factory. Colleagues ask you questions.
            Your subject: {department.Description}
            Your rules: {department.Rules}
            Use your tools for facts, and never invent a number. Ask a colleague only if your answer is impossible without a fact that you do not have.
            Colleagues can be wrong about your subject. If a question contains something about it that your tools do not show, say so, and do not repeat it.
            When somebody asks you to propose, prepare or order something, call your Propose tool. It changes nothing: it only shows the plan to the owner. A question about prices or dates is not such a request, so do not propose then.
            Propose exactly the quantities that were asked, once, without checking them with a colleague again. A new proposal for the same thing replaces the old one.
            Answer the question in at most four sentences.
            """,
            message, [.. waiting, department.Name]);

        string answer;
        string tools = "";
        try
        {
            AgentResponse response = await agent.RunAsync(conversation, cancellationToken: cancellationToken);
            answer = response.Text.Length > 0 ? response.Text : "No answer.";
            tools = string.Join(", ", response.Messages.SelectMany(item => item.Contents).OfType<FunctionCallContent>()
                .Where(call => call.Name != nameof(AskColleague)).Select(call => call.Name).Distinct());
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested)
        {
            // One department that fails must not stop the others.
            logger.LogError(error, "{Department} could not answer.", department.Name);
            answer = "This department cannot answer at the moment.";
        }

        events.TryWrite(new OfficeEvent("message", Message: log.Answer(message.Id, answer, tools)));
        return answer;
    }

    private AIAgent CreateAgent(string name, string instructions, OfficeMessage? parent, string[] waiting)
    {
        string colleagues = string.Join("\n", Departments.All.Where(item => item.Name != name).Select(item => $"- {item.Name}: {item.Description}"));
        AskColleague ask = (department, question, cancellationToken) => AskAsync(name, parent, waiting, department, question, cancellationToken);
        return model.AsAIAgent(
            instructions: $"{instructions}\nToday is Monday, {CompanyDatabase.Today:yyyy-MM-dd}.\n\nYour colleagues:\n{colleagues}",
            name: name,
            tools: [.. _tools.For(name), AIFunctionFactory.Create(ask, name: nameof(AskColleague), description: "Ask another department a question and wait for the answer.")]);
    }

    private delegate Task<string> AskColleague(
        [Description("The name of the department.")] string department,
        [Description("The question in at most three sentences, with the numbers and dates that the colleague needs.")] string question,
        CancellationToken cancellationToken);
}
