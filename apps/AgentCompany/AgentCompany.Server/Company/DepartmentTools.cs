using System.ComponentModel;
using System.Globalization;
using Microsoft.Extensions.AI;

namespace AgentCompany.Company;

/// <summary>
/// The tools of each department. A department has only its own tools, so it must ask a colleague for everything else.
/// All tools read or calculate. The three Propose tools only write a proposal, which waits for a person.
/// </summary>
internal sealed class DepartmentTools(CompanyDatabase database, Factory factory, Proposals proposals, int task, Action<Proposal> onProposal)
{
    private const double WagePerHour = 8;

    public AITool[] For(string department) => department switch
    {
        Departments.Sales => [Tool(GetPrices), Tool(GetCustomerOrders), Tool(ProposeSale)],
        Departments.Materials => [Tool(GetMaterials), Tool(CheckMaterials)],
        Departments.Production => [Tool(GetSchedule), Tool(PlanProduction), Tool(ProposeProduction)],
        Departments.Purchasing => [Tool(GetOffers), Tool(ProposePurchase)],
        Departments.FinishedGoods => [Tool(GetFinishedGoods)],
        Departments.Accounting => [Tool(GetMoney), Tool(CalculateProfit)],
        _ => [],
    };

    [Description("The price of one piece of each product.")]
    private string GetPrices() => database.Read("SELECT name AS product, price AS price_in_dollars FROM products");

    [Description("The orders of customers that are not delivered yet, with the pieces for each size.")]
    private string GetCustomerOrders() => database.Read("SELECT * FROM customer_orders ORDER BY deliver_by");

    [Description("Propose to accept an order of a customer. A person decides later.")]
    private string ProposeSale(
        string customer, string product, int s, int m, int l, int xl,
        [Description("Price of one piece in dollars.")] double price, [Description("yyyy-MM-dd")] string deliverBy)
    {
        var sizes = new Sizes(s, m, l, xl);
        if (factory.FindProduct(product) is not { } found)
        {
            return UnknownProduct();
        }

        double lowest = sizes.Total >= 1000 ? found.Price * 0.95 : found.Price;
        return !sizes.IsValid || !IsDate(deliverBy) ? "Refused: check the pieces and the date."
            : price < lowest - 0.001 ? Text($"Refused: the lowest price is {lowest:0.00} dollars.")
            : Propose(Departments.Sales, Proposals.Sale, Text($"Sell {sizes} of {found.Name} to {customer} for {price:0.00} dollars each, by {deliverBy}"),
                found.Name, sizes.Total, sizes, customer, price, deliverBy);
    }

    [Description("Finished pieces for each size: in stock, promised to customers, and approved to make but not made yet.")]
    private string GetFinishedGoods() => database.Read(
        """
        SELECT name AS product, 'in stock' AS state, s, m, l, xl FROM products
        UNION ALL SELECT product, 'promised to customers', sum(s), sum(m), sum(l), sum(xl) FROM customer_orders GROUP BY product
        UNION ALL SELECT item, 'approved to make', sum(s), sum(m), sum(l), sum(xl) FROM proposals WHERE kind = 'production' AND status = 'done' GROUP BY item
        ORDER BY 1, 2
        """);

    [Description("All fabric and trims: in stock, and reserved for approved production.")]
    private string GetMaterials() => database.Read("SELECT name AS material, unit, stock, reserved, stock - reserved AS free FROM materials");

    [Description("Which materials a number of new pieces needs, on top of the pieces that are already approved, and how much is missing. The wastage is included.")]
    private string CheckMaterials(string product, int s, int m, int l, int xl)
    {
        var sizes = new Sizes(s, m, l, xl);
        return factory.FindProduct(product) is not { } found ? UnknownProduct()
            : !sizes.IsValid ? "Check the pieces."
            : $"For {sizes} of {found.Name}:\n" + string.Join("\n", factory.GetNeeds(found, sizes).Select(need =>
                Text($"{need.Material}: {need.Needed:0.##} {need.Unit} needed, {need.Free:0.##} free, {need.Ordered:0.##} already ordered, {need.Missing:0.##} missing")));
    }

    [Description("The production that the owner has already approved, and the hours of each week that are still free after it.")]
    private string GetSchedule() =>
        $"""
        Approved, with the hours already taken: {database.Read("SELECT description FROM proposals WHERE kind = 'production' AND status = 'done'")}
        Weeks: {database.Read("SELECT monday, round(cutting_hours - cutting_booked, 1) AS free_cutting_hours, round(sewing_hours - sewing_booked, 1) AS free_sewing_hours FROM weeks ORDER BY monday")}
        """;

    [Description("Calculate when a number of new pieces can be ready, on top of the pieces that are already approved, if all materials are there on the start date.")]
    private string PlanProduction(string product, [Description("All sizes together.")] int pieces, [Description("yyyy-MM-dd")] string materialsReadyOn)
    {
        if (factory.FindProduct(product) is not { } found)
        {
            return UnknownProduct();
        }

        if (pieces <= 0 || !IsDate(materialsReadyOn))
        {
            return "Check the pieces and the date.";
        }

        // Work can start in the first week that begins on or after this day.
        List<WorkWeek> plan = factory.Plan(found, pieces, materialsReadyOn);
        string text = string.Concat(plan.Select(week =>
            Text($"Week of {week.Monday}: {week.Pieces} pieces, {week.CuttingHours:0.#} hours of cutting, {week.SewingHours:0.#} hours of sewing.\n")));
        int open = pieces - plan.Sum(week => week.Pieces);
        return text + (open == 0
            ? $"All pieces are ready on Friday {Factory.FridayOf(plan[^1].Monday)}."
            : $"Not possible in the planned weeks. {open} pieces are left.");
    }

    [Description("Propose to make pieces. A person decides later.")]
    private string ProposeProduction(string product, int s, int m, int l, int xl, [Description("The Monday on which the work starts, yyyy-MM-dd.")] string startWeek)
    {
        var sizes = new Sizes(s, m, l, xl);
        return factory.FindProduct(product) is not { } found ? UnknownProduct()
            : !sizes.IsValid ? "Refused: check the pieces."
            : database.Query("SELECT 1 FROM weeks WHERE monday = $monday", row => 1, ("$monday", startWeek)).Count == 0 ? "Refused: the start must be a Monday in the plan."
            : Propose(Departments.Production, Proposals.Production, $"Make {sizes} of {found.Name}, starting in the week of {startWeek}", found.Name, sizes.Total, sizes, date: startWeek);
    }

    [Description("All offers of the suppliers, for all materials.")]
    private string GetOffers() => database.Read(
        """
        SELECT offers.material, supplier, offers.price AS price_in_dollars, unit, date($today, '+' || days || ' days') AS arrives, minimum AS minimum_quantity
        FROM offers JOIN materials ON name = offers.material
        """, ("$today", CompanyDatabase.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));

    [Description("Propose to buy a material. A person decides later.")]
    private string ProposePurchase(string material, int quantity, string supplier)
    {
        // The price and the date come from the offer, and not from the model.
        var offer = database.Query(
            "SELECT name, unit, price, days, minimum FROM offers JOIN materials ON name = material WHERE material = $material AND supplier = $supplier",
            row => new { Name = row.GetString(0), Unit = row.GetString(1), Price = row.GetDouble(2), Days = row.GetInt32(3), Minimum = row.GetInt32(4) },
            ("$material", material), ("$supplier", supplier)).SingleOrDefault();
        if (offer is null)
        {
            return "Refused: this supplier has no such offer.";
        }

        if (quantity < offer.Minimum)
        {
            return $"Refused: the minimum quantity is {offer.Minimum}.";
        }

        string arrives = CompanyDatabase.Today.AddDays(offer.Days).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return Propose(Departments.Purchasing, Proposals.Purchase,
            Text($"Buy {quantity} {offer.Unit} of {offer.Name} from {supplier} for {quantity * offer.Price:0.00} dollars, arriving on {arrives}"),
            offer.Name, quantity, null, supplier, offer.Price, arrives);
    }

    [Description("The money in the bank. Purchases that the owner has approved are already paid.")]
    private string GetMoney() => database.Read("SELECT round(balance, 2) AS dollars_in_the_bank_after_all_approved_purchases FROM cash");

    [Description("Calculate cost and profit of a sale with the normal costs of materials, wastage and work.")]
    private string CalculateProfit(
        string product, int s, int m, int l, int xl, [Description("Price of one piece in dollars.")] double price,
        [Description("Extra costs of the whole sale in dollars, such as the higher price of a faster supplier, or 0.")] double extraCosts)
    {
        var sizes = new Sizes(s, m, l, xl);
        if (factory.FindProduct(product) is not { } found)
        {
            return UnknownProduct();
        }

        if (!sizes.IsValid || price <= 0)
        {
            return "Check the pieces and the price.";
        }

        double materials = factory.GetNeeds(found, sizes).Sum(need => need.Cost);
        double work = sizes.Total * (found.CuttingMinutes + found.SewingMinutes) / 60 * WagePerHour;
        double revenue = sizes.Total * price;
        double profit = revenue - materials - work - extraCosts;
        return Text($"Revenue {revenue:0} dollars, materials {materials:0}, work {work:0}, extra costs {extraCosts:0}, profit {profit:0} dollars, which is {profit / revenue * 100:0.0}% of the price.");
    }

    private string Propose(string department, string kind, string description, string item, int quantity, Sizes? sizes, string? partner = null, double? price = null, string? date = null)
    {
        Proposal? old = proposals.ReplaceWaiting(kind, item, partner);
        if (old is not null)
        {
            onProposal(old);
        }

        Proposal proposal = proposals.Add(task, department, kind, description, item, quantity, sizes, partner, price, date);
        onProposal(proposal);
        return $"Proposal {proposal.Id} is waiting for a decision.{(old is null ? "" : $" It replaces proposal {old.Id}.")} Nothing has happened yet.";
    }

    private string UnknownProduct() =>
        $"There is no such product. Use one of these names: {string.Join(", ", database.Query("SELECT name FROM products", row => row.GetString(0)))}.";

    private static bool IsDate(string text) => DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    private static string Text(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

    private static AIFunction Tool(Delegate method) => AIFunctionFactory.Create(method, name: method.Method.Name);
}
