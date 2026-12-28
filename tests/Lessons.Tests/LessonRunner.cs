using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json.Nodes;

namespace Lessons.Tests;

/// <summary>Runs a copy of a lesson, or of its sample answer, as a separate program.</summary>
internal static class LessonRunner
{
    /// <summary>Two apps that may use the lessons with an API key.</summary>
    public const string WebKey = "key-of-the-web-app";

    public const string MobileKey = "key-of-the-mobile-app";

    /// <summary>Runs a lesson once, or several times in the same folder, and returns everything it printed.</summary>
    public static async Task<(string Output, FakeModelServer Server)> RunAsync(
        string lesson, string input = "", int runs = 1, params ToolCall?[] script)
    {
        await using FakeModelServer server = await FakeModelServer.StartAsync(script);
        string folder = CopyLesson(lesson);
        string output = "";
        try
        {
            for (int run = 0; run < runs; run++)
            {
                output += await RunOnceAsync(lesson, folder, server, input);
            }

            return (output, server);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>Starts a lesson that is a web server, and stops it after the test has used it.</summary>
    public static Task RunServerAsync(string lesson, Func<HttpClient, FakeModelServer, Task> test, params ToolCall?[] script) =>
        RunServerAsync(lesson, runs: 1, test, script);

    /// <summary>Does the same several times in the same folder, as if the server restarts.</summary>
    public static async Task RunServerAsync(string lesson, int runs, Func<HttpClient, FakeModelServer, Task> test, params ToolCall?[] script)
    {
        await using FakeModelServer server = await FakeModelServer.StartAsync(script);
        string folder = CopyLesson(lesson);
        try
        {
            for (int run = 0; run < runs; run++)
            {
                await RunServerOnceAsync(lesson, folder, server, test);
            }
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static async Task RunServerOnceAsync(string lesson, string folder, FakeModelServer server, Func<HttpClient, FakeModelServer, Task> test)
    {
        using Process process = StartLesson(lesson, folder, server, "--urls", "http://127.0.0.1:0");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        try
        {
            const string Marker = "Now listening on: ";
            string? line;
            do
            {
                line = await process.StandardOutput.ReadLineAsync(timeout.Token);
                Assert.True(line is not null, "The server stopped before it was ready.");
            }
            while (!line.Contains(Marker));

            // Keep reading, or the server stops when nobody takes its log.
            _ = process.StandardOutput.ReadToEndAsync(timeout.Token);

            string address = line[(line.IndexOf(Marker, StringComparison.Ordinal) + Marker.Length)..];
            using var http = new HttpClient { BaseAddress = new Uri(address), Timeout = TimeSpan.FromSeconds(60) };
            await test(http, server);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync();
            }
        }
    }

    /// <summary>Sends JSON to a server and returns the JSON that comes back.</summary>
    public static async Task<JsonNode> PostAsync(this HttpClient http, string path, object request)
    {
        using HttpResponseMessage response = await http.PostAsJsonAsync(path, request);
        string body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, body);
        return JsonNode.Parse(body)!;
    }

    /// <summary>Sends JSON to a server and returns only the status code.</summary>
    public static async Task<HttpStatusCode> PostForStatusAsync(this HttpClient http, string path, object request)
    {
        using HttpResponseMessage response = await http.PostAsJsonAsync(path, request);
        return response.StatusCode;
    }

    /// <summary>Waits until something is true, for at most 30 seconds.</summary>
    public static async Task WaitUntilAsync(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        while (!condition())
        {
            await Task.Delay(50, timeout.Token);
        }
    }

    private static async Task<string> RunOnceAsync(string lesson, string folder, FakeModelServer server, string input)
    {
        using Process process = StartLesson(lesson, folder, server);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        try
        {
            Task<string> output = process.StandardOutput.ReadToEndAsync(timeout.Token);
            Task<string> errors = process.StandardError.ReadToEndAsync(timeout.Token);
            await process.StandardInput.WriteAsync(input);
            process.StandardInput.Close();
            await process.WaitForExitAsync(timeout.Token);
            Assert.True(process.ExitCode == 0, $"{lesson} exited with code {process.ExitCode}.\n{await output}\n{await errors}");
            return await output;
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync();
            }
        }
    }

    private static Process StartLesson(string lesson, string folder, FakeModelServer server, params string[] arguments)
    {
        var start = new ProcessStartInfo("dotnet", [Path.Combine(folder, $"{Path.GetFileName(lesson)}.dll"), .. arguments])
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = folder,
            Environment =
            {
                ["AI_ENDPOINT"] = server.Endpoint,
                ["AI_MODEL"] = "fake",
                ["AI_API_KEY"] = "fake",
                ["CLIENT_KEYS"] = $"web={WebKey};mobile={MobileKey}",
            },
        };

        return Process.Start(start)!;
    }

    /// <summary>Copies a lesson, so that a test never reads or changes files that the learner's own runs have saved.</summary>
    private static string CopyLesson(string lesson)
    {
        string build = Path.Combine(
            Metadata("RepositoryRoot").Replace('\\', Path.DirectorySeparatorChar),
            Metadata("LessonFolder"), lesson, "bin", Metadata("Configuration"), "net10.0");

        string copy = Directory.CreateTempSubdirectory("lesson-").FullName;
        CopyDirectory(build, copy);
        return copy;
    }

    private static void CopyDirectory(string from, string to)
    {
        foreach (string file in Directory.GetFiles(from).Where(file => Path.GetFileName(file) != "memory.json"))
        {
            File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
        }

        foreach (string directory in Directory.GetDirectories(from).Where(directory => Path.GetFileName(directory) is not ("checkpoints" or "data")))
        {
            CopyDirectory(directory, Directory.CreateDirectory(Path.Combine(to, Path.GetFileName(directory))).FullName);
        }
    }

    public static string Metadata(string key) =>
        typeof(LessonRunner).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(item => item.Key == key).Value!;
}
