namespace InflueConnect.Accounts.Application.UseCases.Accounts.RegisterAccount;

public sealed record RegisterAccountInput(
    string? Role,
    string? Name,
    string? Email,
    string? Password,
    bool? IsAdult,
    string? AcceptedTermsVersion);
