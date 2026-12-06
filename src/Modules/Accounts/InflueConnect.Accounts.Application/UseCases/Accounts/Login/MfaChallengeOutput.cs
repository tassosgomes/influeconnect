namespace InflueConnect.Accounts.Application.UseCases.Accounts.Login;

public sealed record MfaChallengeOutput(string ChallengeToken, bool EnrollmentRequired, DateTimeOffset ExpiresAt);
