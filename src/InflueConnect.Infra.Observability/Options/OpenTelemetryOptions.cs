namespace InflueConnect.Infra.Observability.Options;

public sealed class OpenTelemetryOptions
{
    public const string SectionName = "OpenTelemetry";

    public string ServiceName { get; init; } = string.Empty;
}
