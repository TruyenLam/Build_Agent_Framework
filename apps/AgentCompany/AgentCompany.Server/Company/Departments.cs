namespace AgentCompany.Company;

/// <summary>A department: what the colleagues know about it, and the rules that only the department itself knows.</summary>
internal sealed record Department(string Name, string Description, string Rules);

internal static class Departments
{
    public const string Coordinator = "Coordinator";
    public const string Sales = "Sales";
    public const string Materials = "Materials";
    public const string Production = "Production";
    public const string Purchasing = "Purchasing";
    public const string FinishedGoods = "Finished Goods";
    public const string Accounting = "Accounting";

    public static readonly Department[] All =
    [
        new(Sales, "Prices, discounts, customers and their orders.",
            "A customer gets at most 5% discount, and only for 1000 pieces or more."),
        new(Materials, "Fabric and trims in stock, and which materials are missing for a number of pieces.",
            "Materials that are reserved are not free. The calculation of your tool already contains the wastage, so do not add it again."),
        new(Production, "Free hours in cutting and sewing, and when a number of pieces can be ready.",
            "Look at the schedule first: never plan pieces again that are already approved. If you do not know which materials are missing, ask Materials. " +
            "If materials are missing, ask Purchasing for the earliest and for the cheapest arrival of all of them, and calculate the date for both."),
        new(Purchasing, "Suppliers of fabric and trims, prices, delivery times, and orders for materials.",
            "Always give two choices, the cheapest and the fastest, each with the quantity to order, the total price and the date when the last material arrives. " +
            "Orders cannot be smaller than the minimum quantity. Make one proposal for each material. If all materials together cost more than 5000 dollars, ask Accounting first."),
        new(FinishedGoods, "Finished pieces in stock, for each style, colour and size.",
            "Pieces that are promised to customers are not free. Say for each size how many are free and how many must be made. Too many pieces in one size do not help in another size."),
        new(Accounting, "Money in the bank, costs and profit.",
            "At least 10000 dollars must stay in the bank. A sale needs a profit of at least 20% of the price. Materials that stay in stock after the order are not an extra cost."),
    ];
}
