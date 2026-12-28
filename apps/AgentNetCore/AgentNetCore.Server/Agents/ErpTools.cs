using System.ComponentModel;
using System.Globalization;
using AgentNetCore.Data;
using AgentNetCore.Security;
using Microsoft.Data.Sqlite;
using ModelContextProtocol.Server;

namespace AgentNetCore.Agents;

/// <summary>Reading tools for the factory. The assistant uses them, and the MCP server offers them to other programs.</summary>
[McpServerToolType]
internal sealed class ErpTools(AppDatabase database)
{
    [McpServerTool(ReadOnly = true), Description("Find finished products by a part of their name. Gives the price in dollars and the pieces in stock for each size.")]
    public string FindProducts([Description("A part of the name, such as polo or navy, or an empty text for all products.")] string text) => ToText("No product was found.", database.Query(
        "SELECT name, price, s, m, l, xl FROM products WHERE name LIKE $like ORDER BY id LIMIT 50",
        row => Text($"{row.GetString(0)}: {row.GetDouble(1):0.00} dollars, in stock {row.GetInt32(2)} S, {row.GetInt32(3)} M, {row.GetInt32(4)} L, {row.GetInt32(5)} XL"),
        ("$like", $"%{text}%")));

    [McpServerTool(ReadOnly = true), Description("Find fabric and trims by a part of their name. Gives the stock and the smallest stock that we want to have.")]
    public string FindMaterials([Description("A part of the name, such as fabric or button, or an empty text for all materials.")] string text) => ToText("No material was found.", database.Query(
        "SELECT name, unit, stock, minimum FROM material_stock WHERE name LIKE $like ORDER BY id LIMIT 50",
        row => Text($"{row.GetString(0)}: {row.GetDouble(2):0.##} {row.GetString(1)} in stock, minimum {row.GetDouble(3):0.##}{(row.GetDouble(2) < row.GetDouble(3) ? ", TOO LOW" : "")}"),
        ("$like", $"%{text}%")));

    [McpServerTool(ReadOnly = true), Description("Find customer orders by the order number, or by a part of the name of the customer or product. An empty text gives all orders.")]
    public string FindOrders([Description("The order number, or a part of a name.")] string text) => ToText("No order was found.", database.Query(
        """
        SELECT orders.id, customer, name, orders.s, orders.m, orders.l, orders.xl, price, deliver_by, status
        FROM orders JOIN products ON products.id = product_id
        WHERE orders.id = $text OR customer LIKE $like OR name LIKE $like ORDER BY deliver_by LIMIT 50
        """,
        row => Text($"Order {row.GetInt32(0)}: {row.GetString(1)}, {row.GetString(2)}, {row.GetInt32(3)} S, {row.GetInt32(4)} M, {row.GetInt32(5)} L, {row.GetInt32(6)} XL, {row.GetDouble(7):0.00} dollars each, deliver by {row.GetString(8)}, {row.GetString(9)}"),
        ("$text", text), ("$like", $"%{text}%")));

    [McpServerTool(ReadOnly = true), Description("The bill of materials of one order: for each fabric and trim how much the order needs with wastage, how much is already issued, and how much is in stock.")]
    public string GetBillOfMaterials([Description("The order number.")] int orderNumber) => ToText("No order was found.", database.Query(
        $"{Need.Sql} ORDER BY material", row => Need.Read(row).ToString(), ("$order", orderNumber)));

    /// <summary>What the user sees before a decision. It comes from the database, and not from the model.</summary>
    public string DescribeIssue(string orderNumber, string material) =>
        int.TryParse(orderNumber, out int number) && Need.Find(database, number, material) is { } need
            ? $"{FindOrders(orderNumber)}\n{need}"
            : "This order does not use this material.";

    private static string ToText(string nothing, List<string> rows) => rows.Count == 0 ? nothing : string.Join("\n", rows);

    private static string Text(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}

/// <summary>One line of the bill of materials of an order.</summary>
internal sealed record Need(string Material, string Unit, double Needed, double Issued, double Stock, string Status)
{
    // A large piece needs more fabric than a small one, and size M counts as one. Trims are the same for all sizes.
    public const string Sql = """
        SELECT * FROM (
            SELECT material_stock.name AS material, unit,
                (CASE unit WHEN 'm' THEN s * 0.92 + m + l * 1.08 + xl * 1.16 ELSE s + m + l + xl END) * quantity * (1 + wastage) AS needed,
                (SELECT coalesce(sum(issues.quantity), 0) FROM issues WHERE order_id = orders.id AND material_id = material_stock.id) AS issued, stock, status
            FROM orders JOIN recipes USING (product_id) JOIN material_stock ON material_stock.id = material_id WHERE orders.id = $order)
        """;

    public static Need Read(SqliteDataReader row) => new(
        row.GetString(0), row.GetString(1), Math.Ceiling(Math.Round(row.GetDouble(2), 6)), row.GetDouble(3), row.GetDouble(4), row.GetString(5));

    public static Need? Find(AppDatabase database, int orderNumber, string material) =>
        database.Query($"{Sql} WHERE material = $material COLLATE NOCASE", Read, ("$order", orderNumber), ("$material", material.Trim())).SingleOrDefault();

    public override string ToString() => string.Create(CultureInfo.InvariantCulture,
        $"{Material}: {Needed:0.##} {Unit} needed, {Issued:0.##} already issued, {Stock:0.##} in stock");
}

/// <summary>The tool that changes the stock. It knows who is asking, so it can check what this person may do.</summary>
internal sealed class IssueTool(AppDatabase database, User user)
{
    // One at a time, so that two people cannot take the same roll of fabric.
    private static readonly Lock s_lock = new();

    [Description("Issue a material from the warehouse to production, for one order. Use it only when the user asks for it.")]
    public string IssueMaterial(
        [Description("The order number.")] int orderNumber,
        [Description("The exact name of the material, from the bill of materials.")] string material,
        [Description("How much, in the unit of the material.")] double quantity)
    {
        lock (s_lock)
        {
            // The rules are in code, so neither the model nor the user can go around them.
            if (Need.Find(database, orderNumber, material) is not { } need)
            {
                return "Refused: this order does not use this material.";
            }

            if (need.Status != "in production")
            {
                return $"Refused: the order is {need.Status}, so it needs no material now.";
            }

            if (!(quantity > 0) || quantity > need.Stock)
            {
                return Text($"Refused: there are {need.Stock:0.##} {need.Unit} in stock.");
            }

            double open = Math.Max(0, need.Needed - need.Issued);
            if (quantity > open && !user.IsManager)
            {
                return Text($"Refused: the order needs only {open:0.##} {need.Unit} more. Only a manager may issue more than that.");
            }

            database.Execute(
                "INSERT INTO issues (order_id, material_id, quantity, issued_by, issued_at) SELECT $order, id, $quantity, $user, $now FROM materials WHERE name = $material",
                ("$order", orderNumber), ("$quantity", quantity), ("$user", user.Name), ("$now", DateTime.UtcNow.ToString("O")), ("$material", need.Material));
            return Text($"Issued {quantity:0.##} {need.Unit} of {need.Material} for order {orderNumber}. {need.Stock - quantity:0.##} {need.Unit} are left in stock.");
        }
    }

    private static string Text(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
