using Microsoft.Data.Sqlite;

namespace AgentNetCore.Data;

/// <summary>The SQLite database of the application: the factory, and everything the application must remember.</summary>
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
        CREATE TABLE IF NOT EXISTS products (id INTEGER PRIMARY KEY, name TEXT NOT NULL, price REAL NOT NULL,
            s INTEGER NOT NULL, m INTEGER NOT NULL, l INTEGER NOT NULL, xl INTEGER NOT NULL);
        CREATE TABLE IF NOT EXISTS materials (id INTEGER PRIMARY KEY, name TEXT NOT NULL UNIQUE, unit TEXT NOT NULL, received REAL NOT NULL, minimum REAL NOT NULL);
        CREATE TABLE IF NOT EXISTS recipes (product_id INTEGER NOT NULL REFERENCES products, material_id INTEGER NOT NULL REFERENCES materials,
            quantity REAL NOT NULL, wastage REAL NOT NULL, PRIMARY KEY (product_id, material_id));
        CREATE TABLE IF NOT EXISTS orders (id INTEGER PRIMARY KEY, customer TEXT NOT NULL, product_id INTEGER NOT NULL REFERENCES products,
            s INTEGER NOT NULL, m INTEGER NOT NULL, l INTEGER NOT NULL, xl INTEGER NOT NULL, deliver_by TEXT NOT NULL, status TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS issues (id INTEGER PRIMARY KEY, order_id INTEGER NOT NULL REFERENCES orders, material_id INTEGER NOT NULL REFERENCES materials,
            quantity REAL NOT NULL, issued_by TEXT NOT NULL, issued_at TEXT NOT NULL);

        -- The stock is not a number that somebody can overwrite. It always follows from what came in and what went out.
        CREATE VIEW IF NOT EXISTS material_stock AS
            SELECT id, name, unit, minimum, received - (SELECT coalesce(sum(quantity), 0) FROM issues WHERE material_id = materials.id) AS stock FROM materials;

        CREATE TABLE IF NOT EXISTS facts (user TEXT NOT NULL, fact TEXT NOT NULL, PRIMARY KEY (user, fact));
        CREATE TABLE IF NOT EXISTS audit (id INTEGER PRIMARY KEY, at TEXT NOT NULL, user TEXT NOT NULL, tool TEXT NOT NULL, arguments TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS conversations (id TEXT PRIMARY KEY, user TEXT NOT NULL, title TEXT NOT NULL, session TEXT NOT NULL,
            messages TEXT NOT NULL, pending TEXT NOT NULL, updated_at TEXT NOT NULL);
        """;

    // All companies, people and numbers are made up.
    private const string ExampleRows = """
        INSERT INTO products VALUES
            (1, 'Polo shirt navy', 14, 100, 150, 120, 40), (2, 'Polo shirt white', 14, 80, 120, 90, 60), (3, 'T-shirt white', 6.5, 300, 420, 380, 150),
            (4, 'T-shirt black', 6.5, 120, 200, 160, 90), (5, 'Hoodie grey', 26, 30, 45, 40, 0);
        INSERT INTO materials VALUES
            (1, 'Pique fabric navy', 'm', 500, 400), (2, 'Pique fabric white', 'm', 900, 400), (3, 'Jersey fabric white', 'm', 1500, 600),
            (4, 'Jersey fabric black', 'm', 700, 600), (5, 'Fleece fabric grey', 'm', 650, 300), (6, 'Collar set navy', 'sets', 600, 300),
            (7, 'Collar set white', 'sets', 900, 300), (8, 'Button', 'pieces', 2000, 3000), (9, 'Zipper', 'pieces', 300, 400),
            (10, 'Label set', 'sets', 6000, 2000), (11, 'Polybag', 'pieces', 7000, 2000);

        -- The quantity is for one piece in size M. A wastage of 0.05 means 5% more.
        INSERT INTO recipes VALUES
            (1, 1, 1.15, 0.05), (1, 6, 1, 0.02), (1, 8, 3, 0.03), (2, 2, 1.15, 0.05), (2, 7, 1, 0.02), (2, 8, 3, 0.03),
            (3, 3, 0.85, 0.05), (4, 4, 0.85, 0.05), (5, 5, 1.6, 0.06), (5, 9, 1, 0.02);
        INSERT INTO recipes SELECT id, 10, 1, 0.02 FROM products UNION ALL SELECT id, 11, 1, 0.02 FROM products;
        INSERT INTO orders VALUES
            (1001, 'Costa Clara', 1, 60, 100, 100, 40, '2027-01-22', 'in production'), (1002, 'Marlow and Pine', 5, 20, 30, 30, 10, '2027-02-05', 'in production'),
            (1003, 'Nordhaven Fashion', 1, 200, 400, 400, 200, '2027-02-12', 'planned'), (1004, 'Costa Clara', 3, 100, 200, 200, 100, '2026-12-11', 'delivered'),
            (1005, 'Atelier Juno', 4, 80, 160, 160, 80, '2027-01-29', 'in production');
        """;
}
