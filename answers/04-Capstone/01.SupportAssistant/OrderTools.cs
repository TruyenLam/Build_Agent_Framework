using System.Collections.Concurrent;
using System.ComponentModel;
using Microsoft.Extensions.AI;

namespace SupportAssistant;

/// <summary>The orders of one customer. The agent never sees the orders of other people.</summary>
internal sealed class OrderTools(string customer, RefundFile refunds)
{
    // A real program reads the orders from a database.
    private static readonly List<Order> s_orders =
    [
        new(1001, "anna", "Tent for two people", 120, DaysAgo: 10),
        new(1002, "anna", "Camping stove", 45, DaysAgo: 90),
        new(1003, "anna", "Sleeping bag", 60, DaysAgo: null), // New: this order is still on its way.
        new(2001, "ben", "Backpack", 80, DaysAgo: 5),
    ];

    // New: the addresses that changed. They are only in memory, like the orders.
    private readonly ConcurrentDictionary<int, string> _newAddresses = new();

    /// <summary>Reading is always allowed. A refund or a wrong address costs money, so a person must approve it.</summary>
    public IList<AITool> All =>
    [
        AIFunctionFactory.Create(GetOrders, name: nameof(GetOrders)),
        new ApprovalRequiredAIFunction(AIFunctionFactory.Create(RefundOrder, name: nameof(RefundOrder))),
        new ApprovalRequiredAIFunction(AIFunctionFactory.Create(ChangeAddress, name: nameof(ChangeAddress))),
    ];

    [Description("Get all orders of the customer, with the price in euros and the delivery.")]
    private string GetOrders() => string.Join("\n", s_orders
        .Where(order => order.Customer == customer)
        .Select(order => $"{order.Number}: {order.Product}, {order.Price} euros, " +
            (order.DaysAgo is null ? "on its way" : $"arrived {order.DaysAgo} days ago") +
            (_newAddresses.TryGetValue(order.Number, out string? address) ? $", new address: {address}" : "") +
            (refunds.Contains(order.Number) ? ", refunded" : "")));

    [Description("Refund an order of the customer. Use it only when the customer asks for a refund.")]
    private string RefundOrder([Description("The order number.")] int orderNumber)
    {
        // The model chooses the number, so the rules are checked here and not only in the instructions.
        Order? order = s_orders.Find(item => item.Number == orderNumber && item.Customer == customer);
        if (order is null)
        {
            return "Refused: this customer has no order with that number.";
        }

        if (order.DaysAgo is null)
        {
            return "Refused: the order has not arrived yet.";
        }

        if (order.DaysAgo > 45)
        {
            return "Refused: the order is older than 45 days.";
        }

        // Write the refund down before the money goes out. If the program stops in between,
        // the shop can still pay by hand. The other way round, it could pay twice.
        if (!refunds.TryAdd(orderNumber))
        {
            return "Refused: the order is already refunded.";
        }

        Console.WriteLine($"[tool] Refund of {order.Price} euros for order {orderNumber}");
        return $"Refunded {order.Price} euros. The money arrives within five working days.";
    }

    // New: the same kind of checks as for a refund.
    [Description("Change the delivery address of an order that is still on its way. Use it only when the customer gives a new address.")]
    private string ChangeAddress(
        [Description("The order number.")] int orderNumber,
        [Description("The complete new address, exactly as the customer wrote it.")] string address)
    {
        Order? order = s_orders.Find(item => item.Number == orderNumber && item.Customer == customer);
        if (order is null)
        {
            return "Refused: this customer has no order with that number.";
        }

        if (order.DaysAgo is not null)
        {
            return "Refused: the order has already arrived.";
        }

        if (string.IsNullOrWhiteSpace(address))
        {
            return "Refused: the address is empty.";
        }

        _newAddresses[orderNumber] = address.Trim();
        Console.WriteLine($"[tool] Order {orderNumber} now goes to {address.Trim()}");
        return "The address is changed.";
    }

    /// <summary>DaysAgo says when the order arrived. It is null while the order is on its way.</summary>
    private sealed record Order(int Number, string Customer, string Product, int Price, int? DaysAgo);
}
