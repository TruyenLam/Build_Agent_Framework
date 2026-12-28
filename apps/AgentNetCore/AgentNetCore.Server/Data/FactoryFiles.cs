using System.Globalization;

namespace AgentNetCore.Data;

/// <summary>Writes two CSV files with made-up sales and production. The numbers look random, but they are the same each time.</summary>
internal static class FactoryFiles
{
    private static readonly (string Style, string Colour, double Price, double FabricUse)[] s_products =
    [
        ("Polo shirt", "Navy", 14, 1.15),
        ("Polo shirt", "White", 14, 1.15),
        ("T-shirt", "White", 6.5, 0.85),
        ("T-shirt", "Black", 6.5, 0.85),
        ("Hoodie", "Grey", 26, 1.6),
    ];

    private static readonly string[] s_markets = ["Germany", "France", "Spain", "Sweden"];

    private static readonly string[] s_sizes = ["S", "M", "M", "L", "L", "XL"];

    private static readonly DateOnly s_firstDay = new(2025, 1, 1);

    private static readonly DateOnly s_lastDay = new(2026, 12, 31);

    // From this day on, two things go wrong. The analyst can find both.
    private static readonly DateOnly s_change = new(2026, 9, 1);

    public static void CreateSales(string file)
    {
        // A fixed start value gives the same "random" numbers in each run.
        var random = new Random(42);
        using var writer = new StreamWriter(file);
        writer.WriteLine("shipped_on,market,style,colour,size,pieces,revenue");
        for (DateOnly day = s_firstDay; day <= s_lastDay; day = day.AddDays(1))
        {
            // Shops order more clothes before the summer.
            int lines = 20 + (day.Month is >= 3 and <= 6 ? 10 : 0) + random.Next(8);
            for (int line = 0; line < lines; line++)
            {
                (string style, string colour, double price, _) = s_products[random.Next(s_products.Length)];
                string market = s_markets[random.Next(s_markets.Length)];
                if (day >= s_change && style == "Hoodie" && market == "Sweden" && random.Next(100) < 80)
                {
                    continue;
                }

                int pieces = random.Next(1, 9) * 5;
                Write(writer, $"{day:yyyy-MM-dd},{market},{style},{colour},{s_sizes[random.Next(s_sizes.Length)]},{pieces},{pieces * price:0.00}");
            }
        }
    }

    public static void CreateProduction(string file)
    {
        var random = new Random(43);
        using var writer = new StreamWriter(file);
        writer.WriteLine("made_on,sewing_line,style,colour,pieces,defects,fabric_planned_m,fabric_used_m");
        for (DateOnly day = s_firstDay; day <= s_lastDay; day = day.AddDays(1))
        {
            if (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                continue;
            }

            for (int line = 1; line <= 4; line++)
            {
                (string style, string colour, _, double fabricUse) = s_products[random.Next(s_products.Length)];
                int pieces = random.Next(140, 220);
                bool isBad = day >= s_change && line == 3;
                int defects = (int)Math.Round(pieces * (0.015 + (random.NextDouble() * 0.015) + (isBad ? 0.035 : 0)));

                // The plan contains 5% wastage.
                double planned = pieces * fabricUse * 1.05;
                double used = planned * (0.98 + (random.NextDouble() * 0.04) + (isBad ? 0.08 : 0));
                Write(writer, $"{day:yyyy-MM-dd},Line {line},{style},{colour},{pieces},{defects},{planned:0.0},{used:0.0}");
            }
        }
    }

    private static void Write(StreamWriter writer, FormattableString row) => writer.WriteLine(row.ToString(CultureInfo.InvariantCulture));
}
