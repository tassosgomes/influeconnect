namespace InflueConnect.Accounts.Application.Interfaces;

public sealed record VerifiedGoogleIdentity(string Subject, string Email, string? Name);
