using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using InflueConnect.Accounts.Application.Interfaces;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace InflueConnect.Accounts.Api.Authorization;

internal sealed class AccessTokenIssuer(IOptions<AccountsJwtOptions> options) : IAccessTokenIssuer
{
    public string Issue(Guid accountId, string role, DateTimeOffset expiresAt)
    {
        var jwt = options.Value;
        var token = new JwtSecurityToken(
            issuer: jwt.Issuer,
            audience: jwt.Audience,
            claims: [new Claim(JwtRegisteredClaimNames.Sub, accountId.ToString()), new Claim("role", role)],
            expires: expiresAt.UtcDateTime,
            signingCredentials: new SigningCredentials(jwt.SecurityKey(), SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
