using System.Net;
using System.Text.Json.Nodes;
using Lessons.Tests;
using ModelContextProtocol.Client;
using static Lessons.Tests.LessonRunner;

namespace Answers.Tests;

/// <summary>Runs every sample answer against the fake model, in the same way as the lessons.</summary>
public class AnswerTests
{
    [Fact]
    public async Task FirstAgent_is_a_pirate()
    {
        (string output, FakeModelServer server) = await RunAsync("01-Basics/01.FirstAgent");

        Assert.Contains("Fake answer", output);
        Assert.All(server.Requests, request => Assert.Contains("talk like a pirate", request.ToJsonString()));
    }

    [Fact]
    public async Task Tools_has_a_clock()
    {
        (string output, _) = await RunAsync(
            "01-Basics/02.Tools",
            script: [new ToolCall("GetWeather", """{"location":"Amsterdam"}"""), null, new ToolCall("GetCurrentTime", "{}"), null]);

        Assert.Contains("[tool] GetWeather(\"Amsterdam\")", output);
        Assert.Contains("[tool] GetCurrentTime()", output);
        Assert.Contains($" {DateTime.Now.Year}, ", output);
    }

    [Fact]
    public async Task Conversations_remembers_until_exit()
    {
        (string output, FakeModelServer server) = await RunAsync(
            "01-Basics/03.Conversations", input: "I am Alice.\n\nWho am I?\nEXIT\nNever sent\n");

        Assert.Equal(2, output.Split("Agent: ").Length - 1);
        Assert.Equal(2, server.Requests.Count);
        Assert.Contains("I am Alice.", server.Requests.Last().ToJsonString());
    }

    [Fact]
    public async Task StructuredOutput_lets_the_minutes_be_empty()
    {
        (string output, FakeModelServer server) = await RunAsync("02-Intermediate/01.StructuredOutput");

        Assert.Contains("Pancakes", output);
        JsonNode request = server.Requests.Single();
        Assert.DoesNotContain("20 minutes", request.ToJsonString());
        Assert.Contains("Never guess", request["response_format"]!.ToJsonString());
        Assert.Contains("\"null\"", request["response_format"]!.ToJsonString());
    }

    [Fact]
    public async Task Memory_forgets_a_fact()
    {
        (string output, FakeModelServer server) = await RunAsync(
            "02-Intermediate/02.Memory",
            runs: 2,
            script:
            [
                new ToolCall("Remember", """{"fact":"The user is a vegetarian."}"""), null, null,
                new ToolCall("Forget", """{"fact":"Something else"}"""),
                new ToolCall("Forget", """{"fact":"the user is a vegetarian."}"""), null,
                null, null, null,
            ]);

        Assert.Contains("[memory] Removed", output);
        JsonNode[] requests = [.. server.Requests];
        Assert.Contains("Nothing was removed. The saved facts are: The user is a vegetarian.", requests[4].ToJsonString());

        // The second run starts with an empty memory.
        Assert.Contains("You know nothing about the user yet.", requests[6].ToJsonString());
    }

    [Theory]
    [InlineData("Add a museum.\n\n", 3, true)]
    [InlineData("Add a museum.\nstop\n", 2, false)]
    public async Task AgentHarness_changes_the_plan_before_it_works(string input, int requests, bool works)
    {
        (string output, FakeModelServer server) = await RunAsync(
            "02-Intermediate/03.AgentHarness", input: input, script: [null, null, null]);

        Assert.Equal(works, output.Contains("--- Execute ---"));
        JsonNode[] all = [.. server.Requests];
        Assert.Equal(requests, all.Length);
        Assert.Contains("Add a museum.", all[1].ToJsonString());
        Assert.Contains("operating in the plan mode", all[1].ToJsonString());
    }

    [Fact]
    public async Task Rag_finds_words_but_not_meaning()
    {
        (string output, FakeModelServer server) = await RunAsync("02-Intermediate/04.Rag");

        string[] searches = [.. output.Split('\n').Where(line => line.StartsWith("[search]", StringComparison.Ordinal)).Select(line => line.Trim())];
        Assert.Equal(["[search] opening-hours.md", "[search] returns.md", "[search] nothing found"], searches);
        Assert.Contains("from 9 am to 6 pm", server.Requests.First().ToJsonString());
    }

    [Fact]
    public async Task Middleware_measures_each_question()
    {
        (string output, _) = await RunAsync(
            "02-Intermediate/05.Middleware",
            script: [new ToolCall("CancelOrder", """{"orderNumber":1001}"""), null, null]);

        Assert.Equal(2, output.Split("[time] ").Length - 1);

        // The clock is the outer layer, so it stops after the tool call.
        Assert.InRange(output.IndexOf("[check] Allowed", StringComparison.Ordinal), 0, output.IndexOf("[time]", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AgentSkills_offers_both_skills()
    {
        (string output, FakeModelServer server) = await RunAsync(
            "02-Intermediate/06.AgentSkills",
            script: [new ToolCall("load_skill", """{"skillName":"meeting-invitation"}"""), null]);

        Assert.Contains("[skill] load_skill: meeting-invitation", output);
        Assert.Contains("thank-you-note", server.Requests.First().ToJsonString());
        Assert.DoesNotContain("See you there", server.Requests.First().ToJsonString());
        Assert.Contains("See you there", server.Requests.Last().ToJsonString());
    }

    [Fact]
    public async Task ToolApproval_asks_only_before_the_email()
    {
        (string output, _) = await RunAsync(
            "02-Intermediate/07.ToolApproval",
            input: "y\n",
            script: [new ToolCall("ListContacts", "{}"), new ToolCall("SendEmail", """{"to":"lena@example.com","text":"3 pm"}"""), null]);

        Assert.Contains("[tool] ListContacts()", output);
        Assert.Contains("[tool] Email sent to lena@example.com", output);
        Assert.Equal(1, output.Split("Allow this?").Length - 1);
        Assert.DoesNotContain("wants to call ListContacts", output);
    }

    [Fact]
    public async Task BackgroundAgents_has_a_third_expert()
    {
        (string output, FakeModelServer server) = await RunAsync(
            "02-Intermediate/08.BackgroundAgents",
            script:
            [
                new ToolCall("background_agents_start_task", """{"agentName":"TransportExpert","input":"Lisbon trams","description":"Transport"}"""),
                new ToolCall("background_agents_wait_for_first_completion", """{"taskIds":[1]}"""),
                new ToolCall("background_agents_get_task_results", """{"taskId":1}"""),
                null,
            ]);

        Assert.Contains("[guide] background_agents_start_task: TransportExpert", output);
        Assert.Contains("public transport", server.Requests.Single(request => request["tools"] is null).ToJsonString());
    }

    [Fact]
    public async Task FirstWorkflow_has_a_third_step()
    {
        (string output, _) = await RunAsync("03-Advanced/01.FirstWorkflow");

        Assert.Contains("Exclaim: !DLROW ,OLLEH!!!", output);
    }

    [Fact]
    public async Task SequentialAgents_translates_last()
    {
        (string output, FakeModelServer server) = await RunAsync("03-Advanced/02.SequentialAgents");

        Assert.InRange(output.IndexOf("[Reviewer]", StringComparison.Ordinal), 0, output.IndexOf("[Translator]", StringComparison.Ordinal));
        Assert.Equal(3, server.Requests.Count);
        Assert.Contains("Spanish", server.Requests.Last().ToJsonString());
    }

    [Fact]
    public Task Hosting_keeps_the_agents_apart() => RunServerAsync("03-Advanced/03.Hosting", async (http, server) =>
    {
        JsonNode chat = await http.PostAsync("/chat", new { message = "My name is Alice." });
        JsonNode travel = await http.PostAsync("/travel", new { message = "One day in Lisbon." });
        string id = chat["conversationId"]!.GetValue<string>();

        Assert.Contains("travel guide", server.Requests.Last().ToJsonString());
        Assert.Equal(HttpStatusCode.NotFound, await http.PostForStatusAsync("/travel", new { message = "Hi", conversationId = id }));
        await http.PostAsync("/chat", new { message = "Hi", conversationId = id });
        await http.PostAsync("/travel", new { message = "Hi", conversationId = travel["conversationId"]!.GetValue<string>() });
        Assert.Contains("Lisbon", server.Requests.Last().ToJsonString());
    });

    [Fact]
    public async Task ConcurrentAgents_asks_a_competitor()
    {
        (string output, FakeModelServer server) = await RunAsync("03-Advanced/04.ConcurrentAgents");

        Assert.Contains("[Competitor]", output);
        Assert.Contains("4 agents, ", output);
        Assert.Equal(4, server.Requests.Count);
    }

    [Fact]
    public async Task Handoff_has_a_colleague_for_parking()
    {
        (string output, FakeModelServer server) = await RunAsync(
            "03-Advanced/05.Handoff", script: [new ToolCall("handoff_to_3", "{}"), null]);

        Assert.Contains("[Parking]", output);
        Assert.Contains("[Reception]", output);
        Assert.Equal(3, server.Requests.Count);
    }

    [Fact]
    public async Task GroupChat_counts_the_turns()
    {
        (string output, FakeModelServer server) = await RunAsync("03-Advanced/06.GroupChat");

        Assert.Contains("6 turns, stopped at the maximum", output);
        Assert.Contains(server.Requests, request => request.ToJsonString().Contains("longer than 10 words"));
    }

    [Theory]
    [InlineData("Make it funnier.\nCancel\n", "Cancelled. Nothing was published.", "Published:")]
    [InlineData("\n", "Published: Fake answer", "Cancelled.")]
    public async Task HumanApproval_can_be_cancelled(string input, string expected, string unexpected)
    {
        (string output, _) = await RunAsync("03-Advanced/07.HumanApproval", input: input);

        Assert.Contains(expected, output);
        Assert.DoesNotContain(unexpected, output);
    }

    [Fact]
    public async Task Checkpoints_repeats_only_the_failed_step()
    {
        (string output, _) = await RunAsync("03-Advanced/08.Checkpoints", runs: 2);

        string[] parts = output.Split("Continue from the last checkpoint.");
        Assert.Equal(2, parts.Length);
        Assert.Contains("Pack is done", parts[0]);
        Assert.DoesNotContain("Pay is done", parts[0]);
        Assert.DoesNotContain("Pack is done", parts[1]);
        Assert.Contains("Order 1001: Pack Pay Ship", parts[1]);
    }

    [Fact]
    public async Task SupportAssistant_finds_the_opening_hours()
    {
        (_, FakeModelServer server) = await RunAsync(
            "04-Capstone/01.SupportAssistant", input: "When is the shop open?\n", script: [null]);

        Assert.Contains("from 9 am to 6 pm", server.Requests.Single().ToJsonString());
    }

    [Theory]
    [InlineData(1003, "y", "The address is changed.")]
    [InlineData(1003, "n", "The shop said no")]
    [InlineData(1001, "y", "already arrived")]
    [InlineData(2001, "y", "no order with that number")]
    public async Task SupportAssistant_changes_an_address_only_when_it_is_allowed(int order, string answer, string result)
    {
        (string output, FakeModelServer server) = await RunAsync(
            "04-Capstone/01.SupportAssistant",
            input: $"Please change the address.\n{answer}\nWhat did I order?\n",
            script: [new ToolCall("ChangeAddress", $$"""{"orderNumber":{{order}},"address":"Main Street 5"}"""), null, new ToolCall("GetOrders", "{}"), null]);

        JsonNode[] requests = [.. server.Requests];
        Assert.Contains(result, requests[1].ToJsonString());
        Assert.Equal(result == "The address is changed.", output.Contains("now goes to Main Street 5"));
        Assert.Equal(result == "The address is changed.", requests[^1].ToJsonString().Contains("new address: Main Street 5"));
    }

    [Fact]
    public async Task SupportAssistant_never_refunds_twice_after_a_restart()
    {
        (string output, FakeModelServer server) = await RunAsync(
            "04-Capstone/01.SupportAssistant",
            input: "Refund the tent.\ny\n",
            runs: 2,
            script: [new ToolCall("RefundOrder", """{"orderNumber":1001}"""), null, new ToolCall("RefundOrder", """{"orderNumber":1001}"""), null]);

        Assert.Equal(1, output.Split("[tool] Refund of 120 euros").Length - 1);
        Assert.Contains("already refunded", server.Requests.Last().ToJsonString());
    }

    [Theory]
    [InlineData(true, "Refunded 120 euros")]
    [InlineData(false, "The shop said no")]
    public Task SupportAssistantOnline_waits_for_an_employee(bool allowed, string result) => RunServerAsync(
        "04-Capstone/02.SupportAssistantOnline",
        async (http, server) =>
        {
            JsonNode asked = await http.PostAsync("/chat", new { message = "Refund the tent." });
            string id = asked["conversationId"]!.GetValue<string>();
            Assert.True(asked["waitsForEmployee"]!.GetValue<bool>());

            string waiting = await http.GetStringAsync("/approvals");
            Assert.Contains("RefundOrder (orderNumber: 1001)", waiting);
            Assert.Contains(id, waiting);
            Assert.Equal(HttpStatusCode.Conflict, await http.PostForStatusAsync("/chat", new { message = "Hurry!", conversationId = id }));
            Assert.Single(server.Requests);

            JsonNode decided = await http.PostAsync($"/approvals/{id}", new { allowed });
            Assert.False(decided["waitsForEmployee"]!.GetValue<bool>());
            Assert.Contains(result, server.Requests.Last().ToJsonString());

            // The decision counts once, and the customer can go on.
            Assert.Equal("[]", await http.GetStringAsync("/approvals"));
            Assert.Equal(HttpStatusCode.Conflict, await http.PostForStatusAsync($"/approvals/{id}", new { allowed = true }));
            Assert.Equal(HttpStatusCode.NotFound, await http.PostForStatusAsync("/approvals/unknown", new { allowed = true }));
            await http.PostAsync("/chat", new { message = "Thank you.", conversationId = id });
        },
        new ToolCall("RefundOrder", """{"orderNumber":1001}"""), null, null);

    [Fact]
    public async Task Database_uses_one_fixed_query()
    {
        (string output, FakeModelServer server) = await RunAsync(
            "05-Real-Systems/01.Database",
            script:
            [
                new ToolCall("GetSales", """{"from":"2026-01-01","to":"2026-12-31","city":"hamburg"}"""),
                new ToolCall("GetSales", """{"from":"2020-01-01","to":"2026-12-31"}"""),
                new ToolCall("GetSales", """{"from":"2020-01-01","to":"2026-12-31","city":"x' OR '1'='1"}"""),
                null, null, null,
            ]);

        JsonNode[] requests = [.. server.Requests];
        Assert.Contains("[tool] GetSales(2026-01-01, 2026-12-31, hamburg)", output);
        Assert.Contains("Gas bottle: 6 pieces, 54 euros", requests[1].ToJsonString());
        Assert.Contains("Gas bottle: 16 pieces, 144 euros", requests[2].ToJsonString());
        Assert.Contains("No sales were found.", requests[3].ToJsonString());
    }

    [Fact]
    public async Task DataAnalysis_can_join_the_weather()
    {
        const string Query = "SELECT count(*) AS n, count(w.rain_mm) AS matched FROM sales s LEFT JOIN weather w ON w.day = s.sold_on AND w.city = s.city";
        (_, FakeModelServer server) = await RunAsync(
            "05-Real-Systems/02.DataAnalysis", script: [new ToolCall("RunQuery", $$"""{"sql":"{{Query}}"}"""), null]);

        Assert.Contains("rain_mm", server.Requests.First().ToJsonString());
        Assert.Contains("119524 | 119524", server.Requests.Last().ToJsonString());
    }

    [Fact]
    public Task McpServer_offers_an_agent_as_a_tool() => RunServerAsync(
        "05-Real-Systems/03.McpServer",
        async (http, server) =>
        {
            await WaitUntilAsync(() => server.Requests.Count >= 1);
            Assert.Contains("PackingAdvisor", server.Requests.First()["tools"]!.ToJsonString());

            await using McpClient client = await McpClient.CreateAsync(
                new HttpClientTransport(new HttpClientTransportOptions { Endpoint = new Uri(http.BaseAddress!, "/mcp") }));
            await client.CallToolAsync("PackingAdvisor", new Dictionary<string, object?> { ["query"] = "One night in the snow." });
            Assert.Contains("One night in the snow.", server.Requests.Last().ToJsonString());
            Assert.Contains("packing list", server.Requests.Last().ToJsonString());
        },
        [null]);

    [Fact]
    public Task BackendApi_deletes_only_its_own_conversations() => RunServerAsync("05-Real-Systems/04.BackendApi", async (http, _) =>
    {
        http.DefaultRequestHeaders.Add("X-Api-Key", WebKey);
        string id = (await http.PostAsync("/v1/chat", new { message = "Hi" }))["conversationId"]!.GetValue<string>();

        http.DefaultRequestHeaders.Remove("X-Api-Key");
        http.DefaultRequestHeaders.Add("X-Api-Key", MobileKey);
        Assert.Equal(HttpStatusCode.NotFound, await DeleteAsync());

        http.DefaultRequestHeaders.Remove("X-Api-Key");
        http.DefaultRequestHeaders.Add("X-Api-Key", WebKey);
        Assert.Equal(HttpStatusCode.NoContent, await DeleteAsync());
        Assert.Equal(HttpStatusCode.NotFound, await DeleteAsync());
        Assert.Equal(HttpStatusCode.NotFound, await http.PostForStatusAsync("/v1/chat", new { message = "Hi", conversationId = id }));

        async Task<HttpStatusCode> DeleteAsync()
        {
            using HttpResponseMessage response = await http.DeleteAsync($"/v1/conversations/{id}");
            return response.StatusCode;
        }
    });

    [Fact]
    public async Task ModelProxy_remembers_the_used_tokens_after_a_restart()
    {
        object request = new { model = "fake", messages = new[] { new { role = "user", content = "Hi" } } };
        await RunServerAsync(
            "05-Real-Systems/05.ModelProxy",
            runs: 2,
            test: async (http, server) =>
            {
                http.DefaultRequestHeaders.Authorization = new("Bearer", WebKey);
                bool firstRun = server.Requests.IsEmpty;
                server.TokensPerAnswer = 50_000;
                Assert.Equal(
                    firstRun ? HttpStatusCode.OK : HttpStatusCode.TooManyRequests,
                    await http.PostForStatusAsync("/v1/chat/completions", request));
            });
    }

    [Fact]
    public void Every_lesson_has_a_sample_answer()
    {
        string root = Metadata("RepositoryRoot").Replace('\\', Path.DirectorySeparatorChar);
        string overview = File.ReadAllText(Path.Combine(root, "answers", "README.md"));

        IEnumerable<string> lessons = Directory.GetDirectories(Path.Combine(root, "src"), "0*").SelectMany(level => Directory.GetDirectories(level));

        Assert.All(lessons, lesson =>
        {
            string name = Path.GetRelativePath(Path.Combine(root, "src"), lesson).Replace('\\', '/');
            Assert.True(File.Exists(Path.Combine(root, "answers", name, "README.md")), $"{name} has no sample answer.");
            Assert.Contains($"answers/{name}/README.md", File.ReadAllText(Path.Combine(lesson, "README.md")));
            Assert.Contains($"({name}/README.md)", overview);
        });
    }
}
