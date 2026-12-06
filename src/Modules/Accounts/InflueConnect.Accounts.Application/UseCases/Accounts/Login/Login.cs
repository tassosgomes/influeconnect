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
    IRequestOrigin origin,
    IAccountsUnitOfWork unitOfWork,
    LoginIssuer issuer) : ILogin
{
    public async Task<Result<LoginOutput>> ExecuteAsync(LoginInput input, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(input, cancellationToken);
        var email = Account.NormalizeEmail(input.Email!);
        if (attempts.GetBlock(email, origin.Address) is { } block)
        {
            return Reject(SessionErrors.Blocked(block), "blocked");
        }

        var accountId = await accounts.FindIdByEmailAsync(email, cancellationToken);
        // Read the account after locking so a concurrent suspension or password reset takes effect.
        await using var transaction = accountId is { } id
            ? await transactions.LockAccountAsync(id, cancellationToken)
            : null;
        var passwordMatches = await credentials.VerifyPasswordAsync(accountId, input.Password!, cancellationToken);
        if (attempts.Complete(email, origin.Address, passwordMatches) is { } concurrentBlock)
        {
            return Reject(SessionErrors.Blocked(concurrentBlock), "blocked");
        }

        if (!passwordMatches || accountId is null)
        {
            return Reject(SessionErrors.InvalidCredentials, "failure");
        }

        var account = await accounts.FindTrackedAsync(accountId.Value, cancellationToken);
        if (account is null)
        {
            return Reject(SessionErrors.InvalidCredentials, "failure");
        }

        if (account.Status == "suspended")
        {
            return Reject(SessionErrors.Suspended, "blocked");
        }

        if (issuer.GetMfaBlock(account) is { } mfaBlock)
        {
            return Reject(mfaBlock, "blocked");
        }

        var output = await issuer.IssueAsync(account, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
        await transaction!.CommitAsync(CancellationToken.None);
        if (output.Session is not null)
        {
            AccountsTelemetry.RecordLogin("success");
        }
        return Result<LoginOutput>.Success(output);
    }

    private static Result<LoginOutput> Reject(Error error, string outcome)
    {
        AccountsTelemetry.RecordLogin(outcome);
        return Result<LoginOutput>.Failure(error);
    }
}
