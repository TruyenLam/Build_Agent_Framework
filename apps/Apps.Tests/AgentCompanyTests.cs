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
        JsonNode[] messages = await AskAsync(http, "When can 1000 polo shirts be ready?");
        Assert.Equal(["Coordinator>Production", "Production>Materials"], messages.Select(item => $"{item["sender"]}>{item["receiver"]}"));
        Assert.Equal(messages[0]["id"]!.GetValue<int>(), messages[1]["parent"]!.GetValue<int>());
        Assert.Equal("CheckMaterials", messages[1]["tools"]!.GetValue<string>());
        Assert.All(messages, item => Assert.Contains("Tool said", item["answer"]!.GetValue<string>()));

        // Materials has no tools of other departments, so it must ask for everything else.
        string[] tools = [.. server.Requests.Select(request => request["tools"]!.ToJsonString()).Where(text => text.Contains("CheckMaterials"))];
        Assert.NotEmpty(tools);
        Assert.All(tools, text => Assert.DoesNotContain("GetOffers", text));
    }, Ask("Production"), Ask("Materials"), new ToolCall("CheckMaterials", """{"product":"Polo shirt navy","s":160,"m":350,"l":380,"xl":200}"""), null, null, null);

    [Fact]
    public Task A_department_cannot_ask_a_colleague_that_waits_for_it() => RunServerAsync(App, async (http, server) =>
    {
        Assert.Equal(2, (await AskAsync(http, "Hello")).Length);
        Assert.Contains(server.Requests, request => request.ToJsonString().Contains("Sales is waiting for your answer"));
    }, Ask("Sales"), Ask("Materials"), Ask("Sales"), null, null, null);

    [Fact]
    public Task The_number_of_messages_has_a_limit() => RunServerAsync(App, async (http, server) =>
    {
        // Every agent always wants to ask the next colleague.
        Assert.InRange((await AskAsync(http, "Hello")).Length, 3, 20);
        Assert.Contains(server.Requests, request => request.ToJsonString().Contains("No more questions are possible"));
    }, [.. Enumerable.Range(0, 60).Select(i => Ask(new[] { "Sales", "Materials", "Production", "Purchasing", "Accounting" }[i % 5]))]);

    [Fact]
    public Task Nothing_happens_without_a_yes() => RunServerAsync(App, async (http, _) =>
    {
        await AskAsync(http, "Make 1090 polo shirts");
        await AskAsync(http, "Buy the fabric");
        await AskAsync(http, "Buy the collars");
        await AskAsync(http, "Buy the buttons");
        Assert.Equal(30000, await MoneyAsync(http), 2);

        // The materials are missing, so the production must wait. 1377 m are needed, and 500 m are free.
        JsonNode production = await DecideAsync(http, 1, approved: true);
        Assert.Equal("waiting", production["status"]!.GetValue<string>());
        Assert.Equal("Missing on 2027-01-18: 877 m of Pique fabric navy, 512 sets of Collar set navy, 1369 pieces of Button. Buy this first.", production["result"]!.GetValue<string>());

        foreach (int id in new[] { 2, 3, 4 })
        {
            Assert.Equal("done", (await DecideAsync(http, id, approved: true))["status"]!.GetValue<string>());
        }

        Assert.Equal(30000 - (877 * 5.4) - (512 * 0.8) - (5000 * 0.04), await MoneyAsync(http), 2);
        Assert.Equal("done", (await DecideAsync(http, 1, approved: true))["status"]!.GetValue<string>());
        Assert.Equal(HttpStatusCode.Conflict, await http.PostForStatusAsync("/api/proposals/2", new { approved = true }));

        // The hours are booked now, so there is only a little room until 12 February.
        Assert.Contains("Week of 2027-02-08: 122 pieces", await LastAnswerAsync(http, "When can 300 more be ready?"));

        // Production sees what is already approved, so it does not plan the same pieces twice.
        Assert.Contains("Make 1090 pieces (160 S, 350 M, 380 L, 200 XL) of Polo shirt navy", await LastAnswerAsync(http, "What are you making?"));

        Assert.Equal(HttpStatusCode.NoContent, (await http.DeleteAsync("/api/office")).StatusCode);
        Assert.Equal(30000, await MoneyAsync(http), 2);
        Assert.Empty((await OfficeAsync(http))["proposals"]!.AsArray());
    },
    Ask("Production"), new ToolCall("ProposeProduction", """{"product":"polo shirt navy","s":160,"m":350,"l":380,"xl":200,"startWeek":"2027-01-18"}"""), null, null,
    Ask("Purchasing"), new ToolCall("ProposePurchase", """{"material":"pique fabric navy","quantity":877,"supplier":"Swift Fabrics"}"""), null, null,
    Ask("Purchasing"), new ToolCall("ProposePurchase", """{"material":"Collar set navy","quantity":512,"supplier":"Knitcorner"}"""), null, null,
    Ask("Purchasing"), new ToolCall("ProposePurchase", """{"material":"Button","quantity":5000,"supplier":"Trimhouse"}"""), null, null,
    Ask("Production"), new ToolCall("PlanProduction", """{"product":"Polo shirt navy","pieces":300,"materialsReadyOn":"2027-01-18"}"""), null, null,
    Ask("Production"), new ToolCall("GetSchedule", "{}"), null, null);

    [Fact]
    public Task Fabric_that_arrives_too_late_does_not_help() => RunServerAsync(App, async (http, _) =>
    {
        await AskAsync(http, "Buy cheap fabric");
        await AskAsync(http, "Make 500 T-shirts");
        await DecideAsync(http, 1, approved: true);
        JsonNode production = await DecideAsync(http, 2, approved: true);
        Assert.Equal("waiting", production["status"]!.GetValue<string>());
        Assert.StartsWith("Missing on 2027-01-18", production["result"]!.GetValue<string>());
    },
    Ask("Purchasing"), new ToolCall("ProposePurchase", """{"material":"Jersey fabric black","quantity":1000,"supplier":"Lakeside Weaving"}"""), null, null,
    Ask("Production"), new ToolCall("ProposeProduction", """{"product":"T-shirt black","s":200,"m":300,"l":300,"xl":200,"startWeek":"2027-01-18"}"""), null, null);

    [Fact]
    public Task The_code_checks_the_rules_of_a_proposal() => RunServerAsync(App, async (http, server) =>
    {
        await AskAsync(http, "Sell 100 polo shirts for 13 dollars");
        await AskAsync(http, "Buy 5 m of fabric");
        await AskAsync(http, "Buy buttons twice");
        string requests = string.Concat(server.Requests.Select(request => request.ToJsonString()));
        Assert.Contains("the lowest price is 14.00 dollars", requests);
        Assert.Contains("the minimum quantity is 1000", requests);

        // The second order for buttons corrects the first one, so the owner cannot approve both.
        Assert.Contains("It replaces proposal 1", requests);
        Assert.Equal(["replaced", "waiting"], (await OfficeAsync(http))["proposals"]!.AsArray().Select(item => item!["status"]!.GetValue<string>()));
        Assert.Equal(HttpStatusCode.Conflict, await http.PostForStatusAsync("/api/proposals/1", new { approved = true }));
        Assert.Equal(HttpStatusCode.BadRequest, await http.PostForStatusAsync("/api/tasks", new { question = " " }));
    },
    Ask("Sales"), new ToolCall("ProposeSale", """{"customer":"Costa Clara","product":"Polo shirt navy","s":0,"m":50,"l":50,"xl":0,"price":13,"deliverBy":"2027-02-12"}"""), null, null,
    Ask("Purchasing"), new ToolCall("ProposePurchase", """{"material":"Pique fabric navy","quantity":5,"supplier":"Lakeside Weaving"}"""), null, null,
    Ask("Purchasing"), new ToolCall("ProposePurchase", """{"material":"Button","quantity":5000,"supplier":"Trimhouse"}"""),
    new ToolCall("ProposePurchase", """{"material":"button","quantity":6000,"supplier":"Trimhouse"}"""), null, null);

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

    /// <summary>Returns the last answer that one department gave to another.</summary>
    private static async Task<string> LastAnswerAsync(HttpClient http, string question) => (await AskAsync(http, question))[^1]["answer"]!.GetValue<string>();

    private static async Task<JsonNode> OfficeAsync(HttpClient http) => JsonNode.Parse(await http.GetStringAsync("/api/office"))!;

    private static async Task<double> MoneyAsync(HttpClient http) => (await OfficeAsync(http))["money"]!.GetValue<double>();

    private static Task<JsonNode> DecideAsync(HttpClient http, int id, bool approved) => http.PostAsync($"/api/proposals/{id}", new { approved });
}
