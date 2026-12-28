using System.Globalization;
using Microsoft.Data.Sqlite;

namespace AgentCompany.Company;

/// <summary>The SQLite database of Heron Garments, a small clothing factory. All names and numbers are made up.</summary>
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
        DROP TABLE IF EXISTS customer_orders; DROP TABLE IF EXISTS deliveries; DROP TABLE IF EXISTS offers; DROP TABLE IF EXISTS recipes;
        DROP TABLE IF EXISTS materials; DROP TABLE IF EXISTS products; DROP TABLE IF EXISTS weeks; DROP TABLE IF EXISTS cash;

        -- s, m, l and xl are the finished pieces in stock.
        CREATE TABLE products (name TEXT PRIMARY KEY COLLATE NOCASE, price REAL, cutting_minutes REAL, sewing_minutes REAL, s INTEGER, m INTEGER, l INTEGER, xl INTEGER);
        CREATE TABLE materials (name TEXT PRIMARY KEY COLLATE NOCASE, unit TEXT, cost REAL, stock REAL, reserved REAL DEFAULT 0);
        -- quantity is for one piece in size M. A wastage of 0.05 means 5% more.
        CREATE TABLE recipes (product TEXT COLLATE NOCASE REFERENCES products, material TEXT COLLATE NOCASE REFERENCES materials, quantity REAL, wastage REAL);
        CREATE TABLE offers (material TEXT COLLATE NOCASE REFERENCES materials, supplier TEXT COLLATE NOCASE, price REAL, days INTEGER, minimum INTEGER);
        CREATE TABLE deliveries (material TEXT COLLATE NOCASE REFERENCES materials, quantity INTEGER, supplier TEXT, arrives TEXT);
        CREATE TABLE weeks (monday TEXT PRIMARY KEY, cutting_hours REAL, cutting_booked REAL, sewing_hours REAL, sewing_booked REAL);
        CREATE TABLE customer_orders (customer TEXT, product TEXT COLLATE NOCASE REFERENCES products, s INTEGER, m INTEGER, l INTEGER, xl INTEGER, price REAL, deliver_by TEXT);
        CREATE TABLE cash (balance REAL);

        CREATE TABLE tasks (id INTEGER PRIMARY KEY, question TEXT NOT NULL, answer TEXT NOT NULL DEFAULT '');
        CREATE TABLE messages (id INTEGER PRIMARY KEY, task INTEGER NOT NULL REFERENCES tasks, parent INTEGER, sender TEXT NOT NULL, receiver TEXT NOT NULL,
            question TEXT NOT NULL, answer TEXT, tools TEXT NOT NULL DEFAULT '');
        CREATE TABLE proposals (id INTEGER PRIMARY KEY, task INTEGER NOT NULL REFERENCES tasks, department TEXT NOT NULL, kind TEXT NOT NULL,
            description TEXT NOT NULL, item TEXT NOT NULL, quantity INTEGER NOT NULL, s INTEGER, m INTEGER, l INTEGER, xl INTEGER,
            partner TEXT, price REAL, date TEXT, status TEXT NOT NULL DEFAULT 'waiting', result TEXT);
        """;

    private const string Rows = """
        INSERT INTO products VALUES
            ('Polo shirt navy', 14, 3, 18, 100, 150, 120, 40), ('Polo shirt white', 14, 3, 18, 80, 120, 90, 60),
            ('T-shirt white', 6.5, 2, 8, 300, 420, 380, 150), ('T-shirt black', 6.5, 2, 8, 120, 200, 160, 90),
            ('Hoodie grey', 26, 5, 35, 30, 45, 40, 20);
        INSERT INTO materials (name, unit, cost, stock) VALUES
            ('Pique fabric navy', 'm', 4.2, 500), ('Pique fabric white', 'm', 4, 900), ('Jersey fabric white', 'm', 2.6, 1500), ('Jersey fabric black', 'm', 2.8, 700),
            ('Fleece fabric grey', 'm', 6.2, 650), ('Collar set navy', 'sets', 0.8, 600), ('Collar set white', 'sets', 0.8, 900), ('Button', 'pieces', 0.04, 2000),
            ('Zipper', 'pieces', 0.9, 300), ('Label set', 'sets', 0.15, 6000), ('Polybag', 'pieces', 0.08, 7000);
        INSERT INTO recipes VALUES
            ('Polo shirt navy', 'Pique fabric navy', 1.15, 0.05), ('Polo shirt navy', 'Collar set navy', 1, 0.02), ('Polo shirt navy', 'Button', 3, 0.03),
            ('Polo shirt white', 'Pique fabric white', 1.15, 0.05), ('Polo shirt white', 'Collar set white', 1, 0.02), ('Polo shirt white', 'Button', 3, 0.03),
            ('T-shirt white', 'Jersey fabric white', 0.85, 0.05), ('T-shirt black', 'Jersey fabric black', 0.85, 0.05),
            ('Hoodie grey', 'Fleece fabric grey', 1.6, 0.06), ('Hoodie grey', 'Zipper', 1, 0.02);
        INSERT INTO recipes SELECT name, 'Label set', 1, 0.02 FROM products UNION ALL SELECT name, 'Polybag', 1, 0.02 FROM products;
        INSERT INTO offers VALUES
            ('Pique fabric navy', 'Lakeside Weaving', 4.2, 25, 1000), ('Pique fabric navy', 'Swift Fabrics', 5.4, 9, 500),
            ('Pique fabric white', 'Lakeside Weaving', 4, 25, 1000), ('Jersey fabric white', 'Lakeside Weaving', 2.6, 21, 1000),
            ('Jersey fabric black', 'Lakeside Weaving', 2.8, 21, 1000), ('Jersey fabric black', 'Swift Fabrics', 3.5, 8, 500),
            ('Fleece fabric grey', 'Lakeside Weaving', 6.2, 28, 800), ('Fleece fabric grey', 'Swift Fabrics', 7.6, 10, 400),
            ('Collar set navy', 'Knitcorner', 0.8, 10, 500), ('Collar set white', 'Knitcorner', 0.8, 10, 500),
            ('Button', 'Trimhouse', 0.04, 7, 5000), ('Zipper', 'Trimhouse', 0.9, 14, 500), ('Label set', 'Trimhouse', 0.15, 7, 2000), ('Polybag', 'Trimhouse', 0.08, 5, 2000);
        INSERT INTO weeks VALUES
            ('2027-01-04', 80, 80, 400, 400), ('2027-01-11', 80, 70, 400, 380), ('2027-01-18', 80, 60, 400, 320), ('2027-01-25', 80, 76, 400, 300),
            ('2027-02-01', 80, 55, 400, 280), ('2027-02-08', 80, 50, 400, 260), ('2027-02-15', 80, 40, 400, 200), ('2027-02-22', 80, 30, 400, 150),
            ('2027-03-01', 80, 10, 400, 50), ('2027-03-08', 80, 0, 400, 0);
        INSERT INTO customer_orders VALUES
            ('Costa Clara', 'Polo shirt navy', 60, 100, 100, 40, 14, '2027-01-22'), ('Marlow and Pine', 'Hoodie grey', 20, 30, 30, 10, 26, '2027-02-05');
        INSERT INTO cash VALUES (30000);
        """;
}
