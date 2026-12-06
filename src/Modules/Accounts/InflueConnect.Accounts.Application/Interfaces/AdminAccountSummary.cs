namespace InflueConnect.Accounts.Application.Interfaces;

public record AdminAccountSummary(
    Guid Id, string Role, string Name, string Email, string Status, bool EmailConfirmed,
    IReadOnlyList<string> LoginMethods, DateTimeOffset CreatedAt);
