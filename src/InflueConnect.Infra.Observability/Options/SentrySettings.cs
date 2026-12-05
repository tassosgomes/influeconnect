namespace InflueConnect.Infra.Observability.Options;

public sealed class SentrySettings
{
    public const string SectionName = "Sentry";

    public string Dsn { get; init; } = string.Empty;
    public double TracesSampleRate { get; init; } = 0.1;
}
