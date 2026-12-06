namespace InflueConnect.Accounts.Infra.Email.Options;

public sealed class EmailOptions
{
    public string Mode { get; init; } = "file";
    public string From { get; init; } = "InflueConnect <dev@influeconnect.test>";
    public string OutboxPath { get; init; } = ".mail-outbox";
    public string? ResendApiKey { get; init; }
}
