using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Infra.Google.Validation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace InflueConnect.Accounts.Api.Extensions;

internal static class AccountsGoogleExtensions
{
    public static IServiceCollection AddAccountsGoogle(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<GoogleOptions>()
            .Configure(options =>
            {
                var clientIds = configuration.GetSection("Google:ClientIds");
                options.ClientIds = clientIds.Value is { } value
                    ? value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                    : clientIds.Get<string[]>() ?? [];
            })
            .Validate(options => options.ClientIds.All(clientId => !string.IsNullOrWhiteSpace(clientId)),
                "Google client IDs must not be blank.")
            .ValidateOnStart();

        services.AddHttpClient(GoogleDocumentRetriever.ClientName)
            .AddStandardResilienceHandler(options =>
            {
                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(5);
                options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(20);
                options.Retry.MaxRetryAttempts = 3;
                options.Retry.DisableForUnsafeHttpMethods();
            });

        services.AddSingleton<IConfigurationManager<OpenIdConnectConfiguration>>(provider =>
            new ConfigurationManager<OpenIdConnectConfiguration>(
                "https://accounts.google.com/.well-known/openid-configuration",
                new OpenIdConnectConfigurationRetriever(),
                new GoogleDocumentRetriever(provider.GetRequiredService<IHttpClientFactory>())));
        services.AddSingleton<IGoogleIdTokenVerifier, GoogleIdTokenVerifier>();
        return services;
    }
}
