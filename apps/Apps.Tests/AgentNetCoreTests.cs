using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Lessons.Tests;
using ModelContextProtocol.Client;
using static Lessons.Tests.LessonRunner;

namespace Apps.Tests;

/// <summary>Runs the server of AgentNetCore with a fake model, and talks to it in the same way as the user interface.</summary>
public class AgentNetCoreTests
{
    private const string App = "AgentNetCore/AgentNetCore.Server";

    // The server inherits this setting. Without it, there is no demo sign-in.
    public AgentNetCoreTests() => Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development");

    [Fact]
    public async Task Material_waits_for_a_yes_even_after_a_restart()
    {
        string? id = null;
        await RunServerAsync(App, runs: 2, async (http, server) =>
        {
            await SignInAsync(http, "Mia");
            if (id is null)
            {
                JsonNode[] question = await ChatAsync(http, new { message = "Issue the fabric for order 1001" });
                JsonNode tool = question.Single(step => step["type"]!.GetValue<string>() == "tool")["tool"]!;
                Assert.Equal("waiting", tool["approval"]!.GetValue<string>());
                Assert.Contains("Costa Clara", tool["details"]!.GetValue<string>());
                Assert.Contains("374 m needed, 0 already issued, 500 in stock", tool["details"]!.GetValue<string>());
                id = question[^1]["conversation"]!["id"]!.GetValue<string>();

                // Another user can neither read it nor decide.
                await SignInAsync(http, "Noah");
                Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync($"/api/conversations/{id}")).StatusCode);
                Assert.Equal(HttpStatusCode.NotFound, await http.PostForStatusAsync("/api/chat", new { conversationId = id, allowed = true }));
                return;
            }

            Assert.DoesNotContain("Issued 374", server.Requests.Last().ToJsonString());
            Assert.Contains("Issued 374 m of Pique fabric navy for order 1001. 126 m are left in stock.", ToResults(await ChatAsync(http, new { conversationId = id, allowed = true })));
            Assert.Equal(HttpStatusCode.Conflict, await http.PostForStatusAsync("/api/chat", new { conversationId = id, allowed = true }));
            Assert.Contains("allowed", await http.GetStringAsync($"/api/conversations/{id}"));

            Assert.Equal(HttpStatusCode.NoContent, (await http.DeleteAsync($"/api/conversations/{id}")).StatusCode);
            Assert.Equal("[]", await http.GetStringAsync("/api/conversations"));
        }, new ToolCall("IssueMaterial", """{"orderNumber":1001,"material":"pique fabric navy","quantity":374}"""), null);
    }

    [Theory]
    [InlineData("Mia", 1001, 400, "the order needs only 374 m more. Only a manager")]
    [InlineData("Noah", 1001, 400, "Issued 400 m")]
    [InlineData("Noah", 1001, 501, "there are 500 m in stock")]
    [InlineData("Noah", 1003, 100, "the order is planned")]
    [InlineData("Noah", 1002, 100, "does not use this material")]
    public Task The_code_checks_each_issue(string user, int order, int quantity, string expected) => RunServerAsync(App, async (http, _) =>
    {
        await SignInAsync(http, user);
        string id = await StartAsync(http, "Issue fabric");
        Assert.Contains(expected, ToResults(await ChatAsync(http, new { conversationId = id, allowed = true })));
    }, new ToolCall("IssueMaterial", $$"""{"orderNumber":{{order}},"material":"Pique fabric navy","quantity":{{quantity}}}"""), null);

    [Fact]
    public Task A_new_message_instead_of_a_decision_means_no() => RunServerAsync(App, async (http, server) =>
    {
        await SignInAsync(http, "Mia");
        string id = await StartAsync(http, "Issue the fabric for order 1001");
        JsonNode[] answer = await ChatAsync(http, new { conversationId = id, message = "What does a hoodie cost?" });
        Assert.DoesNotContain(answer, step => step["type"]!.GetValue<string>() == "tool");
        Assert.Contains("denied", await http.GetStringAsync($"/api/conversations/{id}"));
        Assert.Contains("The user said no", server.Requests.Last(request => request["tools"] is not null).ToJsonString());
        Assert.DoesNotContain("Issued 374", server.Requests.Last().ToJsonString());
    }, new ToolCall("IssueMaterial", """{"orderNumber":1001,"material":"pique fabric navy","quantity":374}"""), null);

    [Fact]
    public Task The_assistant_remembers_a_fact_for_one_user() => RunServerAsync(App, async (http, server) =>
    {
        await SignInAsync(http, "Mia");
        await StartAsync(http, "I like tables.");
        await StartAsync(http, "Hello");
        Assert.Contains("Likes tables.", LastAssistantRequest());
        await SignInAsync(http, "Noah");
        await StartAsync(http, "Hello");
        Assert.DoesNotContain("Likes tables.", LastAssistantRequest());

        string LastAssistantRequest() => server.Requests.Last(request => request["tools"] is not null).ToJsonString();
    }, new ToolCall("Remember", """{"fact":"Likes tables."}"""), null, null, null);

    [Fact]
    public Task Three_agents_write_a_report() => RunServerAsync(App, async (http, server) =>
    {
        await SignInAsync(http, "Mia");
        Assert.Contains("Fake answer", ToText(await ChatAsync(http, new { message = "Write a report" })));
        string[] requests = [.. server.Requests.Select(request => request.ToJsonString())];
        Assert.Contains(requests, request => request.Contains("Check the report"));
        Assert.Contains(requests, request => request.Contains("\"role\":\"tool\"") && request.Contains("data analyst for a clothing factory"));
    }, new ToolCall("WriteReport", """{"subject":"All sales"}"""), new ToolCall("RunQuery", """{"sql":"SELECT count(*) FROM sales, production"}"""), null, null);

    [Fact]
    public Task Other_programs_need_a_key() => RunServerAsync(App, async (http, _) =>
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/api/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, await http.PostForStatusAsync("/mcp", new { }));
        Assert.Equal(HttpStatusCode.BadRequest, await http.PostForStatusAsync("/api/sign-in", new { name = "app:web" }));

        await using McpClient client = await McpClient.CreateAsync(new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = new Uri(http.BaseAddress!, "/mcp"),
            AdditionalHeaders = new Dictionary<string, string> { ["X-Api-Key"] = WebKey },
        }));
        IList<McpClientTool> tools = await client.ListToolsAsync();
        Assert.Equal(4, tools.Count);
        Assert.All(tools, tool => Assert.True(tool.ProtocolTool.Annotations?.ReadOnlyHint));
    });

    [Fact]
    public Task There_is_no_demo_sign_in_in_production()
    {
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Production");
        return RunServerAsync(App, async (http, _) =>
            Assert.Equal(HttpStatusCode.NotFound, await http.PostForStatusAsync("/api/sign-in", new { name = "Noah" })));
    }

    private static async Task SignInAsync(HttpClient http, string name) => await http.PostAsync("/api/sign-in", new { name });

    /// <summary>Starts a conversation and returns its ID.</summary>
    private static async Task<string> StartAsync(HttpClient http, string message) =>
        (await ChatAsync(http, new { message }))[^1]["conversation"]!["id"]!.GetValue<string>();

    /// <summary>Sends a request and returns all steps of the answer.</summary>
    private static async Task<JsonNode[]> ChatAsync(HttpClient http, object request)
    {
        using HttpResponseMessage response = await http.PostAsJsonAsync("/api/chat", request);
        string body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, body);
        JsonNode[] steps = [.. body.Split('\n').Where(line => line.StartsWith("data: ")).Select(line => JsonNode.Parse(line[6..])!)];
        Assert.True(steps[^1]["type"]!.GetValue<string>() == "done", body);
        return steps;
    }

    /// <summary>What the tools gave back.</summary>
    private static string ToResults(JsonNode[] steps) => string.Join("\n", steps.Select(step => step["tool"]?["result"]?.GetValue<string>()));

    private static string ToText(JsonNode[] steps) =>
        string.Concat(steps.Where(step => step["type"]!.GetValue<string>() == "text").Select(step => step["text"]!.GetValue<string>()));
}
