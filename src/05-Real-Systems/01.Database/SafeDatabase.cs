using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using Microsoft.Data.Sqlite;
using SQLitePCL;

namespace DatabaseLesson;

/// <summary>Runs the queries that the model writes. The model can make mistakes, so all limits are here in code.</summary>
internal sealed class SafeDatabase : IDisposable
{
    private const int MaximumRows = 50;

    private static readonly TimeSpan s_maximumTime = TimeSpan.FromSeconds(2);

    private readonly SqliteConnection _connection;

    private readonly Stopwatch _clock = new();

    public SafeDatabase(string file)
    {
        // Limit 1: SQLite opens the file only for reading.
        _connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = file,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false,
        }.ToString());
        _connection.Open();

        // Limit 2: SQLite asks this method about each part of a query before it runs the query.
        raw.sqlite3_set_authorizer(_connection.Handle, (_, action, table, column, _, _) => IsAllowed(action, table, column) ? raw.SQLITE_OK : raw.SQLITE_DENY, null);

        // Limit 3: SQLite calls this method after each 10,000 small steps. Any value except 0 stops the query.
        raw.sqlite3_progress_handler(_connection.Handle, 10_000, _ => _clock.Elapsed > s_maximumTime ? 1 : 0, null);
    }

    [Description("Run one SQL SELECT query on the shop database and get the rows as text.")]
    public string RunQuery([Description("The query, in the SQL of SQLite.")] string sql)
    {
        Console.WriteLine($"[sql] {sql.ReplaceLineEndings(" ")}");
        _clock.Restart();
        try
        {
            using SqliteCommand command = _connection.CreateCommand();
            command.CommandText = sql;
            using SqliteDataReader reader = command.ExecuteReader();
            return Format(reader);
        }
        catch (SqliteException error)
        {
            // The model reads this text. It can often repair its own query.
            Console.WriteLine($"[sql] Refused: {error.Message}");
            return $"The query failed: {error.Message}";
        }
    }

    public void Dispose() => _connection.Dispose();

    // Only reading is allowed, and nobody may read the email addresses. Everything that is not on this list is refused.
    private static bool IsAllowed(int action, string? table, string? column) => action switch
    {
        raw.SQLITE_SELECT or raw.SQLITE_FUNCTION or raw.SQLITE_RECURSIVE => true,
        raw.SQLITE_READ => !(table == "customers" && column == "email"),
        _ => false,
    };

    private static string Format(SqliteDataReader reader)
    {
        var text = new StringBuilder();
        text.AppendJoin(" | ", Enumerable.Range(0, reader.FieldCount).Select(reader.GetName)).AppendLine();

        // Limit 4: a long result costs money and hides the important part.
        for (int row = 0; reader.Read(); row++)
        {
            if (row == MaximumRows)
            {
                return text.Append($"(Only the first {MaximumRows} rows. Use a more precise query.)").ToString();
            }

            text.AppendJoin(" | ", Enumerable.Range(0, reader.FieldCount).Select(column => Convert.ToString(reader.GetValue(column), CultureInfo.InvariantCulture))).AppendLine();
        }

        return text.ToString();
    }
}
