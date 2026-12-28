using System.Globalization;

namespace DataAnalysis;

/// <summary>New: writes a second CSV file, with made-up rain for each day and city.</summary>
internal static class WeatherFile
{
    public static void Create(string file)
    {
        var random = new Random(7);
        using var writer = new StreamWriter(file);
        writer.WriteLine("day,city,rain_mm");

        for (var day = new DateOnly(2024, 12, 1); day <= new DateOnly(2026, 11, 30); day = day.AddDays(1))
        {
            foreach (string city in new[] { "Hamburg", "Berlin", "Munich", "Cologne" })
            {
                // It rains on about one day in three.
                int rain = random.Next(3) == 0 ? random.Next(1, 20) : 0;
                writer.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{day:yyyy-MM-dd},{city},{rain}"));
            }
        }
    }
}
