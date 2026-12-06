namespace InflueConnect.Accounts.Application.UseCases.Accounts.GetCurrentAccount;

public sealed record CurrentTermsStatus(
    string AcceptedVersion, DateTimeOffset AcceptedAt, string CurrentVersion, bool UpToDate);
