using System.ComponentModel;
using System.Globalization;
using AgentNetCore.Data;
using AgentNetCore.Security;
using ModelContextProtocol.Server;

namespace AgentNetCore.Agents;

/// <summary>Reading tools for the shop. The assistant uses them, and the MCP server offers them to other programs.</summary>
[McpServerToolType]
internal sealed class ShopTools(AppDatabase database)
{
    [McpServerTool(ReadOnly = true), Description("Find products by a part of their name or category. Gives the price in euros and the stock.")]
    public string FindProducts([Description("A part of the name or category, or an empty text for all products.")] string text)
    {
        List<string> rows = database.Query(
            "SELECT id, name, category, price, stock FROM products WHERE name LIKE $text OR category LIKE $text ORDER BY id LIMIT 50",
            row => string.Create(CultureInfo.InvariantCulture, $"{row.GetInt32(0)}: {row.GetString(1)} ({row.GetString(2)}), {row.GetDouble(3)} euros, {row.GetInt32(4)} in stock"),
            ("$text", $"%{text}%"));
        return rows.Count == 0 ? "No product was found." : string.Join("\n", rows);
    }

    [McpServerTool(ReadOnly = true), Description("Find orders by the order number or a part of the name of the customer.")]
    public string FindOrders([Description("The order number, or a part of the name.")] string text)
    {
        List<string> rows = database.Query(
            """
            SELECT orders.id, customer, products.name, quantity, quantity * price, days_ago, refunds.order_id IS NOT NULL
            FROM orders JOIN products ON products.id = product_id LEFT JOIN refunds ON refunds.order_id = orders.id
            WHERE orders.id = $text OR customer LIKE $like ORDER BY orders.id LIMIT 50
            """,
            row => string.Create(CultureInfo.InvariantCulture,
                $"Order {row.GetInt32(0)}: {row.GetString(1)}, {row.GetInt32(3)} x {row.GetString(2)}, {row.GetDouble(4)} euros, arrived {row.GetInt32(5)} days ago{(row.GetBoolean(6) ? ", refunded" : "")}"),
            ("$text", text), ("$like", $"%{text}%"));
        return rows.Count == 0 ? "No order was found." : string.Join("\n", rows);
    }
}

/// <summary>The tool that costs money. It knows who is asking, so it can check what this person may do.</summary>
internal sealed class RefundTool(AppDatabase database, User user)
{
    private const double StaffLimit = 100;

    [Description("Refund a complete order. Use it only when the user asks for a refund.")]
    public string RefundOrder([Description("The order number.")] int orderNumber)
    {
        (double Amount, int DaysAgo)? order = database.Query(
            "SELECT quantity * price, days_ago FROM orders JOIN products ON products.id = product_id WHERE orders.id = $id",
            row => ((double, int)?)(row.GetDouble(0), row.GetInt32(1)),
            ("$id", orderNumber)).SingleOrDefault();

        // The rules are in code, so neither the model nor the user can go around them.
        if (order is not { } found)
        {
            return "Refused: there is no order with this number.";
        }

        if (found.DaysAgo > 45)
        {
            return "Refused: the order is older than 45 days.";
        }

        if (found.Amount > StaffLimit && !user.IsManager)
        {
            return $"Refused: only a manager may refund more than {StaffLimit} euros.";
        }

        // The order number is the primary key, so the database itself refuses a second refund.
        int added = database.Execute(
            "INSERT OR IGNORE INTO refunds VALUES ($id, $amount, $user, $now)",
            ("$id", orderNumber), ("$amount", found.Amount), ("$user", user.Name), ("$now", DateTime.UtcNow.ToString("O")));
        return added == 0
            ? "Refused: the order is already refunded."
            : string.Create(CultureInfo.InvariantCulture, $"Refunded {found.Amount} euros. The customer gets the money within five working days.");
    }
}
