using InflueConnect.Accounts.Application.Interfaces;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace InflueConnect.Accounts.Infra.Google.Validation;

public sealed class GoogleIdTokenVerifier(
    IConfigurationManager<OpenIdConnectConfiguration> configuration,
    IOptions<GoogleOptions> options) : IGoogleIdTokenVerifier
{
    private static readonly JsonWebTokenHandler Handler = new();

    public async Task<VerifiedGoogleIdentity?> VerifyAsync(string idToken, CancellationToken cancellationToken)
    {
        if (options.Value.ClientIds.Length == 0 || !Handler.CanReadToken(idToken))
        {
            return null;
        }

        var discovery = await configuration.GetConfigurationAsync(cancellationToken);
        var result = await Handler.ValidateTokenAsync(idToken, new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuers = ["https://accounts.google.com", "accounts.google.com"],
            ValidateAudience = true,
            ValidAudiences = options.Value.ClientIds,
            IgnoreTrailingSlashWhenValidatingAudience = false,
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            IssuerSigningKeys = discovery.SigningKeys,
            ValidateIssuerSigningKey = true,
            RequireSignedTokens = true,
            RequireExpirationTime = true,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        });

        if (!result.IsValid)
        {
            if (result.Exception is SecurityTokenSignatureKeyNotFoundException)
            {
                configuration.RequestRefresh();
            }

            return null;
        }

        var token = (JsonWebToken)result.SecurityToken;
        if (string.IsNullOrWhiteSpace(token.Subject) || token.Subject.Length > 255
            || token.Subject.Any(character => character is < ' ' or > '~')
            || !token.TryGetPayloadValue<string>("email", out var email) || string.IsNullOrWhiteSpace(email)
            || !token.TryGetPayloadValue<bool>("email_verified", out var verified) || !verified)
        {
            return null;
        }

        token.TryGetPayloadValue<string>("name", out var name);
        return new VerifiedGoogleIdentity(token.Subject, email, name);
    }
}
