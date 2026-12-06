using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Domain.Entities;

namespace InflueConnect.Accounts.Application.Common;

public sealed class SessionIssuer(IAccessTokenIssuer accessTokenIssuer, TimeProvider clock)
{
    public SessionOutput Issue(Account account, RefreshToken refreshToken, string secret)
    {
        var expiresAt = DateTimeOffset.FromUnixTimeSeconds(clock.GetUtcNow().AddMinutes(15).ToUnixTimeSeconds());
        return new SessionOutput(
            accessTokenIssuer.Issue(account.Id, account.Role, expiresAt, account.SessionVersion),
            expiresAt, secret, refreshToken.ExpiresAt);
    }
}
