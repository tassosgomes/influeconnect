namespace InflueConnect.Accounts.Contracts;

public sealed record AccountAccessState(
    string Role, string Status, bool EmailConfirmed, bool TermsUpToDate, Guid? SessionVersion = null)
{
    public const string EmailNotConfirmedCode = "ACCOUNTS_EMAIL_NOT_CONFIRMED";
}
