using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Infra.Http.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace InflueConnect.Accounts.Api.Authorization;

internal sealed class AccessTokenIssuer(IOptions<AccountsJwtOptions> options) : IAccessTokenIssuer
{
    public string Issue(Guid accountId, string role, DateTimeOffset expiresAt, Guid? sessionVersion)
    {
        var jwt = options.Value;
        var claims = new List<Claim> { new(JwtRegisteredClaimNames.Sub, accountId.ToString()), new("role", role) };
        if (sessionVersion is { } version)
        {
            claims.Add(new Claim(AccountSubject.SessionVersionClaim, version.ToString()));
        }

        var token = new JwtSecurityToken(
            issuer: jwt.Issuer,
            audience: jwt.Audience,
            claims: claims,
            expires: expiresAt.UtcDateTime,
            signingCredentials: new SigningCredentials(jwt.SecurityKey(), SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
