using Microsoft.AspNetCore.HttpOverrides;

namespace InflueConnect.Api.Extensions;

internal static class ForwardedHeadersExtensions
{
    public static IServiceCollection AddForwardedHeadersConfiguration(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ForwardedHeadersOptions>()
            .Configure(options =>
            {
                var trustedProxies = configuration.GetSection("Network:TrustedProxies");
                var cidrs = trustedProxies.Value is { } value
                    ? value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                    : trustedProxies.Get<string[]>() ?? [];

                options.KnownProxies.Clear();
                options.KnownIPNetworks.Clear();
                foreach (var cidr in cidrs)
                {
                    options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(cidr));
                }

                // The middleware treats empty trust lists as unrestricted when forwarding is enabled.
                options.ForwardedHeaders = cidrs.Length == 0 ? ForwardedHeaders.None : ForwardedHeaders.XForwardedFor;
                options.ForwardLimit = 1;
            })
            .ValidateOnStart();

        return services;
    }
}
