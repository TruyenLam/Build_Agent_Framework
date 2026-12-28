using System.ComponentModel;
using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Shared;

[Description("Cancel an order.")]
static string CancelOrder([Description("The order number.")] int orderNumber) => $"Order {orderNumber} is cancelled.";

AIAgent agent = ModelClient.Create()
    .AsAIAgent(
        instructions: "You help customers with their orders. The customer has already signed in. Keep your answers brief.",
        name: "OrderAgent",
        tools: [AIFunctionFactory.Create(CancelOrder, name: nameof(CancelOrder))])
    .AsBuilder()
    .Use(runFunc: MeasureTime, runStreamingFunc: null) // New: the first layer is the outer one, so it measures everything.
    .Use(runFunc: HideEmailAddresses, runStreamingFunc: null)
    .Use(CheckToolCall)
    .Build();

Console.WriteLine(await agent.RunAsync("Please cancel order 1001. My email address is anna@example.com."));
Console.WriteLine(await agent.RunAsync("Please cancel order 2002 too."));

// New: start a clock, let the real agent answer, and print the time.
static async Task<AgentResponse> MeasureTime(
    IEnumerable<ChatMessage> messages, AgentSession? session, AgentRunOptions? options,
    AIAgent innerAgent, CancellationToken cancellationToken)
{
    var clock = Stopwatch.StartNew();
    try
    {
        return await innerAgent.RunAsync(messages, session, options, cancellationToken);
    }
    finally
    {
        // "finally" also runs when the agent fails, so you see how long a failed question took.
        Console.WriteLine($"[time] {clock.Elapsed.TotalSeconds:F1} seconds");
    }
}

// This runs around each question. The model never sees the email address.
static Task<AgentResponse> HideEmailAddresses(
    IEnumerable<ChatMessage> messages, AgentSession? session, AgentRunOptions? options,
    AIAgent innerAgent, CancellationToken cancellationToken)
{
    ChatMessage[] safeMessages =
        [.. messages.Select(message => new ChatMessage(message.Role, Regex.Replace(message.Text, @"\S+@\S+\.\w+", "[email]")))];

    Console.WriteLine($"[check] Sent to the model: {safeMessages[^1].Text}");

    // Continue with the real agent.
    return innerAgent.RunAsync(safeMessages, session, options, cancellationToken);
}

// This runs around each tool call. It can let the call continue, or answer in place of the tool.
static async ValueTask<object?> CheckToolCall(
    AIAgent agent, FunctionInvocationContext context,
    Func<FunctionInvocationContext, CancellationToken, ValueTask<object?>> next, CancellationToken cancellationToken)
{
    string order = context.Arguments["orderNumber"]?.ToString() ?? "";

    // Order 1001 belongs to this customer. A real program would look that up.
    if (order != "1001")
    {
        Console.WriteLine($"[check] Blocked {context.Function.Name} for order {order}");
        return "Not allowed: this order belongs to another customer.";
    }

    Console.WriteLine($"[check] Allowed {context.Function.Name} for order {order}");
    return await next(context, cancellationToken);
}
