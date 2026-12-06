using FluentValidation;
using InflueConnect.Accounts.Application.Common;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Domain.Entities;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Domain.SeedWork;
using InflueConnect.Accounts.Domain.ValueObjects;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.ResetPassword;

public sealed class ResetPassword(
    IValidator<ResetPasswordInput> validator,
    IAccountRepository accounts,
    IOneTimeTokens tokens,
    IAccountTransactions transactions,
    IPasswordCredentials credentials,
    IRefreshTokens refreshTokens,
    IMfaChallenges mfaChallenges,
    ILoginAttempts loginAttempts,
    IAccountsUnitOfWork unitOfWork,
    TimeProvider clock) : IResetPassword
{
    private static readonly Error InvalidToken = Error.BusinessRule(
        "ACCOUNTS_TOKEN_INVALID_OR_EXPIRED", "This password reset link is invalid or has expired.");

    private static readonly Error InvalidPassword = Error.BusinessRule(
        "ACCOUNTS_PASSWORD_POLICY", "Use between eight and 128 characters and a password different from your email.");

    public async Task<Result> ExecuteAsync(ResetPasswordInput input, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(input, cancellationToken);
        var hash = OpaqueTokenSecret.Hash(input.Token!);
        var accountId = await tokens.FindAccountIdAsync(OneTimeToken.PasswordReset, hash, cancellationToken);
        if (accountId is null)
        {
            return Reject(InvalidToken, "invalid_token");
        }

        await using var transaction = await transactions.LockAccountAsync(accountId.Value, cancellationToken);
        var token = await tokens.FindAsync(OneTimeToken.PasswordReset, hash, cancellationToken);
        var now = clock.GetUtcNow();
        if (token?.TryConsume(now) != true)
        {
            return Reject(InvalidToken, "invalid_token");
        }

        var account = await accounts.GetAsync(accountId.Value, cancellationToken);
        var password = input.NewPassword!;
        if (!PasswordPolicy.IsSatisfiedBy(password, account.Email))
        {
            return Reject(InvalidPassword, "password_policy");
        }

        if (!await credentials.TrySetPasswordAsync(account.Id, password, cancellationToken))
        {
            return Reject(InvalidToken, "credential_rejected");
        }

        account.RotateSessionVersion(now);
        await refreshTokens.RevokeAccountAsync(account.Id, now, cancellationToken);
        if (account.Role == "admin")
        {
            await mfaChallenges.InvalidateAccountAsync(account.Id, now, cancellationToken);
        }
        await unitOfWork.CommitAsync(cancellationToken);
        await transaction.CommitAsync(CancellationToken.None);
        loginAttempts.Clear(Account.NormalizeEmail(account.Email));
        AccountsTelemetry.PasswordResets.Add(1, new KeyValuePair<string, object?>("outcome", "success"));
        return Result.Success();
    }

    private static Result Reject(Error error, string outcome)
    {
        AccountsTelemetry.PasswordResets.Add(1, new KeyValuePair<string, object?>("outcome", outcome));
        return Result.Failure(error);
    }
}
