using System.ComponentModel;
using System.Globalization;
using System.Text;
using Microsoft.Data.Sqlite;

namespace DatabaseLesson;

/// <summary>Our own query. The model never writes SQL here.</summary>
internal sealed class SalesQueries : IDisposable
{
    private readonly SqliteConnection _connection;

    public SalesQueries(string file)
    {
        _connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = file,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false,
        }.ToString());
        _connection.Open();
    }

    [Description("Get the number of pieces and the money for each product that was sold.")]
    public string GetSales(
        [Description("The first day, as yyyy-MM-dd.")] DateOnly from,
        [Description("The last day, as yyyy-MM-dd.")] DateOnly to,
        [Description("The city of the customers, or null for all cities.")] string? city = null)
    {
        Console.WriteLine($"[tool] GetSales({from:yyyy-MM-dd}, {to:yyyy-MM-dd}, {city ?? "all cities"})");

        using SqliteCommand command = _connection.CreateCommand();
        command.CommandText = """
            SELECT products.name, SUM(orders.quantity), SUM(orders.quantity * products.price)
            FROM orders
            JOIN products ON products.id = orders.product_id
            JOIN customers ON customers.id = orders.customer_id
            WHERE orders.ordered_on BETWEEN $from AND $to
              AND ($city IS NULL OR customers.city = $city COLLATE NOCASE)
            GROUP BY products.id
            ORDER BY 2 DESC
            """;

        // Always give values as parameters. If you put them into the text of the query, a value could change the query.
        command.Parameters.AddWithValue("$from", from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$to", to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$city", (object?)city ?? DBNull.Value);

        var text = new StringBuilder();
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            text.AppendLine(CultureInfo.InvariantCulture, $"{reader.GetString(0)}: {reader.GetInt64(1)} pieces, {reader.GetDouble(2)} euros");
        }

        return text.Length == 0 ? "No sales were found." : text.ToString();
    }

    public void Dispose() => _connection.Dispose();
}
