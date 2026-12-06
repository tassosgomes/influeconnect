namespace InflueConnect.Accounts.Application.UseCases.Accounts.VerifyMfa;

public sealed record VerifyMfaInput(string? ChallengeToken, string? Code);
