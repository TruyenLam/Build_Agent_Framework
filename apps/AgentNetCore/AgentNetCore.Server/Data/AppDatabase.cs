using Microsoft.Data.Sqlite;

namespace AgentNetCore.Data;

/// <summary>The SQLite database of the application: the shop, and everything the application must remember.</summary>
internal sealed class AppDatabase
{
    private readonly string _connection;

    public AppDatabase(string file)
    {
        _connection = new SqliteConnectionStringBuilder { DataSource = file, ForeignKeys = true }.ToString();
        Execute(Schema);
        if (Query("SELECT count(*) FROM products", row => row.GetInt32(0)).Single() == 0)
        {
            Execute(ExampleRows);
        }
    }

    /// <summary>Runs a command that we wrote ourselves, and returns the number of changed rows. Values are always parameters.</summary>
    public int Execute(string sql, params (string Name, object? Value)[] values)
    {
        using SqliteConnection connection = Open();
        using SqliteCommand command = CreateCommand(connection, sql, values);
        return command.ExecuteNonQuery();
    }

    /// <summary>Runs a query that we wrote ourselves, and turns each row into an object.</summary>
    public List<T> Query<T>(string sql, Func<SqliteDataReader, T> read, params (string Name, object? Value)[] values)
    {
        using SqliteConnection connection = Open();
        using SqliteCommand command = CreateCommand(connection, sql, values);
        using SqliteDataReader reader = command.ExecuteReader();
        var rows = new List<T>();
        while (reader.Read())
        {
            rows.Add(read(reader));
        }

        return rows;
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connection);
        connection.Open();
        return connection;
    }

    private static SqliteCommand CreateCommand(SqliteConnection connection, string sql, (string Name, object? Value)[] values)
    {
        SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        foreach ((string name, object? value) in values)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }

        return command;
    }

    private const string Schema = """
        CREATE TABLE IF NOT EXISTS products (id INTEGER PRIMARY KEY, name TEXT NOT NULL, category TEXT NOT NULL, price REAL NOT NULL, stock INTEGER NOT NULL);
        CREATE TABLE IF NOT EXISTS orders (id INTEGER PRIMARY KEY, customer TEXT NOT NULL, product_id INTEGER NOT NULL REFERENCES products,
            quantity INTEGER NOT NULL, days_ago INTEGER NOT NULL);
        CREATE TABLE IF NOT EXISTS refunds (order_id INTEGER PRIMARY KEY REFERENCES orders, amount REAL NOT NULL, refunded_by TEXT NOT NULL, refunded_at TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS facts (user TEXT NOT NULL, fact TEXT NOT NULL, PRIMARY KEY (user, fact));
        CREATE TABLE IF NOT EXISTS audit (id INTEGER PRIMARY KEY, at TEXT NOT NULL, user TEXT NOT NULL, tool TEXT NOT NULL, arguments TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS conversations (id TEXT PRIMARY KEY, user TEXT NOT NULL, title TEXT NOT NULL, session TEXT NOT NULL,
            messages TEXT NOT NULL, pending TEXT NOT NULL, updated_at TEXT NOT NULL);
        """;

    // All people and numbers are made up.
    private const string ExampleRows = """
        INSERT INTO products VALUES
            (1, 'Tent for two people', 'Tents', 120, 8), (2, 'Family tent', 'Tents', 310, 2), (3, 'Camping stove', 'Cooking', 45, 0),
            (4, 'Cooking set', 'Cooking', 35, 40), (5, 'Sleeping bag', 'Sleeping', 60, 25), (6, 'Sleeping mat', 'Sleeping', 25, 60);
        INSERT INTO orders VALUES
            (1001, 'Anna Berg', 5, 1, 10), (1002, 'Anna Berg', 3, 1, 90), (1003, 'Ben Kaya', 2, 1, 20),
            (1004, 'Chloe Martin', 1, 1, 4), (1005, 'David Novak', 6, 2, 31);
        """;
}
