using System.Text;
using InflueConnect.Accounts.Api.Authorization;
using InflueConnect.Infra.Http.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace InflueConnect.Accounts.Api.Extensions;

public static class AccountsJwtExtensions
{
    public static IServiceCollection AddAccountsJwt(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<AccountsJwtOptions>()
            .Bind(configuration.GetSection(AccountsJwtOptions.Section))
            .Validate(options => !string.IsNullOrWhiteSpace(options.SigningKey)
                && Encoding.UTF8.GetByteCount(options.SigningKey) >= 32, "Auth:Jwt:SigningKey must contain at least 32 bytes.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.Issuer) && !string.IsNullOrWhiteSpace(options.Audience),
                "Auth:Jwt:Issuer and Auth:Jwt:Audience must be set.")
            .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<AccountsJwtOptions>, TimeProvider>((bearer, settings, clock) =>
            {
                var jwt = settings.Value;
                bearer.MapInboundClaims = false;
                bearer.IncludeErrorDetails = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = jwt.SecurityKey(),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ClockSkew = TimeSpan.Zero,
                    LifetimeValidator = (notBefore, expires, _, _) =>
                    {
                        var now = clock.GetUtcNow().UtcDateTime;
                        return expires > now && (notBefore is null || notBefore <= now);
                    },
                    RoleClaimType = "role",
                    NameClaimType = "sub"
                };
                bearer.Events = new JwtBearerEvents
                {
                    OnTokenValidated = context =>
                    {
                        if (!AccountSubject.TryRead(context.Principal, out _))
                        {
                            context.Fail("The subject is not a valid account identifier.");
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        return services;
    }
}
