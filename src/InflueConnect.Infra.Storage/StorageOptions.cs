namespace InflueConnect.Infra.Storage;

public sealed class StorageOptions
{
    public const string Section = "Storage";

    public string Endpoint { get; set; } = "";
    public string PublicEndpoint { get; set; } = "";
    public string Bucket { get; set; } = "";
    public string Region { get; set; } = "";
    public string AccessKey { get; set; } = "";
    public string SecretKey { get; set; } = "";
}
