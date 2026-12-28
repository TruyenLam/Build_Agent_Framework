namespace AgentCompany.Company;

/// <summary>A department: what the colleagues know about it, and the rules that only the department itself knows.</summary>
internal sealed record Department(string Name, string Description, string Rules);

internal static class Departments
{
    public const string Coordinator = "Coordinator";
    public const string Sales = "Sales";
    public const string Warehouse = "Warehouse";
    public const string Production = "Production";
    public const string Purchasing = "Purchasing";
    public const string Accounting = "Accounting";

    public static readonly Department[] All =
    [
        new(Sales, "Prices, discounts, customers and their orders.",
            "A customer gets at most 5% discount, and only for 50 bikes or more."),
        new(Warehouse, "Finished bikes and parts in stock, and which parts are missing for a number of bikes.",
            "Finished bikes that are promised to customers are not free. Say clearly what is free and what is missing."),
        new(Production, "Free working hours, and when a number of bikes can be ready.",
            "Look at the schedule first: never plan bikes again that are already approved. Bikes that are free in stock do not have to be built. If you do not know which parts are missing, ask the Warehouse. " +
            "If parts are missing, ask Purchasing for the earliest and for the cheapest arrival of all parts, and calculate the date for both."),
        new(Purchasing, "Suppliers, prices, delivery times, and orders for parts.",
            "Always give two choices, the cheapest and the fastest, each with the quantity to order, the total price and the date when the last part arrives. " +
            "Orders cannot be smaller than the minimum quantity. Make one proposal for each part. If all parts together cost more than 5000 euros, ask Accounting first."),
        new(Accounting, "Money in the bank, costs and profit.",
            "At least 10000 euros must stay in the bank. A sale needs a profit of at least 20% of the price. Parts that stay in stock after the order are not an extra cost."),
    ];
}
