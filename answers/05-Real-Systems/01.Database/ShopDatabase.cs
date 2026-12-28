using Microsoft.Data.Sqlite;

namespace DatabaseLesson;

/// <summary>Makes the example database. All names and numbers are made up.</summary>
internal static class ShopDatabase
{
    /// <summary>The model needs to know the tables before it can write a query.</summary>
    public const string Tables = """
        CREATE TABLE products  (id INTEGER PRIMARY KEY, name TEXT, category TEXT, price REAL, stock INTEGER);
        CREATE TABLE customers (id INTEGER PRIMARY KEY, name TEXT, city TEXT, email TEXT);
        CREATE TABLE orders    (id INTEGER PRIMARY KEY, customer_id INTEGER REFERENCES customers, product_id INTEGER REFERENCES products,
                                quantity INTEGER, ordered_on TEXT); -- date as yyyy-MM-dd
        """;

    private const string Rows = """
        INSERT INTO products VALUES
            (1, 'Tent for two people', 'Tents', 120, 8),
            (2, 'Family tent', 'Tents', 310, 2),
            (3, 'Camping stove', 'Cooking', 45, 0),
            (4, 'Gas bottle', 'Cooking', 9, 140),
            (5, 'Sleeping bag', 'Sleeping', 60, 25);
        INSERT INTO customers VALUES
            (1, 'Anna', 'Hamburg', 'anna@example.com'),
            (2, 'Ben', 'Berlin', 'ben@example.com'),
            (3, 'Chloe', 'Hamburg', 'chloe@example.com'),
            (4, 'David', 'Munich', 'david@example.com');
        INSERT INTO orders VALUES
            (1001, 1, 1, 1, '2025-11-20'),
            (1002, 1, 4, 6, '2026-03-02'),
            (1003, 2, 2, 1, '2026-04-18'),
            (1004, 3, 5, 4, '2026-05-06'),
            (1005, 4, 4, 10, '2026-06-11'),
            (1006, 3, 2, 1, '2026-07-01'),
            (1007, 2, 3, 1, '2026-08-23'),
            (1008, 4, 5, 2, '2026-10-30');
        """;

    public static void Create(string file)
    {
        File.Delete(file);
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = file, Pooling = false }.ToString());
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = $"{Tables}\n{Rows}";
        command.ExecuteNonQuery();
    }
}
