using McpLesson;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Client;
using ModelContextProtocol.Server;
using Shared;

// New: an agent that the server offers as a tool. The caller sees one tool and does not know that a model is behind it.
AIAgent advisor = ModelClient.Create().AsAIAgent(
    instructions: "You are an expert for camping trips. Give a packing list of at most five things for the trip you are given.",
    name: "PackingAdvisor",
    description: "Suggests what to pack for a camping trip. Describe the trip in one sentence.");
var advisorTool = McpServerTool.Create(advisor.AsAIFunction(), new McpServerToolCreateOptions { ReadOnly = true });

// Part 1: the server. It offers the methods of ShopTools to any program that speaks MCP.
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Logging.AddFilter("Microsoft.Hosting.Lifetime", LogLevel.Information);

// Answer only when the caller uses the name of this computer. This stops a trick in which a website reaches a local server.
builder.Configuration["AllowedHosts"] = "localhost;127.0.0.1";
builder.Services.AddMcpServer().WithHttpTransport().WithTools<ShopTools>().WithTools([advisorTool]);

WebApplication app = builder.Build();
app.MapMcp("/mcp");
await app.StartAsync();

// Part 2: a client. It could be another program on another computer, because it knows only the address.
var address = new Uri(new Uri(app.Urls.First()), "/mcp");
await using McpClient client = await McpClient.CreateAsync(new HttpClientTransport(new HttpClientTransportOptions { Endpoint = address }));

// Ask the server what it can do. The names and descriptions come from the server.
IList<McpClientTool> tools = await client.ListToolsAsync();
foreach (McpClientTool tool in tools)
{
    Console.WriteLine($"[mcp] {tool.Name}: {tool.Description}");
}

// This agent only answers questions, so it gets only the tools that read.
AIAgent agent = ModelClient.Create().AsAIAgent(
    instructions: "You answer questions about the products of a camping shop. Use the tools. Keep your answers brief.",
    name: "ShopAgent",
    tools: [.. tools.Where(tool => tool.ProtocolTool.Annotations?.ReadOnlyHint == true)]);

Console.WriteLine(await agent.RunAsync("We go camping for one rainy weekend in October. What should we pack, and which tents do you have?"));

// Part 3: keep the server open, so that other programs can use it too.
Console.WriteLine($"The MCP server is at {address}. Press Ctrl+C to stop.");
await app.WaitForShutdownAsync();
