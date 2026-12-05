namespace InflueConnect.Infra.Persistence.Outbox;

public sealed record OutboxHealthSnapshot(
    string ModuleName,
    int ExhaustedCount,
    int StalePendingCount);
