using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace ModelProxy;

/// <summary>The apps that may use the proxy, and how many tokens each one has used today.</summary>
internal sealed class Clients
{
    private readonly Dictionary<string, string> _names = [];

    private readonly ConcurrentDictionary<(string Client, DateOnly Day), long> _tokens = new();

    /// <summary>Reads keys such as "web=abc;mobile=def". Without a setting, it makes a new key for this run.</summary>
    public Clients(string? setting)
    {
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

    public long GetTokensToday(string client) => _tokens.GetValueOrDefault((client, Today));

    public void AddTokens(string client, long tokens) => _tokens.AddOrUpdate((client, Today), tokens, (_, before) => before + tokens);

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private static string Hash(string key) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
}
