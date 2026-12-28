using System.Security.Claims;

namespace AgentNetCore.Security;

/// <summary>The person, or the other app, that sends a request.</summary>
internal sealed record User(string Name, bool IsManager)
{
    private const string ManagerRole = "manager";

    /// <summary>The people of the demo. A real application gets them from its sign-in service.</summary>
    public static readonly User[] Demo = [new("Mia", IsManager: false), new("Noah", IsManager: true)];

    public static User From(ClaimsPrincipal principal) => new(principal.Identity!.Name!, principal.IsInRole(ManagerRole));

    public ClaimsPrincipal ToPrincipal(string scheme)
    {
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, Name)], scheme);
        if (IsManager)
        {
            identity.AddClaim(new Claim(ClaimTypes.Role, ManagerRole));
        }

        return new ClaimsPrincipal(identity);
    }
}
