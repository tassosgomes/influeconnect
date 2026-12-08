using System.Security.Claims;

namespace InflueConnect.Infra.Http.Authorization;

public static class AccountSubject
{
    public const string SessionVersionClaim = "session_version";

    public static bool TryRead(ClaimsPrincipal? principal, out Guid accountId)
        => Guid.TryParse(principal?.FindFirstValue("sub"), out accountId) && accountId != Guid.Empty;

    public static Guid Read(ClaimsPrincipal principal)
        => TryRead(principal, out var accountId) ? accountId : Guid.Empty;

    public static Guid? ReadSessionVersion(ClaimsPrincipal principal)
        => Guid.TryParse(principal.FindFirstValue(SessionVersionClaim), out var version) ? version : null;
}
