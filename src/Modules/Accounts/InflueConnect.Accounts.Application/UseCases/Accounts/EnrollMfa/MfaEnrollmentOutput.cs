namespace InflueConnect.Accounts.Application.UseCases.Accounts.EnrollMfa;

public sealed record MfaEnrollmentOutput(string OtpauthUri, string Secret);
