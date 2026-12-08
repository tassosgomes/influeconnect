using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace InflueConnect.Infra.Storage;

public static class StorageExtensions
{
    public static IServiceCollection AddObjectStorage(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<StorageOptions>().Bind(configuration.GetSection(StorageOptions.Section))
            .Validate(options => IsEndpoint(options.Endpoint), "Storage:Endpoint must be a valid HTTP(S) origin.")
            .Validate(options => IsEndpoint(options.PublicEndpoint), "Storage:PublicEndpoint must be a valid HTTP(S) origin.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.Bucket), "Storage:Bucket is required.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.Region), "Storage:Region is required.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.AccessKey), "Storage:AccessKey is required.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.SecretKey), "Storage:SecretKey is required.")
            .ValidateOnStart();
        services.AddSingleton<S3ObjectStorage>();
        return services;
    }

    private static bool IsEndpoint(string value)
        => Uri.TryCreate(value, UriKind.Absolute, out var uri)
            && uri.Scheme is "https" or "http" && uri.Host.Length > 0 && uri.AbsolutePath == "/"
            && uri.UserInfo.Length == 0 && uri.Query.Length == 0 && uri.Fragment.Length == 0;
}
