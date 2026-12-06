using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace InflueConnect.Accounts.Api.Authorization;

internal sealed class AccountsJwtOptions
{
    public const string Section = "Auth:Jwt";
    public string SigningKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = "InflueConnect";
    public string Audience { get; set; } = "InflueConnect.Clients";

    public SymmetricSecurityKey SecurityKey() => new(Encoding.UTF8.GetBytes(SigningKey));
}
