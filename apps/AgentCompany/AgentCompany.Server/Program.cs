using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Text.Json;
using AgentCompany.Company;
using AgentCompany.Office;
using Shared;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

string data = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "data")).FullName;
builder.Services.AddSingleton(new CompanyDatabase(Path.Combine(data, "garments.db")));
builder.Services.AddSingleton(ModelClient.Create());
builder.Services.AddSingleton<Factory>();
builder.Services.AddSingleton<Proposals>();
builder.Services.AddSingleton<OfficeLog>();
builder.Services.AddSingleton<OfficeService>();
builder.Services.AddProblemDetails();

WebApplication app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.Use((http, next) =>
{
    // The page loads nothing from other addresses.
    http.Response.Headers.ContentSecurityPolicy = "default-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; frame-ancestors 'none'";
    return next(http);
});
app.UseDefaultFiles();
app.UseStaticFiles();

// There is no sign-in, so the application is only for your own computer. AgentNetCore shows how to add users.
app.MapGet("/api/office", (OfficeLog log, Proposals proposals, CompanyDatabase database) => new
{
    Departments = Departments.All.Select(department => new { department.Name, department.Description }),
    Tasks = log.Tasks(),
    Messages = log.Messages(),
    Proposals = proposals.List(),
    Money = database.Query("SELECT balance FROM cash", row => row.GetDouble(0)).Single(),
});

app.MapPost("/api/tasks", (QuestionRequest request, OfficeService office, CancellationToken cancellationToken) =>
    request.Question?.Trim() is not { Length: > 0 and <= 4000 } question
        ? Results.Problem("Write a question of at most 4000 characters.", statusCode: StatusCodes.Status400BadRequest)
        : !office.TryEnter()
            ? Results.Problem("The office is still working on a question.", statusCode: StatusCodes.Status409Conflict)
            : TypedResults.ServerSentEvents(ToEvents(office.AnswerAsync(question, cancellationToken))));

app.MapPost("/api/proposals/{id:int}", (int id, DecisionRequest request, Proposals proposals) =>
    proposals.Decide(id, request.Approved) is { } proposal
        ? Results.Ok(proposal)
        : Results.Problem("This proposal does not wait for a decision.", statusCode: StatusCodes.Status409Conflict));

app.MapDelete("/api/office", (OfficeService office, CompanyDatabase database) =>
{
    if (!office.TryEnter())
    {
        return Results.Problem("The office is still working on a question.", statusCode: StatusCodes.Status409Conflict);
    }

    try
    {
        database.StartAgain();
        return Results.NoContent();
    }
    finally
    {
        office.Leave();
    }
});

if (!File.Exists(Path.Combine(app.Environment.ContentRootPath, "wwwroot", "index.html")))
{
    app.MapGet("/", () => "The user interface is not built yet. See apps/AgentCompany/README.md.");
}

app.Run();

static async IAsyncEnumerable<SseItem<string>> ToEvents(IAsyncEnumerable<OfficeEvent> events, [EnumeratorCancellation] CancellationToken cancellationToken = default)
{
    await foreach (OfficeEvent item in events.WithCancellation(cancellationToken))
    {
        yield return new SseItem<string>(JsonSerializer.Serialize(item, JsonSerializerOptions.Web), item.Type);
    }
}

internal sealed record QuestionRequest(string? Question);

internal sealed record DecisionRequest(bool Approved);
