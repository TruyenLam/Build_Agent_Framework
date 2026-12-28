using System.Runtime.CompilerServices;
using System.Threading.Channels;
using AgentCompany.Company;
using Microsoft.Extensions.AI;

namespace AgentCompany.Office;

/// <summary>Takes the questions of the user, one at a time.</summary>
internal sealed class OfficeService(IChatClient model, CompanyDatabase database, Factory factory, Proposals proposals, OfficeLog log, ILogger<OfficeService> logger)
{
    private static readonly TimeSpan s_maximumTime = TimeSpan.FromMinutes(5);

    // This client runs several tools at the same time, so the coordinator can ask several departments at once.
    private readonly IChatClient _model = model.AsBuilder()
        .UseFunctionInvocation(configure: client =>
        {
            client.AllowConcurrentInvocation = true;
            client.MaximumIterationsPerRequest = 8;
        })
        .Build();

    private int _busy;

    /// <summary>Reserves the office. Call it before AnswerAsync or StartAgain. Returns false while the agents work.</summary>
    public bool TryEnter() => Interlocked.CompareExchange(ref _busy, 1, 0) == 0;

    public void Leave() => Volatile.Write(ref _busy, 0);

    /// <summary>Gives back each step while the agents work.</summary>
    public async IAsyncEnumerable<OfficeEvent> AnswerAsync(string question, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        // Several agents write into the channel at the same time, and the browser reads from it.
        Channel<OfficeEvent> events = Channel.CreateUnbounded<OfficeEvent>();
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        stop.CancelAfter(s_maximumTime);
        Task work = Task.CompletedTask;
        try
        {
            List<OfficeTask> earlier = log.Tasks();
            OfficeTask task = log.StartTask(question);
            events.Writer.TryWrite(new OfficeEvent("task", Task: task));
            work = WorkAsync(task, earlier, events.Writer, stop.Token);
            await foreach (OfficeEvent item in events.Reader.ReadAllAsync(cancellationToken))
            {
                yield return item;
            }
        }
        finally
        {
            // If the user stops, the agents must stop too.
            await stop.CancelAsync();
            await work;
            Leave();
        }
    }

    private async Task WorkAsync(OfficeTask task, List<OfficeTask> earlier, ChannelWriter<OfficeEvent> events, CancellationToken cancellationToken)
    {
        string answer;
        try
        {
            answer = await new OfficeRun(_model, database, factory, proposals, log, task, events, logger).RunAsync(earlier, cancellationToken);
        }
        catch (Exception error)
        {
            bool stopped = cancellationToken.IsCancellationRequested;
            if (!stopped)
            {
                logger.LogError(error, "The coordinator could not answer.");
            }

            answer = stopped ? "Stopped before the answer was ready." : "The coordinator could not answer. Please try again.";
        }

        log.FinishTask(task.Id, answer);
        events.TryWrite(new OfficeEvent("done", Task: task with { Answer = answer }));
        events.Complete();
    }
}
