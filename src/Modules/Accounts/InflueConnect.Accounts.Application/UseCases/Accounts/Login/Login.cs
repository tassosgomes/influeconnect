using FluentValidation;
using InflueConnect.Accounts.Application.Common;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Domain.Entities;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Domain.SeedWork;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.Login;

public sealed class Login(
    IValidator<LoginInput> validator,
    IAccountRepository accounts,
    IPasswordCredentials credentials,
    IAccountTransactions transactions,
    ILoginAttempts attempts,
    IRefreshTokens refreshTokens,
    IMfaChallenges challenges,
    IAccountsUnitOfWork unitOfWork,
    SessionIssuer sessions,
    TimeProvider clock) : ILogin
{
    public async Task<Result<LoginOutput>> ExecuteAsync(LoginInput input, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(input, cancellationToken);
        var email = Account.NormalizeEmail(input.Email!);
        if (attempts.GetBlock(email) is { } block)
        {
            return Result<LoginOutput>.Failure(SessionErrors.Blocked(block));
        }

        var account = await accounts.FindByEmailAsync(email, cancellationToken);
        // Keep the password check and session creation ordered with a password reset.
        await using var transaction = account is null
            ? null
            : await transactions.LockAccountAsync(account.Id, cancellationToken);
        var passwordMatches = await credentials.VerifyPasswordAsync(account?.Id, input.Password!, cancellationToken);
        if (attempts.Complete(email, passwordMatches) is { } concurrentBlock)
        {
            return Result<LoginOutput>.Failure(SessionErrors.Blocked(concurrentBlock));
        }

        if (!passwordMatches || account is null)
        {
            return Result<LoginOutput>.Failure(SessionErrors.InvalidCredentials);
        }

        if (account.Status == "suspended")
        {
            return Result<LoginOutput>.Failure(SessionErrors.Suspended);
        }

        var output = account.Role == "admin"
            ? await IssueChallengeAsync(account.Id, cancellationToken)
            : IssueSession(account);
        await unitOfWork.CommitAsync(cancellationToken);
        await transaction!.CommitAsync(CancellationToken.None);
        AccountsTelemetry.Logins.Add(1);
        return Result<LoginOutput>.Success(output);
    }

    private async Task<LoginOutput> IssueChallengeAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var secret = "mfa_" + OpaqueTokenSecret.Create();
        var challenge = MfaChallenge.Issue(accountId, OpaqueTokenSecret.Hash(secret), clock.GetUtcNow());
        var enrollmentRequired = !await credentials.HasTwoFactorAsync(accountId, cancellationToken);
        challenges.Add(challenge);
        return new LoginOutput("mfaChallenge", null, new(secret, enrollmentRequired, challenge.ExpiresAt));
    }

    private LoginOutput IssueSession(Account account)
    {
        var secret = "rt_" + OpaqueTokenSecret.Create();
        var refreshToken = RefreshToken.Issue(account.Id, OpaqueTokenSecret.Hash(secret), clock.GetUtcNow());
        refreshTokens.Add(refreshToken);
        return new LoginOutput("session", sessions.Issue(account, refreshToken, secret), null);
    }
}
