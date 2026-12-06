using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Application.UseCases.Accounts.Login;
using InflueConnect.Accounts.Domain.Entities;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.Common;

public sealed class LoginIssuer(
    IPasswordCredentials credentials,
    IRefreshTokens refreshTokens,
    IMfaChallenges challenges,
    IMfaAttempts mfaAttempts,
    SessionIssuer sessions,
    TimeProvider clock)
{
    public Error? GetMfaBlock(Account account)
        => account.Role == "admin" && mfaAttempts.GetBlock(account.Id) is { } remaining
            ? SessionErrors.Blocked(remaining)
            : null;

    public Task<LoginOutput> IssueAsync(Account account, CancellationToken cancellationToken)
        => account.Role == "admin"
            ? IssueChallengeAsync(account.Id, cancellationToken)
            : Task.FromResult(new LoginOutput("session", IssueSession(account), null));

    private async Task<LoginOutput> IssueChallengeAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var secret = "mfa_" + OpaqueTokenSecret.Create();
        var now = clock.GetUtcNow();
        var challenge = MfaChallenge.Issue(accountId, OpaqueTokenSecret.Hash(secret), now);
        var enrollmentRequired = !await credentials.HasTwoFactorAsync(accountId, cancellationToken);
        await challenges.InvalidateAccountAsync(accountId, now, cancellationToken);
        challenges.Add(challenge);
        return new LoginOutput("mfaChallenge", null, new(secret, enrollmentRequired, challenge.ExpiresAt));
    }

    public SessionOutput IssueSession(Account account)
    {
        var secret = "rt_" + OpaqueTokenSecret.Create();
        var refreshToken = RefreshToken.Issue(account.Id, OpaqueTokenSecret.Hash(secret), clock.GetUtcNow());
        refreshTokens.Add(refreshToken);
        return sessions.Issue(account, refreshToken, secret);
    }
}
