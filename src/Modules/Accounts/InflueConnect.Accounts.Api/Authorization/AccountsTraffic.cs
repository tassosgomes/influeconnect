using Microsoft.AspNetCore.Http;

namespace InflueConnect.Accounts.Api.Authorization;

public static class AccountsTraffic
{
    public const string PublicIpPolicy = "accounts-public-ip";
    public const string UnknownOrigin = "unknown";

    /// <summary>The origin after forwarded headers were applied; one rule for the request limiter and the lockout.</summary>
    public static string OriginOf(ConnectionInfo connection)
        => connection.RemoteIpAddress?.MapToIPv6().ToString() ?? UnknownOrigin;
}
