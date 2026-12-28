using System.Globalization;
using Microsoft.Data.Sqlite;

namespace AgentCompany.Company;

/// <summary>The SQLite database of a small bicycle factory. All names and numbers are made up.</summary>
internal sealed class CompanyDatabase
{
    /// <summary>The simulation always starts on this Monday, so everybody gets the same results.</summary>
    public static readonly DateOnly Today = new(2027, 1, 4);

    private readonly string _connection;

    public CompanyDatabase(string file)
    {
        _connection = new SqliteConnectionStringBuilder { DataSource = file, ForeignKeys = true }.ToString();
        if (Query("SELECT count(*) FROM sqlite_master", row => row.GetInt32(0)).Single() == 0)
        {
            StartAgain();
        }
    }

    /// <summary>Deletes everything and puts the first rows back.</summary>
    public void StartAgain() => Execute(Tables + "\n" + Rows);

    /// <summary>Runs commands that we wrote ourselves. Either all of them work, or nothing changes.</summary>
    public int Execute(string sql, params (string Name, object? Value)[] values)
    {
        using SqliteConnection connection = Open();
        using SqliteTransaction transaction = connection.BeginTransaction();
        using SqliteCommand command = CreateCommand(connection, sql, values);
        command.Transaction = transaction;
        int changed = command.ExecuteNonQuery();
        transaction.Commit();
        return changed;
    }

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

    /// <summary>Runs a query and gives the rows to an agent as text, with the names of the columns first.</summary>
    public string Read(string sql, params (string Name, object? Value)[] values)
    {
        string header = "";
        List<string> rows = Query(sql, row =>
        {
            header = string.Join(" | ", Enumerable.Range(0, row.FieldCount).Select(row.GetName));
            return string.Join(" | ", Enumerable.Range(0, row.FieldCount).Select(i => Convert.ToString(row.GetValue(i), CultureInfo.InvariantCulture)));
        }, values);
        return rows.Count == 0 ? "No rows." : $"{header}\n{string.Join("\n", rows)}";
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

    private const string Tables = """
        DROP TABLE IF EXISTS proposals; DROP TABLE IF EXISTS messages; DROP TABLE IF EXISTS tasks;
        DROP TABLE IF EXISTS sales_orders; DROP TABLE IF EXISTS deliveries; DROP TABLE IF EXISTS offers; DROP TABLE IF EXISTS recipes;
        DROP TABLE IF EXISTS parts; DROP TABLE IF EXISTS products; DROP TABLE IF EXISTS weeks; DROP TABLE IF EXISTS cash;

        CREATE TABLE products (name TEXT PRIMARY KEY COLLATE NOCASE, price REAL, hours REAL, stock INTEGER);
        CREATE TABLE parts (name TEXT PRIMARY KEY COLLATE NOCASE, cost REAL, stock INTEGER, reserved INTEGER DEFAULT 0);
        CREATE TABLE recipes (product TEXT COLLATE NOCASE REFERENCES products, part TEXT COLLATE NOCASE REFERENCES parts, quantity INTEGER);
        CREATE TABLE offers (part TEXT REFERENCES parts, supplier TEXT COLLATE NOCASE, price REAL, days INTEGER, minimum INTEGER);
        CREATE TABLE deliveries (part TEXT REFERENCES parts, quantity INTEGER, supplier TEXT, arrives TEXT);
        CREATE TABLE weeks (monday TEXT PRIMARY KEY, hours REAL, booked REAL);
        CREATE TABLE sales_orders (customer TEXT, product TEXT REFERENCES products, quantity INTEGER, price REAL, deliver_by TEXT);
        CREATE TABLE cash (balance REAL);

        CREATE TABLE tasks (id INTEGER PRIMARY KEY, question TEXT NOT NULL, answer TEXT NOT NULL DEFAULT '');
        CREATE TABLE messages (id INTEGER PRIMARY KEY, task INTEGER NOT NULL REFERENCES tasks, parent INTEGER, sender TEXT NOT NULL, receiver TEXT NOT NULL,
            question TEXT NOT NULL, answer TEXT, tools TEXT NOT NULL DEFAULT '');
        CREATE TABLE proposals (id INTEGER PRIMARY KEY, task INTEGER NOT NULL REFERENCES tasks, department TEXT NOT NULL, kind TEXT NOT NULL,
            description TEXT NOT NULL, item TEXT NOT NULL, quantity INTEGER NOT NULL, partner TEXT, price REAL, date TEXT,
            status TEXT NOT NULL DEFAULT 'waiting', result TEXT);
        """;

    private const string Rows = """
        INSERT INTO products VALUES ('City bike', 690, 4, 12), ('Cargo bike', 2400, 10, 3), ('Kids bike', 290, 2, 40);
        INSERT INTO parts (name, cost, stock) VALUES ('Frame', 110, 60), ('Cargo frame', 520, 8), ('Small frame', 45, 90),
            ('Wheel', 35, 150), ('Brake set', 28, 70), ('Battery', 380, 6), ('Small parts kit', 30, 200);
        INSERT INTO recipes VALUES
            ('City bike', 'Frame', 1), ('City bike', 'Wheel', 2), ('City bike', 'Brake set', 1), ('City bike', 'Small parts kit', 1),
            ('Cargo bike', 'Cargo frame', 1), ('Cargo bike', 'Wheel', 2), ('Cargo bike', 'Brake set', 1), ('Cargo bike', 'Battery', 1), ('Cargo bike', 'Small parts kit', 1),
            ('Kids bike', 'Small frame', 1), ('Kids bike', 'Wheel', 2), ('Kids bike', 'Small parts kit', 1);
        INSERT INTO offers VALUES
            ('Frame', 'Nordrahmen', 110, 21, 20), ('Frame', 'QuickFrame', 135, 7, 10), ('Cargo frame', 'Nordrahmen', 520, 28, 5),
            ('Small frame', 'Nordrahmen', 45, 21, 20), ('Wheel', 'Radwerk', 35, 10, 50), ('Brake set', 'Bremsa', 28, 7, 20),
            ('Battery', 'Voltara', 380, 35, 10), ('Battery', 'PowerCell', 440, 12, 5), ('Small parts kit', 'Radwerk', 30, 5, 50);
        INSERT INTO weeks VALUES
            ('2027-01-04', 160, 160), ('2027-01-11', 160, 150), ('2027-01-18', 160, 120), ('2027-01-25', 160, 90), ('2027-02-01', 160, 60),
            ('2027-02-08', 160, 40), ('2027-02-15', 160, 40), ('2027-02-22', 160, 20), ('2027-03-01', 160, 0), ('2027-03-08', 160, 0);
        INSERT INTO sales_orders VALUES ('Velo Markt', 'City bike', 10, 690, '2027-01-22'), ('Stadt Lindau', 'Cargo bike', 2, 2400, '2027-02-05');
        INSERT INTO cash VALUES (48000);
        """;
}
