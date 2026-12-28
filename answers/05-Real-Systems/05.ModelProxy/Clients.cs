using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;

namespace ModelProxy;

/// <summary>The apps that may use the proxy, and how many tokens each one has used today.</summary>
internal sealed class Clients
{
    private readonly Dictionary<string, string> _names = [];

    private readonly string _connection;

    /// <summary>Reads keys such as "web=abc;mobile=def". Without a setting, it makes a new key for this run.</summary>
    public Clients(string? setting, string file)
    {
        _connection = new SqliteConnectionStringBuilder { DataSource = file }.ToString();
        Run("CREATE TABLE IF NOT EXISTS usage (client TEXT, day TEXT, tokens INTEGER, PRIMARY KEY (client, day))");

        if (string.IsNullOrWhiteSpace(setting))
        {
            string key = RandomNumberGenerator.GetHexString(32, lowercase: true);
            Console.WriteLine($"Proxy key for this run (client \"demo\"): {key}");
            setting = $"demo={key}";
        }

        foreach (string item in setting.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string[] parts = item.Split('=', 2);
            if (parts.Length != 2 || parts[1].Length < 16)
            {
                throw new InvalidOperationException("Write CLIENT_KEYS as name=key;name=key. Each key needs at least 16 characters.");
            }

            _names.Add(Hash(parts[1]), parts[0]);
        }
    }

    /// <summary>Finds the app that belongs to the header "Authorization: Bearer key".</summary>
    public string? Find(string? authorization) =>
        authorization?.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) == true
            ? _names.GetValueOrDefault(Hash(authorization["Bearer ".Length..].Trim()))
            : null;

    public long GetTokensToday(string client) =>
        Run("SELECT tokens FROM usage WHERE client = $client AND day = $day", ("$client", client), ("$day", Today)) is long tokens ? tokens : 0;

    // One command adds the tokens inside the database. Two requests at the same moment cannot overwrite each other.
    public void AddTokens(string client, long tokens) => Run(
        "INSERT INTO usage VALUES ($client, $day, $tokens) ON CONFLICT (client, day) DO UPDATE SET tokens = tokens + excluded.tokens",
        ("$client", client), ("$day", Today), ("$tokens", tokens));

    private static string Today => DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private object? Run(string sql, params (string Name, object Value)[] values)
    {
        using var connection = new SqliteConnection(_connection);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        foreach ((string name, object value) in values)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return command.ExecuteScalar();
    }

    private static string Hash(string key) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
}
