using FluentValidation;
using InflueConnect.Accounts.Application.Common;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Domain.SeedWork;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.VerifyMfa;

public sealed class VerifyMfa(
    IValidator<VerifyMfaInput> validator,
    IAccountRepository accounts,
    IMfaChallenges challenges,
    IMfaAttempts attempts,
    IAccountTransactions transactions,
    IPasswordCredentials credentials,
    IAuthenticatorCredentials authenticator,
    IAccountsUnitOfWork unitOfWork,
    LoginIssuer issuer,
    TimeProvider clock) : IVerifyMfa
{
    public async Task<Result<SessionOutput>> ExecuteAsync(VerifyMfaInput input, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(input, cancellationToken);
        var hash = OpaqueTokenSecret.Hash(input.ChallengeToken!);
        var accountId = await challenges.FindAccountIdAsync(hash, cancellationToken);
        if (accountId is not { } id)
        {
            return Reject(MfaErrors.InvalidChallenge, "blocked");
        }

        await using var transaction = await transactions.LockAccountAsync(id, cancellationToken);
        var challenge = await challenges.FindAsync(hash, cancellationToken);
        var account = await accounts.GetAsync(id, cancellationToken);
        var now = clock.GetUtcNow();
        if (challenge is null || !challenge.IsUsable(now) || account is not { Role: "admin", Status: "active" })
        {
            return Reject(MfaErrors.InvalidChallenge, "blocked");
        }

        if (attempts.GetBlock(id) is { } block)
        {
            return Reject(SessionErrors.Blocked(block), "blocked");
        }

        var enabled = await credentials.HasTwoFactorAsync(id, cancellationToken);
        var codeMatches = (enabled || challenge.EnrollmentStarted)
            && await authenticator.VerifyCodeAsync(id, input.Code!, cancellationToken);
        if (!codeMatches)
        {
            attempts.RecordFailure(id);
            challenge.RecordFailure();
            await CommitAsync(transaction, cancellationToken);
            return challenge.IsUsable(now)
                ? Reject(MfaErrors.InvalidCode, "failure")
                : Reject(MfaErrors.InvalidChallenge, "blocked");
        }

        if (!enabled && !await authenticator.TryEnableAsync(id, cancellationToken))
        {
            return Reject(MfaErrors.InvalidChallenge, "blocked");
        }

        challenge.Consume(now);
        var session = issuer.IssueSession(account);
        await CommitAsync(transaction, cancellationToken);
        attempts.Clear(id);
        AccountsTelemetry.RecordLogin("success");
        return Result<SessionOutput>.Success(session);
    }

    private async Task CommitAsync(IAccountTransaction transaction, CancellationToken cancellationToken)
    {
        await unitOfWork.CommitAsync(cancellationToken);
        await transaction.CommitAsync(CancellationToken.None);
    }

    private static Result<SessionOutput> Reject(Error error, string outcome)
    {
        AccountsTelemetry.RecordLogin(outcome);
        return Result<SessionOutput>.Failure(error);
    }
}
