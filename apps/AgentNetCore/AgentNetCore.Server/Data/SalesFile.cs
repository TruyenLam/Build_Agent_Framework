using System.Globalization;

namespace AgentNetCore.Data;

/// <summary>Writes a CSV file with made-up sales. The numbers look random, but they are the same each time.</summary>
internal static class SalesFile
{
    private static readonly (string Name, string Category, int Price)[] s_products =
    [
        ("Tent for two people", "Tents", 120),
        ("Family tent", "Tents", 310),
        ("Camping stove", "Cooking", 45),
        ("Cooking set", "Cooking", 35),
        ("Sleeping bag", "Sleeping", 60),
        ("Sleeping mat", "Sleeping", 25),
    ];

    private static readonly string[] s_cities = ["Hamburg", "Berlin", "Munich", "Cologne"];

    public static int Create(string file)
    {
        // A fixed start value gives the same "random" numbers in each run.
        var random = new Random(42);
        int rows = 0;

        using var writer = new StreamWriter(file);
        writer.WriteLine("sold_on,city,channel,product,category,quantity,revenue");

        for (var day = new DateOnly(2024, 12, 1); day <= new DateOnly(2026, 11, 30); day = day.AddDays(1))
        {
            // People buy more camping equipment in the summer.
            int sales = 120 + (day.Month is >= 5 and <= 8 ? 80 : 0) + random.Next(40);
            for (int sale = 0; sale < sales; sale++)
            {
                (string product, string category, int price) = s_products[random.Next(s_products.Length)];
                string city = s_cities[random.Next(s_cities.Length)];
                string channel = random.Next(100) < 60 ? "Online" : "Store";

                // This is the problem that the analyst can find.
                if (day >= new DateOnly(2026, 9, 1) && category == "Tents" && channel == "Online" && random.Next(100) < 70)
                {
                    continue;
                }

                int quantity = random.Next(1, 4);
                writer.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{day:yyyy-MM-dd},{city},{channel},{product},{category},{quantity},{quantity * price}"));
                rows++;
            }
        }

        return rows;
    }
}
