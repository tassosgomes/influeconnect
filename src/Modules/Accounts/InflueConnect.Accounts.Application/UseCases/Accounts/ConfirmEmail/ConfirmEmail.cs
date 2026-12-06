using FluentValidation;
using InflueConnect.Accounts.Application.Common;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Domain.SeedWork;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.ConfirmEmail;

public sealed class ConfirmEmail(
    IValidator<ConfirmEmailInput> validator,
    IAccountRepository accounts,
    IEmailConfirmationTokens tokens,
    IAccountTransactions transactions,
    IAccountsUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IConfirmEmail
{
    private static readonly Error InvalidToken = Error.BusinessRule(
        "ACCOUNTS_TOKEN_INVALID_OR_EXPIRED", "This confirmation link is invalid or has expired.");

    public async Task<Result> ExecuteAsync(ConfirmEmailInput input, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(input, cancellationToken);
        var hash = EmailConfirmationSecret.Hash(input.Token!);
        var accountId = await tokens.FindAccountIdAsync(hash, cancellationToken);
        if (accountId is null)
        {
            return Result.Failure(InvalidToken);
        }

        await using var transaction = await transactions.LockAccountAsync(accountId.Value, cancellationToken);
        var token = await tokens.GetAsync(hash, cancellationToken);
        if (!token.TryConsume(timeProvider.GetUtcNow()))
        {
            return Result.Failure(InvalidToken);
        }

        var account = await accounts.GetAsync(accountId.Value, cancellationToken);
        account.ConfirmEmail();
        await unitOfWork.CommitAsync(cancellationToken);
        await transaction.CommitAsync(CancellationToken.None);
        AccountsTelemetry.EmailConfirmations.Add(1);
        return Result.Success();
    }
}
