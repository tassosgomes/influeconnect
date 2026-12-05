namespace InflueConnect.Infra.Persistence.Outbox;

public sealed class OutboxOptions
{
    public const string SectionName = "Outbox";

    public int PollingIntervalSeconds { get; set; } = 2;
    public int BatchSize { get; set; } = 50;
    public int MaxAttempts { get; set; } = 10;
    public int RetentionDays { get; set; } = 7;
    public int StaleWarningMinutes { get; set; } = 5;
}
