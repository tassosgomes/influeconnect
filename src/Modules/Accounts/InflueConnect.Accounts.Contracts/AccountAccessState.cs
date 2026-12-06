namespace InflueConnect.Accounts.Contracts;

public sealed record AccountAccessState(
    string Role, string Status, bool EmailConfirmed, bool TermsUpToDate, Guid? SessionVersion = null);
