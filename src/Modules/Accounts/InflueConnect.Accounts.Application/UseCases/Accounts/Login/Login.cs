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
    IAccountsUnitOfWork unitOfWork,
    LoginIssuer issuer) : ILogin
{
    public async Task<Result<LoginOutput>> ExecuteAsync(LoginInput input, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(input, cancellationToken);
        var email = Account.NormalizeEmail(input.Email!);
        if (attempts.GetBlock(email) is { } block)
        {
            return Reject(SessionErrors.Blocked(block), "blocked");
        }

        var account = await accounts.FindByEmailAsync(email, cancellationToken);
        // Keep the password check and session creation ordered with a password reset.
        await using var transaction = account is null
            ? null
            : await transactions.LockAccountAsync(account.Id, cancellationToken);
        var passwordMatches = await credentials.VerifyPasswordAsync(account?.Id, input.Password!, cancellationToken);
        if (attempts.Complete(email, passwordMatches) is { } concurrentBlock)
        {
            return Reject(SessionErrors.Blocked(concurrentBlock), "blocked");
        }

        if (!passwordMatches || account is null)
        {
            return Reject(SessionErrors.InvalidCredentials, "failure");
        }

        if (account.Status == "suspended")
        {
            return Reject(SessionErrors.Suspended, "blocked");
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
