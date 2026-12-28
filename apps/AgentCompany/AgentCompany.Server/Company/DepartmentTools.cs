using System.ComponentModel;
using System.Globalization;
using Microsoft.Extensions.AI;

namespace AgentCompany.Company;

/// <summary>
/// The tools of all departments, for one task. Each department gets only its own tools,
/// so it must ask a colleague for everything else. C# and SQL do the calculations, not the model.
/// </summary>
internal sealed class DepartmentTools(CompanyDatabase database, Proposals proposals, int task, Action<Proposal> onProposal)
{
    private const double WagePerHour = 32;

    public AITool[] For(string department) => department switch
    {
        Departments.Sales => [Tool(GetPrices), Tool(GetCustomerOrders), Tool(ProposeSale)],
        Departments.Warehouse => [Tool(GetStock), Tool(CheckParts)],
        Departments.Production => [Tool(GetSchedule), Tool(PlanProduction), Tool(ProposeProduction)],
        Departments.Purchasing => [Tool(GetOffers), Tool(ProposePurchase)],
        Departments.Accounting => [Tool(GetMoney), Tool(CalculateProfit)],
        _ => [],
    };

    [Description("The price of each bike.")]
    private string GetPrices() => database.Read("SELECT name AS product, price AS price_in_euros FROM products");

    [Description("The orders of customers that are not delivered yet.")]
    private string GetCustomerOrders() => database.Read("SELECT * FROM sales_orders ORDER BY deliver_by");

    [Description("Propose to accept an order of a customer. A person decides later.")]
    private string ProposeSale(string customer, string product, int quantity, [Description("Price of one bike in euros.")] double price, [Description("yyyy-MM-dd")] string deliverBy)
    {
        double listPrice = Number("SELECT price FROM products WHERE name = $name", product);
        double lowest = quantity >= 50 ? listPrice * 0.95 : listPrice;
        return listPrice == 0 ? "Refused: there is no such product."
            : quantity <= 0 || !IsDate(deliverBy) ? "Refused: check the quantity and the date."
            : price < lowest - 0.01 ? Text($"Refused: the lowest price is {lowest} euros.")
            : Propose(Departments.Sales, Proposals.Sale, Text($"Sell {quantity} x {product} to {customer} for {price} euros each, by {deliverBy}"), product, quantity, customer, price, deliverBy);
    }

    [Description("Finished bikes in stock, bikes that will be built because the owner has approved it, and how many bikes are promised to customers.")]
    private string GetStock() => database.Read(
        """
        SELECT name AS product, stock,
            (SELECT coalesce(sum(quantity), 0) FROM proposals WHERE kind = 'production' AND status = 'done' AND item = name) AS approved_to_build,
            (SELECT coalesce(sum(quantity), 0) FROM sales_orders WHERE product = name) AS promised
        FROM products
        """);

    [Description("Which parts a number of new bikes needs, on top of the bikes that are already approved, and how many are missing. Parts that are already ordered are listed too.")]
    private string CheckParts(string product, int quantity) => database.Read(
        """
        SELECT part, recipes.quantity * $quantity AS needed, stock - reserved AS free, ordered,
            max(0, recipes.quantity * $quantity - (stock - reserved) - ordered) AS missing
        FROM recipes JOIN (SELECT *, (SELECT coalesce(sum(quantity), 0) FROM deliveries WHERE deliveries.part = name) AS ordered FROM parts) ON name = part
        WHERE product = $name COLLATE NOCASE
        """, ("$name", product), ("$quantity", quantity));

    [Description("The bikes that the owner has already approved to build, and the hours of each week that are still free after them.")]
    private string GetSchedule() =>
        $"""
        Approved, with their hours already taken: {database.Read("SELECT description FROM proposals WHERE kind = 'production' AND status = 'done'")}
        Weeks: {database.Read("SELECT monday, hours - booked AS free_hours FROM weeks ORDER BY monday")}
        """;

    [Description("Calculate when a number of new bikes can be ready, on top of the bikes that are already approved, if all parts are there on the start date.")]
    private string PlanProduction(string product, int quantity, [Description("yyyy-MM-dd")] string partsReadyOn)
    {
        double needed = quantity * Number("SELECT hours FROM products WHERE name = $name", product);
        if (needed <= 0 || !IsDate(partsReadyOn))
        {
            return "Check the product, the quantity and the date.";
        }

        // Work can start in the first week that begins on or after this day.
        string plan = Text($"{needed} hours of work are needed.");
        double open = needed;
        foreach ((string monday, double free) in database.Query(
            "SELECT monday, hours - booked FROM weeks WHERE monday >= $date ORDER BY monday", row => (row.GetString(0), row.GetDouble(1)), ("$date", partsReadyOn)))
        {
            double used = Math.Min(open, free);
            open -= used;
            plan += Text($"\nWeek of {monday}: {free} free hours, {used} used.");
            if (open <= 0)
            {
                string friday = DateOnly.Parse(monday, CultureInfo.InvariantCulture).AddDays(4).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                return $"{plan}\nAll bikes are ready on Friday {friday}.";
            }
        }

        return Text($"{plan}\nNot possible in the planned weeks. {open} hours are missing.");
    }

    [Description("Propose to build bikes. A person decides later.")]
    private string ProposeProduction(string product, int quantity, [Description("The Monday on which the work starts, yyyy-MM-dd.")] string startWeek) =>
        quantity <= 0 || Number("SELECT hours FROM products WHERE name = $name", product) == 0 ? "Refused: check the product and the quantity."
            : Number("SELECT count(*) FROM weeks WHERE monday = $name", startWeek) == 0 ? "Refused: the start must be a Monday in the plan."
            : Propose(Departments.Production, Proposals.Production, $"Build {quantity} x {product}, starting in the week of {startWeek}", product, quantity, date: startWeek);

    [Description("All offers of the suppliers, for all parts.")]
    private string GetOffers() => database.Read(
        "SELECT part, supplier, price AS price_in_euros, date($today, '+' || days || ' days') AS arrives, minimum AS minimum_quantity FROM offers",
        ("$today", CompanyDatabase.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));

    [Description("Propose to buy parts. A person decides later.")]
    private string ProposePurchase(string part, int quantity, string supplier)
    {
        // The price and the date come from the offer, and not from the model.
        (double Price, int Days, int Minimum)? offer = database.Query(
            "SELECT price, days, minimum FROM offers WHERE part = $part COLLATE NOCASE AND supplier = $supplier",
            row => ((double, int, int)?)(row.GetDouble(0), row.GetInt32(1), row.GetInt32(2)), ("$part", part), ("$supplier", supplier)).SingleOrDefault();
        if (offer is not { } found)
        {
            return "Refused: this supplier has no such offer.";
        }

        if (quantity < found.Minimum)
        {
            return $"Refused: the minimum quantity is {found.Minimum}.";
        }

        string arrives = CompanyDatabase.Today.AddDays(found.Days).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return Propose(Departments.Purchasing, Proposals.Purchase,
            Text($"Buy {quantity} x {part} from {supplier} for {quantity * found.Price} euros, arriving on {arrives}"), part, quantity, supplier, found.Price, arrives);
    }

    [Description("The money in the bank. Purchases that the owner has approved are already paid.")]
    private string GetMoney() => database.Read("SELECT balance AS euros_in_the_bank_after_all_approved_purchases FROM cash");

    [Description("Calculate cost and profit of a sale with the normal costs of parts and work.")]
    private string CalculateProfit(string product, int quantity, [Description("Price of one bike in euros.")] double price, [Description("Extra costs of the whole sale in euros, such as a more expensive supplier, or 0.")] double extraCosts)
    {
        double parts = Number("SELECT coalesce(sum(cost * quantity), 0) FROM recipes JOIN parts ON name = part WHERE product = $name COLLATE NOCASE", product);
        double hours = Number("SELECT hours FROM products WHERE name = $name", product);
        if (parts == 0 || quantity <= 0 || price <= 0)
        {
            return "Check the product, the quantity and the price.";
        }

        double cost = quantity * (parts + (hours * WagePerHour)) + extraCosts;
        double revenue = quantity * price;
        return Text($"Revenue {revenue:0} euros, cost {cost:0} euros, profit {revenue - cost:0} euros, which is {(revenue - cost) / revenue * 100:0.0}% of the price.");
    }

    private string Propose(string department, string kind, string description, string item, int quantity, string? partner = null, double? price = null, string? date = null)
    {
        // The model may write "city bike". From here on, everybody uses the name in the database.
        string name = database.Query("SELECT name FROM products WHERE name = $name UNION SELECT name FROM parts WHERE name = $name", row => row.GetString(0), ("$name", item)).Single();
        description = description.Replace(item, name, StringComparison.OrdinalIgnoreCase);
        item = name;
        if (proposals.FindWaiting(kind, item) is { } other)
        {
            return $"Refused: proposal {other.Id} is already waiting for a decision: {other.Description}. The owner must decide about it before there can be another one.";
        }

        Proposal proposal = proposals.Add(task, department, kind, description, item, quantity, partner, price, date);
        onProposal(proposal);
        return $"Proposal {proposal.Id} is waiting for a decision. Nothing has happened yet.";
    }

    private double Number(string sql, string name) =>
        database.Query(sql, row => Convert.ToDouble(row.GetValue(0), CultureInfo.InvariantCulture), ("$name", name)).SingleOrDefault();

    private static bool IsDate(string text) => DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    private static string Text(FormattableString text) => FormattableString.Invariant(text);

    private static AIFunction Tool(Delegate method) => AIFunctionFactory.Create(method, name: method.Method.Name);
}
