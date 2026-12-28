using System.Globalization;

namespace AgentCompany.Company;

/// <summary>A number of pieces in each size.</summary>
internal sealed record Sizes(int S, int M, int L, int XL)
{
    public int Total => S + M + L + XL;

    /// <summary>A large piece needs more fabric than a small one. Size M counts as one.</summary>
    public double FabricFactor => (S * 0.92) + M + (L * 1.08) + (XL * 1.16);

    public bool IsValid => S >= 0 && M >= 0 && L >= 0 && XL >= 0 && Total > 0;

    public override string ToString() => $"{Total} pieces ({S} S, {M} M, {L} L, {XL} XL)";
}

/// <summary>A style in one colour.</summary>
internal sealed record Product(string Name, double Price, double CuttingMinutes, double SewingMinutes);

/// <summary>How much of a material is needed, with the wastage, and how much of it is missing.</summary>
internal sealed record Need(string Material, string Unit, double Needed, double Free, double Ordered, double Cost)
{
    public double Missing => Math.Max(0, Needed - Free - Ordered);
}

/// <summary>The pieces that can be made in one week, and the hours that this takes.</summary>
internal sealed record WorkWeek(string Monday, int Pieces, double CuttingHours, double SewingHours);

/// <summary>The two calculations of a garment factory. The agents use them for plans, and the program uses them again after a yes.</summary>
internal sealed class Factory(CompanyDatabase database)
{
    public Product? FindProduct(string name) => database.Query(
        "SELECT name, price, cutting_minutes, sewing_minutes FROM products WHERE name = $name",
        row => new Product(row.GetString(0), row.GetDouble(1), row.GetDouble(2), row.GetDouble(3)), ("$name", name.Trim())).SingleOrDefault();

    /// <summary>Bill of materials: the use for one piece, plus the wastage, for all pieces.</summary>
    /// <param name="by">Count only the deliveries that arrive until this day.</param>
    public List<Need> GetNeeds(Product product, Sizes sizes, string by = "9999-12-31") => database.Query(
        """
        SELECT material, unit, quantity, wastage, unit = 'm', stock - reserved,
            (SELECT coalesce(sum(deliveries.quantity), 0) FROM deliveries WHERE deliveries.material = name AND arrives <= $by), cost
        FROM recipes JOIN materials ON name = material WHERE product = $product
        """,
        row =>
        {
            double pieces = row.GetBoolean(4) ? sizes.FabricFactor : sizes.Total;
            double needed = Math.Ceiling(Math.Round(pieces * row.GetDouble(2) * (1 + row.GetDouble(3)), 6));
            return new Need(row.GetString(0), row.GetString(1), needed, row.GetDouble(5), row.GetDouble(6), needed * row.GetDouble(7));
        }, ("$product", product.Name), ("$by", by));

    /// <summary>Fills the free hours week by week. A piece needs cutting and sewing, so the smaller number decides.</summary>
    public List<WorkWeek> Plan(Product product, int pieces, string from)
    {
        var plan = new List<WorkWeek>();
        foreach ((string monday, double cutting, double sewing) in database.Query(
            "SELECT monday, cutting_hours - cutting_booked, sewing_hours - sewing_booked FROM weeks WHERE monday >= $from ORDER BY monday",
            row => (row.GetString(0), row.GetDouble(1), row.GetDouble(2)), ("$from", from)))
        {
            double possible = Math.Min(cutting * 60 / product.CuttingMinutes, sewing * 60 / product.SewingMinutes);
            int made = Math.Min(pieces, (int)Math.Floor(Math.Round(possible, 6)));
            pieces -= made;
            plan.Add(new WorkWeek(monday, made, made * product.CuttingMinutes / 60, made * product.SewingMinutes / 60));
            if (pieces == 0)
            {
                break;
            }
        }

        return plan;
    }

    public static string FridayOf(string monday) =>
        DateOnly.Parse(monday, CultureInfo.InvariantCulture).AddDays(4).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
