using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using static Lessons.Tests.LessonRunner;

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
    public async Task Memory_uses_a_saved_fact_in_a_new_conversation()
    {
        (string output, FakeModelServer server) = await RunAsync(
            "02-Intermediate/02.Memory",
            script: [new ToolCall("Remember", """{"fact":"The user is a vegetarian."}"""), null, null]);

        Assert.Contains("[memory] The user is a vegetarian.", output);
        JsonNode[] requests = [.. server.Requests];
        Assert.Equal(3, requests.Length);
        Assert.Contains("You know nothing about the user yet.", requests[0].ToJsonString());

        // The new conversation has the fact, but not the history.
        string last = requests[2].ToJsonString();
        Assert.Contains("- The user is a vegetarian.", requests[2]["messages"]![0]!["content"]!.ToString());
        Assert.DoesNotContain("I am a vegetarian", last);
    }

    [Fact]
    public async Task AgentHarness_plans_first_and_works_after_approval()
    {
        (string output, FakeModelServer server) = await RunAsync(
            "02-Intermediate/03.AgentHarness",
            input: Environment.NewLine,
            script:
            [
                new ToolCall("todos_add", """{"todos":[{"title":"Choose a menu"}]}"""),
                null,
                new ToolCall("todos_complete", """{"items":[{"id":1,"reason":"The menu is ready."}]}"""),
                null,
            ]);

        Assert.InRange(output.IndexOf("[ ] Choose a menu", StringComparison.Ordinal), 0, output.IndexOf("[x] Choose a menu", StringComparison.Ordinal));
        Assert.Equal(4, server.Requests.Count);

        // The program changes the mode, and the agent has no tool to do that itself.
        Assert.Contains("operating in the plan mode", server.Requests.First().ToJsonString());
        Assert.Contains("operating in the execute mode", server.Requests.Last().ToJsonString());
        Assert.DoesNotContain("mode_set", server.Requests.First().ToJsonString());
    }

    [Fact]
    public async Task AgentHarness_stops_when_the_plan_is_not_accepted()
    {
        (string output, FakeModelServer server) = await RunAsync(
            "02-Intermediate/03.AgentHarness", input: $"no{Environment.NewLine}", script: [null]);

        Assert.DoesNotContain("--- Execute ---", output);
        Assert.Single(server.Requests);
    }

    [Fact]
    public async Task Rag_sends_the_matching_document_with_the_question()
    {
        (string output, FakeModelServer server) = await RunAsync("02-Intermediate/04.Rag");

        Assert.Contains("[search] returns.md", output);
        Assert.Contains("[search] nothing found", output);
        Assert.Contains("within 45 days", server.Requests.First().ToJsonString());
        Assert.DoesNotContain("within 45 days", server.Requests.Last().ToJsonString());
    }

    [Fact]
    public async Task Middleware_hides_email_addresses_and_blocks_a_tool_call()
    {
        (string output, FakeModelServer server) = await RunAsync(
            "02-Intermediate/05.Middleware",
            script:
            [
                new ToolCall("CancelOrder", """{"orderNumber":1001}"""), null,
                new ToolCall("CancelOrder", """{"orderNumber":2002}"""), null,
            ]);

        JsonNode[] requests = [.. server.Requests];
        Assert.All(requests, request => Assert.DoesNotContain("anna@example.com", request.ToJsonString()));
        Assert.Contains("[email]", requests[0].ToJsonString());
        Assert.Contains("[check] Allowed CancelOrder for order 1001", output);
        Assert.Contains("Order 1001 is cancelled.", requests[1].ToJsonString());
        Assert.Contains("[check] Blocked CancelOrder for order 2002", output);
        Assert.Contains("Not allowed", requests[3].ToJsonString());
        Assert.DoesNotContain("Order 2002 is cancelled.", requests[3].ToJsonString());
    }

    [Fact]
    public async Task AgentSkills_loads_the_skill_only_when_the_model_asks()
    {
        (string output, FakeModelServer server) = await RunAsync(
            "02-Intermediate/06.AgentSkills",
            script:
            [
                new ToolCall("load_skill", """{"skillName":"thank-you-note"}"""),
                new ToolCall("read_skill_resource", """{"skillName":"thank-you-note","resourceName":"references/style.md"}"""),
                null,
            ]);

        JsonNode[] requests = [.. server.Requests];
        Assert.Equal(3, requests.Length);
        Assert.Contains("[skill] load_skill: thank-you-note", output);
        Assert.Contains("thank-you-note", requests[0].ToJsonString());
        Assert.DoesNotContain("Reply with the note only.", requests[0].ToJsonString());
        Assert.Contains("Reply with the note only.", requests[1].ToJsonString());
        Assert.DoesNotContain("Warm wishes", requests[1].ToJsonString());
        Assert.Contains("Warm wishes", requests[2].ToJsonString());
    }

    [Theory]
    [InlineData("y", true)]
    [InlineData("n", false)]
    public async Task ToolApproval_runs_the_tool_only_after_a_yes(string answer, bool runs)
    {
        (string output, FakeModelServer server) = await RunAsync(
            "02-Intermediate/07.ToolApproval",
            input: answer + Environment.NewLine,
            script: [new ToolCall("SendEmail", """{"to":"sam@example.com","text":"The meeting moves to 3 pm."}"""), null]);

        Assert.Contains("The agent wants to call SendEmail", output);
        Assert.Equal(runs, output.Contains("[tool] Email sent to sam@example.com"));
        Assert.Equal(2, server.Requests.Count);
        Assert.Contains("Tool said", output);
        Assert.Equal(!runs, server.Requests.Last().ToJsonString().Contains("Do not try again."));
    }

    [Fact]
    public async Task BackgroundAgents_gives_each_expert_a_task()
    {
        (string output, FakeModelServer server) = await RunAsync(
            "02-Intermediate/08.BackgroundAgents",
            script:
            [
                new ToolCall("background_agents_start_task", """{"agentName":"FoodExpert","input":"Lisbon food","description":"Food"}"""),
                new ToolCall("background_agents_start_task", """{"agentName":"SightsExpert","input":"Lisbon sights","description":"Sights"}"""),
                new ToolCall("background_agents_wait_for_first_completion", """{"taskIds":[1]}"""),
                new ToolCall("background_agents_wait_for_first_completion", """{"taskIds":[2]}"""),
                new ToolCall("background_agents_get_task_results", """{"taskId":1}"""),
                new ToolCall("background_agents_get_task_results", """{"taskId":2}"""),
                null,
            ]);

        Assert.Contains("[guide] background_agents_start_task: FoodExpert", output);
        JsonNode[] experts = [.. server.Requests.Where(request => request["tools"] is null)];
        Assert.Equal(2, experts.Length);
        Assert.Contains(experts, request => request.ToJsonString().Contains("Lisbon food"));
        Assert.Contains(experts, request => request.ToJsonString().Contains("Lisbon sights"));
        Assert.Contains("Fake answer after 2 messages.", server.Requests.Last().ToJsonString());
    }

    [Fact]
    public Task Hosting_keeps_conversations_apart() => RunServerAsync("03-Advanced/03.Hosting", async (http, server) =>
    {
        JsonNode first = await http.PostAsync("/chat", new { message = "My name is Alice." });
        string id = first["conversationId"]!.GetValue<string>();
        JsonNode second = await http.PostAsync("/chat", new { message = "What is my name?", conversationId = id });
        await http.PostAsync("/chat", new { message = "What is my name?" });

        Assert.Contains("Fake answer", second["answer"]!.GetValue<string>());
        bool[] knowsAlice = [.. server.Requests.Select(request => request.ToJsonString().Contains("Alice"))];
        Assert.Equal([true, true, false], knowsAlice);

        Assert.Equal(HttpStatusCode.NotFound, await http.PostForStatusAsync("/chat", new { message = "Hi", conversationId = "unknown" }));
        Assert.Equal(HttpStatusCode.BadRequest, await http.PostForStatusAsync("/chat", new { message = "" }));
    });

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
    public async Task ConcurrentAgents_asks_every_agent_the_same_question()
    {
        (string output, FakeModelServer server) = await RunAsync("03-Advanced/04.ConcurrentAgents");

        Assert.All(["[Customer]", "[Accountant]", "[SafetyExpert]"], name => Assert.Contains(name, output));
        Assert.Equal(3, server.Requests.Count);

        // No agent sees the answer of another agent.
        Assert.All(server.Requests, request => Assert.DoesNotContain("Fake answer", request.ToJsonString()));
    }

    [Fact]
    public async Task Handoff_lets_the_right_colleague_answer()
    {
        (string output, FakeModelServer server) = await RunAsync(
            "03-Advanced/05.Handoff",
            script: [new ToolCall("handoff_to_1", "{}"), new ToolCall("handoff_to_2", "{}")]);

        Assert.InRange(output.IndexOf("[Restaurant]", StringComparison.Ordinal), 0, output.IndexOf("[Housekeeping]", StringComparison.Ordinal));
        Assert.DoesNotContain("[Reception]", output);
        Assert.Equal(4, server.Requests.Count);
    }

    [Fact]
    public async Task GroupChat_takes_turns_until_the_maximum()
    {
        (string output, FakeModelServer server) = await RunAsync("03-Advanced/06.GroupChat");

        Assert.Equal(6, server.Requests.Count);
        Assert.Equal(3, output.Split("[Writer]").Length - 1);
        Assert.Equal(3, output.Split("[Critic]").Length - 1);
    }

    [Fact]
    public async Task HumanApproval_goes_back_to_the_writer_until_the_person_accepts()
    {
        (string output, FakeModelServer server) = await RunAsync(
            "03-Advanced/07.HumanApproval", input: $"Make it funnier.{Environment.NewLine}{Environment.NewLine}");

        Assert.Equal(2, output.Split("Draft: ").Length - 1);
        Assert.Contains("Published: Fake answer after 4 messages.", output);
        Assert.Equal(2, server.Requests.Count);
        Assert.Contains("Make it funnier.", server.Requests.Last().ToJsonString());
    }

    [Fact]
    public async Task Checkpoints_continues_after_the_last_finished_step()
    {
        (string output, FakeModelServer server) = await RunAsync("03-Advanced/08.Checkpoints", runs: 2);

        Assert.Contains("Run the program again", output);
        Assert.Contains("Continue from the last checkpoint.", output);
        Assert.All(["Pack is done", "Pay is done", "Ship is done"], step => Assert.Equal(2, output.Split(step).Length));
        Assert.Contains("Order 1001: Pack Pay Ship", output);
        Assert.Empty(server.Requests);
    }

    [Theory]
    [InlineData(1001, "y", "Refunded 120 euros")]
    [InlineData(1001, "n", "The shop said no")]
    [InlineData(1002, "y", "older than 45 days")]
    [InlineData(2001, "y", "no order with that number")]
    public async Task SupportAssistant_refunds_only_when_the_rules_and_a_person_allow_it(int order, string answer, string result)
    {
        (string output, FakeModelServer server) = await RunAsync(
            "04-Capstone/01.SupportAssistant",
            input: string.Join(Environment.NewLine, "How many days do I have to return a product?", "I want a refund.", answer, "exit", ""),
            script: [null, new ToolCall("RefundOrder", $$"""{"orderNumber":{{order}}}"""), null]);

        JsonNode[] requests = [.. server.Requests];
        Assert.Contains("within 45 days", requests[0].ToJsonString());
        Assert.Contains(result, requests[2].ToJsonString());
        Assert.Equal(result.StartsWith("Refunded", StringComparison.Ordinal), output.Contains("[tool] Refund of 120 euros for order 1001"));
        Assert.Contains("Subject: Refund of a tent", output);
        Assert.Contains("I want a refund.", requests[3].ToJsonString());
    }

    [Fact]
    public async Task SupportAssistant_shows_only_the_orders_of_the_customer()
    {
        (_, FakeModelServer server) = await RunAsync(
            "04-Capstone/01.SupportAssistant",
            input: $"What did I order?{Environment.NewLine}",
            script: [new ToolCall("GetOrders", "{}"), null]);

        string last = server.Requests.Last().ToJsonString();
        Assert.Contains("Tent for two people", last);
        Assert.DoesNotContain("Backpack,", last);
    }

    [Fact]
    public async Task SupportAssistant_continues_after_a_restart_and_keeps_its_memory()
    {
        // The input ends without "exit", as if the window was closed.
        (string output, FakeModelServer server) = await RunAsync(
            "04-Capstone/01.SupportAssistant",
            input: $"I always camp with my dog.{Environment.NewLine}",
            runs: 2,
            script: [new ToolCall("Remember", """{"fact":"The customer camps with a dog."}"""), null, null]);

        Assert.Contains("Welcome back!", output);
        JsonNode[] requests = [.. server.Requests];
        Assert.Equal(3, requests.Length);
        Assert.Contains("The customer camps with a dog.", requests[2]["messages"]![0]!["content"]!.ToString());
        Assert.Equal(3, requests[2].ToJsonString().Split("I always camp with my dog.").Length);
    }

    [Fact]
    public async Task Database_answers_questions_but_refuses_everything_else()
    {
        string[] queries =
        [
            "SELECT name FROM products WHERE stock = 0",
            "SELECT * FROM customers",
            "DELETE FROM orders",
            "ATTACH 'other.db' AS other",
            "WITH RECURSIVE n(i) AS (SELECT 1 UNION ALL SELECT i + 1 FROM n) SELECT count(*) FROM n",
            "WITH RECURSIVE n(i) AS (SELECT 1 UNION ALL SELECT i + 1 FROM n LIMIT 60) SELECT i FROM n",
            "SELECT count(*) AS orders FROM orders",
        ];

        (string output, FakeModelServer server) = await RunAsync(
            "05-Real-Systems/01.Database",
            script: [.. queries.Select(query => new ToolCall("RunQuery", new JsonObject { ["sql"] = query }.ToJsonString())), null, null, null, null]);

        string[] results = GetToolResults(server, queries.Length);
        Assert.Contains("Camping stove", results[0]);
        Assert.Contains("email is prohibited", results[1]);
        Assert.Contains("not authorized", results[2]);
        Assert.Contains("not authorized", results[3]);
        Assert.Contains("interrupted", results[4]);
        Assert.Contains("Only the first 50 rows", results[5]);
        Assert.Contains("8", results[6]);
        Assert.DoesNotContain("anna@example.com", output + string.Concat(server.Requests));
    }

    [Fact]
    public async Task DataAnalysis_reads_only_its_own_data()
    {
        string[] queries =
        [
            "SELECT channel, sum(revenue) FROM sales WHERE category = 'Tents' AND sold_on >= '2026-09-01' GROUP BY 1 ORDER BY 1",
            "DELETE FROM sales",
            "SELECT * FROM read_csv('data/sales.csv')",
            "COPY sales TO 'copy.csv'",
            "SET enable_external_access = true",
            "SELECT city FROM sales",
        ];

        (string output, FakeModelServer server) = await RunAsync(
            "05-Real-Systems/02.DataAnalysis",
            script: [.. queries.Select(query => new ToolCall("RunQuery", new JsonObject { ["sql"] = query }.ToJsonString())), null]);

        Assert.Contains("DuckDB imported", output);
        Assert.Contains("sold_on | DATE", server.Requests.First().ToJsonString());
        string[] results = GetToolResults(server, queries.Length);
        Assert.Contains("Online | 325590", results[0]);
        Assert.Contains("read-only", results[1]);
        Assert.Contains("disabled by configuration", results[2]);
        Assert.Contains("disabled by configuration", results[3]);
        Assert.Contains("locked", results[4]);
        Assert.Contains("Only the first 50 rows", results[5]);
    }

    [Fact]
    public Task McpServer_gives_its_tools_to_the_agent_and_to_others() => RunServerAsync(
        "05-Real-Systems/03.McpServer",
        async (http, server) =>
        {
            await WaitUntilAsync(() => server.Requests.Count == 2);
            string offered = server.Requests.First()["tools"]!.ToJsonString();
            Assert.Contains("find_products", offered);
            Assert.DoesNotContain("reserve_product", offered);
            Assert.Contains("Family tent, 310 euros", server.Requests.Last().ToJsonString());

            var address = new Uri(http.BaseAddress!, "/mcp");
            await using McpClient client = await McpClient.CreateAsync(new HttpClientTransport(new HttpClientTransportOptions { Endpoint = address }));
            Assert.Contains("Reserved 2", await ReserveAsync(1, 2));
            Assert.Contains("only 0 in stock", await ReserveAsync(3, 1));
            Assert.Contains("from 1 to 5", await ReserveAsync(4, -3));
            Assert.Contains("no product", await ReserveAsync(9, 1));

            // A website that points its own name at this computer gets no answer.
            using var request = new HttpRequestMessage(HttpMethod.Post, "/mcp") { Headers = { Host = "website.example" } };
            using HttpResponseMessage response = await http.SendAsync(request);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            async Task<string> ReserveAsync(int productNumber, int quantity)
            {
                CallToolResult result = await client.CallToolAsync(
                    "reserve_product", new Dictionary<string, object?> { ["productNumber"] = productNumber, ["quantity"] = quantity });
                return Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text;
            }
        },
        new ToolCall("find_products", """{"name":"tent"}"""), null);

    [Fact]
    public Task BackendApi_knows_its_apps() => RunServerAsync("05-Real-Systems/04.BackendApi", async (http, server) =>
    {
        Assert.Equal(HttpStatusCode.Unauthorized, await http.PostForStatusAsync("/v1/chat", new { message = "Hi" }));
        http.DefaultRequestHeaders.Add("X-Api-Key", "a wrong key");
        Assert.Equal(HttpStatusCode.Unauthorized, await http.PostForStatusAsync("/v1/chat", new { message = "Hi" }));
        Assert.Empty(server.Requests);

        UseKey(WebKey);
        JsonNode first = await http.PostAsync("/v1/chat", new { message = "My name is Alice." });
        string id = first["conversationId"]!.GetValue<string>();

        using HttpResponseMessage stream = await http.PostAsJsonAsync("/v1/chat/stream", new { message = "Who am I?", conversationId = id });
        string events = await stream.Content.ReadAsStringAsync();
        Assert.Contains("event: text\ndata: Fake answer", events);
        Assert.Contains($"event: done\ndata: {id}", events);
        Assert.Contains("Alice", server.Requests.Last().ToJsonString());

        // Another app cannot read the conversation, even with the right ID.
        UseKey(MobileKey);
        Assert.Equal(HttpStatusCode.NotFound, await http.PostForStatusAsync("/v1/chat", new { message = "Hi", conversationId = id }));
        Assert.Equal(HttpStatusCode.NotFound, await http.PostForStatusAsync("/v1/chat/stream", new { message = "Hi", conversationId = id }));
        Assert.Equal(HttpStatusCode.BadRequest, await http.PostForStatusAsync("/v1/chat", new { message = new string('a', 4001) }));

        // This app has sent 3 requests. After 17 more, it must wait, but the other app can go on.
        for (int i = 0; i < 17; i++)
        {
            Assert.Equal(HttpStatusCode.BadRequest, await http.PostForStatusAsync("/v1/chat", new { message = "" }));
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, await http.PostForStatusAsync("/v1/chat", new { message = "" }));
        UseKey(WebKey);
        Assert.Equal(HttpStatusCode.BadRequest, await http.PostForStatusAsync("/v1/chat", new { message = "" }));
        Assert.Contains("/v1/chat/stream", await http.GetStringAsync("/openapi/v1.json"));

        void UseKey(string key)
        {
            http.DefaultRequestHeaders.Remove("X-Api-Key");
            http.DefaultRequestHeaders.Add("X-Api-Key", key);
        }
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task ModelProxy_hides_the_key_and_limits_the_use(bool stream) => RunServerAsync("05-Real-Systems/05.ModelProxy", async (http, server) =>
    {
        object request = new { model = "fake", stream, max_tokens = 9_999, plugins = new[] { "web" }, messages = new[] { new { role = "user", content = "Hi" } } };
        Assert.Equal(HttpStatusCode.Unauthorized, await http.PostForStatusAsync("/v1/chat/completions", request));

        http.DefaultRequestHeaders.Authorization = new("Bearer", WebKey);
        Assert.Equal(HttpStatusCode.BadRequest, await http.PostForStatusAsync("/v1/chat/completions", new { model = "expensive" }));
        Assert.Empty(server.Requests);

        server.TokensPerAnswer = 50_000;
        using HttpResponseMessage answer = await http.PostAsJsonAsync("/v1/chat/completions", request);
        Assert.Contains("Fake answer", await answer.Content.ReadAsStringAsync());
        Assert.Equal(stream ? "text/event-stream" : "application/json", answer.Content.Headers.ContentType?.MediaType);

        // The service sees the real key and only the fields that the proxy allows.
        Assert.Equal("Bearer fake", Assert.Single(server.Keys));
        JsonNode sent = Assert.Single(server.Requests);
        Assert.Equal(2_000, sent["max_tokens"]!.GetValue<int>());
        Assert.Null(sent["plugins"]);

        // This app has used its tokens for today. The other app has not.
        Assert.Equal(HttpStatusCode.TooManyRequests, await http.PostForStatusAsync("/v1/chat/completions", request));
        http.DefaultRequestHeaders.Authorization = new("Bearer", MobileKey);
        Assert.Equal(HttpStatusCode.OK, await http.PostForStatusAsync("/v1/chat/completions", request));
    });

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

    /// <summary>The results of the first tool calls, in the order of the calls.</summary>
    private static string[] GetToolResults(FakeModelServer server, int count) =>
        [.. server.Requests.Skip(1).Take(count).Select(request => request["messages"]!.AsArray()[^1]!.ToJsonString())];
}
