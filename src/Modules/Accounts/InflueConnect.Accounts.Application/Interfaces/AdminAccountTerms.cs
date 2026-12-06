namespace InflueConnect.Accounts.Application.Interfaces;

public sealed record AdminAccountTerms(
    string AcceptedVersion, DateTimeOffset AcceptedAt, string CurrentVersion, bool UpToDate);
