using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace BackendApi;

/// <summary>The keys of the apps that may use this API. The program keeps only a hash of each key.</summary>
internal sealed class ApiKeys
{
    private readonly Dictionary<string, string> _clients = [];

    /// <summary>Reads keys such as "web=abc;mobile=def". Without a setting, it makes a new key for this run.</summary>
    public ApiKeys(string? setting)
    {
        if (string.IsNullOrWhiteSpace(setting))
        {
            string key = RandomNumberGenerator.GetHexString(32, lowercase: true);
            Console.WriteLine($"API key for this run (client \"demo\"): {key}");
            setting = $"demo={key}";
        }

        foreach (string item in setting.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string[] parts = item.Split('=', 2);
            if (parts.Length != 2 || parts[1].Length < 16)
            {
                throw new InvalidOperationException("Write CLIENT_KEYS as name=key;name=key. Each key needs at least 16 characters.");
            }

            _clients.Add(Hash(parts[1]), parts[0]);
        }
    }

    public string? FindClient(string key) => _clients.GetValueOrDefault(Hash(key));

    private static string Hash(string key) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
}

/// <summary>Finds out which app sends a request. ASP.NET Core calls this before each endpoint.</summary>
internal sealed class ApiKeyHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder, ApiKeys keys)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "ApiKey";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("X-Api-Key", out var key))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        if (keys.FindClient(key.ToString()) is not { } client)
        {
            return Task.FromResult(AuthenticateResult.Fail("This key is not known."));
        }

        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, client)], Scheme.Name));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(user, Scheme.Name)));
    }
}
