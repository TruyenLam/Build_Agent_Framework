using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Lessons.Tests;
using static Lessons.Tests.LessonRunner;

namespace Apps.Tests;

/// <summary>Runs the company with a fake model. The script says which tool each agent calls next.</summary>
public class AgentCompanyTests
{
    private const string App = "AgentCompany/AgentCompany.Server";

    [Fact]
    public Task Departments_ask_each_other() => RunServerAsync(App, async (http, server) =>
    {
        JsonNode[] messages = await AskAsync(http, "When can 80 city bikes be ready?");
        Assert.Equal(["Coordinator>Production", "Production>Warehouse"], messages.Select(item => $"{item["sender"]}>{item["receiver"]}"));
        Assert.Equal(messages[0]["id"]!.GetValue<int>(), messages[1]["parent"]!.GetValue<int>());
        Assert.Equal("CheckParts", messages[1]["tools"]!.GetValue<string>());
        Assert.All(messages, item => Assert.Contains("Tool said", item["answer"]!.GetValue<string>()));

        // The Warehouse has no tools of other departments, so it must ask for everything else.
        string[] tools = [.. server.Requests.Select(request => request["tools"]!.ToJsonString()).Where(text => text.Contains("CheckParts"))];
        Assert.NotEmpty(tools);
        Assert.All(tools, text => Assert.DoesNotContain("GetOffers", text));
    }, Ask("Production"), Ask("Warehouse"), new ToolCall("CheckParts", """{"product":"City bike","quantity":80}"""), null, null, null);

    [Fact]
    public Task A_department_cannot_ask_a_colleague_that_waits_for_it() => RunServerAsync(App, async (http, server) =>
    {
        Assert.Equal(2, (await AskAsync(http, "Hello")).Length);
        Assert.Contains(server.Requests, request => request.ToJsonString().Contains("Sales is waiting for your answer"));
    }, Ask("Sales"), Ask("Warehouse"), Ask("Sales"), null, null, null);

    [Fact]
    public Task The_number_of_messages_has_a_limit() => RunServerAsync(App, async (http, server) =>
    {
        // Every agent always wants to ask the next colleague.
        Assert.InRange((await AskAsync(http, "Hello")).Length, 3, 16);
        Assert.Contains(server.Requests, request => request.ToJsonString().Contains("No more questions are possible"));
    }, [.. Enumerable.Range(0, 60).Select(i => Ask(new[] { "Sales", "Warehouse", "Production", "Purchasing", "Accounting" }[i % 5]))]);

    [Fact]
    public Task Nothing_happens_without_a_yes() => RunServerAsync(App, async (http, _) =>
    {
        await AskAsync(http, "Build 78 city bikes");
        await AskAsync(http, "Buy 20 frames");
        await AskAsync(http, "Buy 50 wheels");
        await AskAsync(http, "Buy 20 brake sets");
        Assert.Equal(48000, await MoneyAsync(http));

        // The parts are missing, so the bikes must wait.
        JsonNode production = await DecideAsync(http, 1, approved: true);
        Assert.Equal("waiting", production["status"]!.GetValue<string>());
        Assert.Contains("Buy them first", production["result"]!.GetValue<string>());

        foreach (int id in new[] { 2, 3, 4 })
        {
            Assert.Equal("done", (await DecideAsync(http, id, approved: true))["status"]!.GetValue<string>());
        }

        Assert.Equal(48000 - 5010, await MoneyAsync(http));
        Assert.Equal("done", (await DecideAsync(http, 1, approved: true))["status"]!.GetValue<string>());
        Assert.Equal(HttpStatusCode.Conflict, await http.PostForStatusAsync("/api/proposals/2", new { approved = true }));

        // 12 February is full now: 312 of the 330 free hours are used.
        await AskAsync(http, "When can 10 more be ready?");
        string answer = (await OfficeAsync(http))["messages"]!.AsArray()[^1]!["answer"]!.GetValue<string>();
        Assert.Contains("Week of 2027-02-08: 18 free hours, 18 used.", answer);

        // Production sees what is already approved, so it does not plan the same bikes twice.
        await AskAsync(http, "What are you building?");
        answer = (await OfficeAsync(http))["messages"]!.AsArray()[^1]!["answer"]!.GetValue<string>();
        Assert.Contains("Build 78 x City bike", answer);

        Assert.Equal(HttpStatusCode.NoContent, (await http.DeleteAsync("/api/office")).StatusCode);
        Assert.Equal(48000, await MoneyAsync(http));
        Assert.Empty((await OfficeAsync(http))["proposals"]!.AsArray());
    },
    Ask("Production"), new ToolCall("ProposeProduction", """{"product":"city bike","quantity":78,"startWeek":"2027-01-18"}"""), null, null,
    Ask("Purchasing"), new ToolCall("ProposePurchase", """{"part":"frame","quantity":20,"supplier":"QuickFrame"}"""), null, null,
    Ask("Purchasing"), new ToolCall("ProposePurchase", """{"part":"Wheel","quantity":50,"supplier":"Radwerk"}"""), null, null,
    Ask("Purchasing"), new ToolCall("ProposePurchase", """{"part":"Brake set","quantity":20,"supplier":"Bremsa"}"""), null, null,
    Ask("Production"), new ToolCall("PlanProduction", """{"product":"City bike","quantity":10,"partsReadyOn":"2027-01-18"}"""), null, null,
    Ask("Production"), new ToolCall("GetSchedule", "{}"), null, null);

    [Fact]
    public Task The_code_checks_the_rules_of_a_proposal() => RunServerAsync(App, async (http, server) =>
    {
        await AskAsync(http, "Sell 10 city bikes for 600 euros");
        await AskAsync(http, "Buy 5 frames");
        await AskAsync(http, "Buy 50 wheels twice");
        string requests = string.Concat(server.Requests.Select(request => request.ToJsonString()));
        Assert.Contains("the lowest price is 690 euros", requests);
        Assert.Contains("the minimum quantity is 20", requests);
        Assert.Contains("proposal 1 is already waiting", requests);
        Assert.Single((await OfficeAsync(http))["proposals"]!.AsArray());
        Assert.Equal(HttpStatusCode.BadRequest, await http.PostForStatusAsync("/api/tasks", new { question = " " }));
    },
    Ask("Sales"), new ToolCall("ProposeSale", """{"customer":"Radhaus Nord","product":"City bike","quantity":10,"price":600,"deliverBy":"2027-02-12"}"""), null, null,
    Ask("Purchasing"), new ToolCall("ProposePurchase", """{"part":"Frame","quantity":5,"supplier":"Nordrahmen"}"""), null, null,
    Ask("Purchasing"), new ToolCall("ProposePurchase", """{"part":"Wheel","quantity":50,"supplier":"Radwerk"}"""),
    new ToolCall("ProposePurchase", """{"part":"wheel","quantity":52,"supplier":"Radwerk"}"""), null, null);

    private static ToolCall Ask(string department) => new("AskColleague", $$"""{"department":"{{department}}","question":"A question?"}""");

    /// <summary>Asks the coordinator, waits for the answer, and returns the messages of this task.</summary>
    private static async Task<JsonNode[]> AskAsync(HttpClient http, string question)
    {
        using HttpResponseMessage response = await http.PostAsJsonAsync("/api/tasks", new { question });
        string body = await response.Content.ReadAsStringAsync();
        Assert.Contains("event: done", body);
        JsonNode office = await OfficeAsync(http);
        int task = office["tasks"]!.AsArray()[^1]!["id"]!.GetValue<int>();
        return [.. office["messages"]!.AsArray().Where(item => item!["task"]!.GetValue<int>() == task).Select(item => item!)];
    }

    private static async Task<JsonNode> OfficeAsync(HttpClient http) => JsonNode.Parse(await http.GetStringAsync("/api/office"))!;

    private static async Task<double> MoneyAsync(HttpClient http) => (await OfficeAsync(http))["money"]!.GetValue<double>();

    private static Task<JsonNode> DecideAsync(HttpClient http, int id, bool approved) => http.PostAsync($"/api/proposals/{id}", new { approved });
}
