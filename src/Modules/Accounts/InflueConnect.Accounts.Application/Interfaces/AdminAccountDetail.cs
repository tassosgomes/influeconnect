namespace InflueConnect.Accounts.Application.Interfaces;

public sealed record AdminAccountDetail(
    Guid Id, string Role, string Name, string Email, string Status, bool EmailConfirmed,
    IReadOnlyList<string> LoginMethods, DateTimeOffset CreatedAt, AdminAccountTerms Terms,
    IReadOnlyList<AdminActionEntry> AdminActions)
    : AdminAccountSummary(Id, Role, Name, Email, Status, EmailConfirmed, LoginMethods, CreatedAt);
