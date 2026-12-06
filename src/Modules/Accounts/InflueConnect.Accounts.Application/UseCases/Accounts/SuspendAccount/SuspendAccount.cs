using FluentValidation;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Application.UseCases.Accounts.Common;
using InflueConnect.Accounts.Application.UseCases.Accounts.GetAccountAdmin;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Domain.SeedWork;
using InflueConnect.SharedKernel.Exceptions;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.SuspendAccount;

public sealed class SuspendAccount(
    IValidator<AdminActionRequest> validator,
    IAccountTransactions transactions,
    IAccountRepository accounts,
    IRefreshTokens tokens,
    IMfaChallenges mfaChallenges,
    IAccountsUnitOfWork unitOfWork,
    IGetAccountAdmin details,
    TimeProvider clock) : ISuspendAccount
{
    public async Task<AdminAccountDetail> ExecuteAsync(AdminActionInput input, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(input.Request, cancellationToken);

        await using var transaction = await transactions.LockAccountAsync(input.AccountId, cancellationToken);
        var account = await accounts.FindTrackedAsync(input.AccountId, cancellationToken)
            ?? throw new NotFoundException("ACCOUNTS_NOT_FOUND", "The account was not found.");
        var now = clock.GetUtcNow();
        account.Suspend(input.ActorId, input.Request.Reason!, now);
        await tokens.RevokeAccountAsync(account.Id, now, cancellationToken);
        await mfaChallenges.InvalidateAccountAsync(account.Id, now, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        var detail = await details.ExecuteAsync(account.Id, cancellationToken);
        await transaction.CommitAsync(CancellationToken.None);
        return detail;
    }
}
