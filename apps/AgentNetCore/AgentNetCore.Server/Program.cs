using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.RateLimiting;
using AgentNetCore.Agents;
using AgentNetCore.Chat;
using AgentNetCore.Data;
using AgentNetCore.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Shared;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Data
string data = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "data")).FullName;
string factoryFile = Path.Combine(data, "factory.duckdb");
if (!File.Exists(factoryFile))
{
    string sales = Path.Combine(data, "sales.csv");
    string production = Path.Combine(data, "production.csv");
    FactoryFiles.CreateSales(sales);
    FactoryFiles.CreateProduction(production);
    FactoryData.Import(factoryFile, sales, production);
}

builder.Services.AddSingleton(new AppDatabase(Path.Combine(data, "erp.db")));
builder.Services.AddSingleton(_ => new FactoryData(factoryFile));

// Agents
builder.Services.AddSingleton(ModelClient.Create());
builder.Services.AddSingleton<ErpTools>();
builder.Services.AddSingleton<ReportTeam>();
builder.Services.AddSingleton<AssistantFactory>();
builder.Services.AddSingleton<ConversationStore>();
builder.Services.AddSingleton<ChatService>();
builder.Services.AddMcpServer().WithHttpTransport().WithTools<ErpTools>();

// Security: people have a cookie, and other apps have an API key.
const string AnyScheme = "CookieOrKey";
builder.Services.AddSingleton(new ApiKeys(builder.Configuration["CLIENT_KEYS"]));
builder.Services.AddAuthentication(AnyScheme)
    .AddPolicyScheme(AnyScheme, null, options => options.ForwardDefaultSelector = http =>
        http.Request.Headers.ContainsKey("X-Api-Key") ? ApiKeyHandler.SchemeName : CookieAuthenticationDefaults.AuthenticationScheme)
    .AddScheme<AuthenticationSchemeOptions, ApiKeyHandler>(ApiKeyHandler.SchemeName, null)
    .AddCookie(options =>
    {
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("PerUser", http => RateLimitPartition.GetFixedWindowLimiter(
        http.User.Identity?.Name ?? "",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
});
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

WebApplication app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.Use((http, next) =>
{
    // The page loads nothing from other addresses. Without this, a picture in an answer could send data to a stranger.
    http.Response.Headers.ContentSecurityPolicy = "default-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; frame-ancestors 'none'";
    return next(http);
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapOpenApi();
app.MapMcp("/mcp").RequireAuthorization();

// Sign-in for the demo: choose a person, without a password. It exists only while you develop.
if (app.Environment.IsDevelopment())
{
    app.MapGet("/api/demo-users", () => User.Demo);
    app.MapPost("/api/sign-in", async (SignInRequest request, HttpContext http) =>
    {
        if (Array.Find(User.Demo, item => item.Name == request.Name) is not { } user)
        {
            return Results.Problem("There is no such person.", statusCode: StatusCodes.Status400BadRequest);
        }

        await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, user.ToPrincipal(CookieAuthenticationDefaults.AuthenticationScheme));
        return Results.Ok(user);
    });
}

RouteGroupBuilder api = app.MapGroup("/api").RequireAuthorization();
api.MapGet("/me", (ClaimsPrincipal principal) => User.From(principal));
api.MapPost("/sign-out", (HttpContext http) => http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme));

api.MapGet("/conversations", (ClaimsPrincipal principal, ConversationStore store) => store.List(User.From(principal)));
api.MapGet("/conversations/{id}", (string id, ClaimsPrincipal principal, ConversationStore store) =>
    store.Find(User.From(principal), id) is { } conversation ? Results.Ok(conversation.Messages) : Results.NotFound());
api.MapDelete("/conversations/{id}", (string id, ClaimsPrincipal principal, ConversationStore store) =>
    store.Delete(User.From(principal), id) ? Results.NoContent() : Results.NotFound());

api.MapPost("/chat", (ChatRequest request, ClaimsPrincipal principal, ChatService chat, CancellationToken cancellationToken) =>
{
    var user = User.From(principal);
    return chat.Open(user, request, out int status, out string problem) is { } conversation
        ? TypedResults.ServerSentEvents(ToEvents(chat.AnswerAsync(user, conversation, request, cancellationToken)))
        : Results.Problem(problem, statusCode: status);
}).RequireRateLimiting("PerUser");

if (!File.Exists(Path.Combine(app.Environment.ContentRootPath, "wwwroot", "index.html")))
{
    app.MapGet("/", () => "The user interface is not built yet. See apps/AgentNetCore/README.md.");
}

app.Run();

// Each step becomes one event with JSON.
static async IAsyncEnumerable<SseItem<string>> ToEvents(IAsyncEnumerable<ChatEvent> steps, [EnumeratorCancellation] CancellationToken cancellationToken = default)
{
    await foreach (ChatEvent step in steps.WithCancellation(cancellationToken))
    {
        yield return new SseItem<string>(JsonSerializer.Serialize(step, JsonSerializerOptions.Web), step.Type);
    }
}

internal sealed record SignInRequest(string Name);
