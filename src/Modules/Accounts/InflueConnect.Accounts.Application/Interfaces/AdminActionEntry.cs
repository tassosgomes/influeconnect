namespace InflueConnect.Accounts.Application.Interfaces;

public sealed record AdminActionEntry(string Action, string Reason, Guid PerformedBy, DateTimeOffset PerformedAt);
