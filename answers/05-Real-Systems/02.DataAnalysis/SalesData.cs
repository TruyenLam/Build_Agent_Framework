using System.ComponentModel;
using System.Data.Common;
using System.Globalization;
using System.Text;
using DuckDB.NET.Data;

namespace DataAnalysis;

/// <summary>A DuckDB database that the agent can only read.</summary>
internal sealed class SalesData : IDisposable
{
    private const int MaximumRows = 50;

    private static readonly TimeSpan s_maximumTime = TimeSpan.FromSeconds(10);

    private readonly DuckDBConnection _connection;

    public SalesData(string file)
    {
        // The file is open only for reading.
        _connection = new DuckDBConnection($"DataSource={file};ACCESS_MODE=READ_ONLY");
        _connection.Open();

        // In DuckDB, a query can also read other files and web addresses. Close that door, set limits for the
        // computer, and lock the settings last. After that, no query can change them.
        Execute(_connection, """
            SET memory_limit = '1GB';
            SET threads = 4;
            SET enable_external_access = false;
            SET lock_configuration = true;
            """);
    }

    /// <summary>Reads the CSV files into a new database. Only our own code uses this connection.</summary>
    public static void Import(string sales, string weather, string file)
    {
        File.Delete(file);
        using var connection = new DuckDBConnection($"DataSource={file}");
        connection.Open();
        Execute(connection, $"CREATE TABLE sales AS SELECT * FROM read_csv('{sales.Replace("'", "''")}')");

        // New: a second table. Both tables have a city and a day, so a query can join them.
        Execute(connection, $"CREATE TABLE weather AS SELECT * FROM read_csv('{weather.Replace("'", "''")}')");
    }

    /// <summary>Asks DuckDB for a summary: the columns, their types, and the smallest and largest value of each.</summary>
    public string Describe() => $"""
        sales
        {Read("SELECT column_name, column_type, min, max, approx_unique FROM (SUMMARIZE sales)")}
        weather (one row for each day and city, day matches sales.sold_on)
        {Read("SELECT column_name, column_type, min, max, approx_unique FROM (SUMMARIZE weather)")}
        """;

    [Description("Run one SQL SELECT query on the sales data and get the rows as text.")]
    public string RunQuery([Description("The query, in the SQL of DuckDB.")] string sql)
    {
        Console.WriteLine($"[sql] {sql.ReplaceLineEndings(" ")}");
        try
        {
            return Read(sql);
        }
        catch (DbException error)
        {
            Console.WriteLine($"[sql] Refused: {error.Message.ReplaceLineEndings(" ")}");
            return $"The query failed: {error.Message}";
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("[sql] Stopped: too slow");
            return $"The query was stopped after {s_maximumTime.TotalSeconds} seconds. Use a simpler query.";
        }
    }

    public void Dispose() => _connection.Dispose();

    private static void Execute(DuckDBConnection connection, string sql)
    {
        using DuckDBCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private string Read(string sql)
    {
        using DuckDBCommand command = _connection.CreateCommand();
        command.CommandText = sql;

        // Stop a query that takes too long.
        using var timer = new Timer(_ => command.Cancel(), null, s_maximumTime, Timeout.InfiniteTimeSpan);
        using DuckDBDataReader reader = command.ExecuteReader();

        var text = new StringBuilder();
        text.AppendJoin(" | ", Enumerable.Range(0, reader.FieldCount).Select(reader.GetName)).AppendLine();
        for (int row = 0; reader.Read(); row++)
        {
            if (row == MaximumRows)
            {
                return text.Append($"(Only the first {MaximumRows} rows. Use a more precise query.)").ToString();
            }

            text.AppendJoin(" | ", Enumerable.Range(0, reader.FieldCount)
                .Select(column => Convert.ToString(reader.GetValue(column), CultureInfo.InvariantCulture))).AppendLine();
        }

        return text.ToString();
    }
}
