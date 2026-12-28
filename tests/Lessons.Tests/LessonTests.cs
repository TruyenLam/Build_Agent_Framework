using System.Diagnostics;
using System.Reflection;

namespace Lessons.Tests;

/// <summary>Runs every lesson as a separate program, the same way a learner does.</summary>
public class LessonTests
{
    [Fact]
    public async Task TalkToAModel_prints_the_answer()
    {
        (string output, _) = await RunAsync("00-Start-Here/01.TalkToAModel");

        Assert.Contains("Fake answer", output);
    }

    [Fact]
    public async Task FirstAgent_prints_a_complete_and_a_streamed_answer()
    {
        (string output, FakeModelServer server) = await RunAsync("01-Basics/01.FirstAgent");

        Assert.Equal(2, output.Split("Fake answer").Length - 1);
        Assert.Contains(server.Requests, request => request["stream"]?.GetValue<bool>() == true);
    }

    [Fact]
    public async Task Tools_runs_the_function_and_uses_its_result()
    {
        (string output, FakeModelServer server) = await RunAsync("01-Basics/02.Tools");

        Assert.Contains("[tool] GetWeather(\"Amsterdam\")", output);
        Assert.Contains("Tool said: \"The weather in Amsterdam is cloudy", output);
        Assert.Equal("GetWeather", server.Requests.First()["tools"]![0]!["function"]!["name"]!.GetValue<string>());
    }

    [Fact]
    public async Task Conversations_sends_history_only_with_a_session()
    {
        (_, FakeModelServer server) = await RunAsync("01-Basics/03.Conversations");

        bool[] knowsAlice = [.. server.Requests.Select(request => request.ToJsonString().Contains("Alice"))];
        Assert.Equal([true, true, false, true], knowsAlice);
    }

    [Fact]
    public async Task StructuredOutput_fills_the_record()
    {
        (string output, _) = await RunAsync("02-Intermediate/01.StructuredOutput");

        Assert.Contains("Pancakes", output);
        Assert.Contains("flour, milk, eggs", output);
    }

    [Fact]
    public async Task FirstWorkflow_runs_both_steps_without_a_model()
    {
        (string output, FakeModelServer server) = await RunAsync("03-Advanced/01.FirstWorkflow");

        Assert.Contains("Uppercase: HELLO, WORLD!", output);
        Assert.Contains("Reverse: !DLROW ,OLLEH", output);
        Assert.Empty(server.Requests);
    }

    [Fact]
    public async Task SequentialAgents_runs_the_writer_before_the_reviewer()
    {
        (string output, FakeModelServer server) = await RunAsync("03-Advanced/02.SequentialAgents");

        Assert.InRange(output.IndexOf("[Writer]", StringComparison.Ordinal), 0, output.IndexOf("[Reviewer]", StringComparison.Ordinal));
        Assert.Equal(2, server.Requests.Count);
        Assert.Contains("Fake answer", server.Requests.Last().ToJsonString());
    }

    [Fact]
    public void A_missing_key_gives_a_clear_message()
    {
        string? endpoint = Environment.GetEnvironmentVariable("AI_ENDPOINT");
        string? key = Environment.GetEnvironmentVariable("AI_API_KEY");
        try
        {
            Environment.SetEnvironmentVariable("AI_ENDPOINT", null);
            Environment.SetEnvironmentVariable("AI_API_KEY", null);
            var error = Assert.Throws<InvalidOperationException>(() => Shared.ModelClient.Create());
            Assert.Contains("AI_API_KEY", error.Message);

            // A model on this computer needs no key.
            Environment.SetEnvironmentVariable("AI_ENDPOINT", "http://localhost:11434/v1");
            Assert.NotNull(Shared.ModelClient.Create());
        }
        finally
        {
            Environment.SetEnvironmentVariable("AI_ENDPOINT", endpoint);
            Environment.SetEnvironmentVariable("AI_API_KEY", key);
        }
    }

    [Theory]
    [InlineData("README.md")]
    [InlineData("MEMORY.md")]
    [InlineData("AgentFrameworkLearning.slnx")]
    [InlineData("docs/learning-path.md")]
    [InlineData("docs/study-plan.md")]
    [InlineData("docs/my-progress.template.md")]
    [InlineData("docs/codegraph.md")]
    public void Every_lesson_is_listed(string file)
    {
        string root = Metadata("RepositoryRoot").Replace('\\', Path.DirectorySeparatorChar);
        string text = File.ReadAllText(Path.Combine(root, file));

        IEnumerable<string> lessons = Directory.GetDirectories(Path.Combine(root, "src"), "0*")
            .SelectMany(level => Directory.GetDirectories(level))
            .Select(lesson => Path.GetFileName(lesson));

        Assert.All(lessons, lesson => Assert.Contains(lesson, text));
    }

    private static async Task<(string Output, FakeModelServer Server)> RunAsync(string lesson)
    {
        await using FakeModelServer server = await FakeModelServer.StartAsync();

        string name = Path.GetFileName(lesson);
        string dll = Path.Combine(
            Metadata("RepositoryRoot").Replace('\\', Path.DirectorySeparatorChar),
            "src", lesson, "bin", Metadata("Configuration"), "net10.0", $"{name}.dll");

        var start = new ProcessStartInfo("dotnet", [dll])
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            Environment =
            {
                ["AI_ENDPOINT"] = server.Endpoint,
                ["AI_MODEL"] = "fake",
                ["AI_API_KEY"] = "fake",
            },
        };

        using Process process = Process.Start(start)!;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        try
        {
            Task<string> output = process.StandardOutput.ReadToEndAsync(timeout.Token);
            Task<string> errors = process.StandardError.ReadToEndAsync(timeout.Token);
            await process.WaitForExitAsync(timeout.Token);
            Assert.True(process.ExitCode == 0, $"{name} exited with code {process.ExitCode}.\n{await output}\n{await errors}");
            return (await output, server);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
    }

    private static string Metadata(string key) =>
        typeof(LessonTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(item => item.Key == key).Value!;
}
