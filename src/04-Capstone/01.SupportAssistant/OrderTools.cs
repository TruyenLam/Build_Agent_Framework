using System.ComponentModel;
using Microsoft.Extensions.AI;

namespace SupportAssistant;

/// <summary>The orders of one customer. The agent never sees the orders of other people.</summary>
internal sealed class OrderTools(string customer)
{
    // A real program reads the orders from a database.
    private static readonly List<Order> s_orders =
    [
        new(1001, "anna", "Tent for two people", 120, DaysAgo: 10),
        new(1002, "anna", "Camping stove", 45, DaysAgo: 90),
        new(2001, "ben", "Backpack", 80, DaysAgo: 5),
    ];

    private readonly HashSet<int> _refunded = [];

    /// <summary>Reading is always allowed. A refund costs money, so a person must approve it.</summary>
    public IList<AITool> All =>
    [
        AIFunctionFactory.Create(GetOrders, name: nameof(GetOrders)),
        new ApprovalRequiredAIFunction(AIFunctionFactory.Create(RefundOrder, name: nameof(RefundOrder))),
    ];

    [Description("Get all orders of the customer, with the price in euros and how many days ago they arrived.")]
    private string GetOrders() => string.Join("\n", s_orders
        .Where(order => order.Customer == customer)
        .Select(order => $"{order.Number}: {order.Product}, {order.Price} euros, arrived {order.DaysAgo} days ago" +
            (_refunded.Contains(order.Number) ? ", refunded" : "")));

    [Description("Refund an order of the customer. Use it only when the customer asks for a refund.")]
    private string RefundOrder([Description("The order number.")] int orderNumber)
    {
        // The model chooses the number, so the rules are checked here and not only in the instructions.
        Order? order = s_orders.Find(item => item.Number == orderNumber && item.Customer == customer);
        if (order is null)
        {
            return "Refused: this customer has no order with that number.";
        }

        if (order.DaysAgo > 45)
        {
            return "Refused: the order is older than 45 days.";
        }

        if (!_refunded.Add(orderNumber))
        {
            return "Refused: the order is already refunded.";
        }

        Console.WriteLine($"[tool] Refund of {order.Price} euros for order {orderNumber}");
        return $"Refunded {order.Price} euros. The money arrives within five working days.";
    }

    private sealed record Order(int Number, string Customer, string Product, int Price, int DaysAgo);
}
