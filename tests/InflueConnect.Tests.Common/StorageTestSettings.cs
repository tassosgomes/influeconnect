using Microsoft.AspNetCore.Hosting;

namespace InflueConnect.Tests.Common;

public static class StorageTestSettings
{
    public const string Bucket = "influeconnect-test-files";
    public const string Region = "us-east-1";
    public const string AccessKey = "influeconnect-test";
    public const string SecretKey = "test-only-storage-secret";

    public static void UseTestStorage(this IWebHostBuilder builder, string endpoint = "http://127.0.0.1:9000")
    {
        builder.UseSetting("Storage:Endpoint", endpoint);
        builder.UseSetting("Storage:PublicEndpoint", endpoint);
        builder.UseSetting("Storage:Bucket", Bucket);
        builder.UseSetting("Storage:Region", Region);
        builder.UseSetting("Storage:AccessKey", AccessKey);
        builder.UseSetting("Storage:SecretKey", SecretKey);
    }
}
