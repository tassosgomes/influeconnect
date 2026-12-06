using FluentValidation;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Application.UseCases.Accounts.Common;
using InflueConnect.Accounts.Application.UseCases.Accounts.GetAccountAdmin;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Domain.SeedWork;
using InflueConnect.SharedKernel.Exceptions;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.ReactivateAccount;

public sealed class ReactivateAccount(
    IValidator<AdminActionRequest> validator,
    IAccountTransactions transactions,
    IAccountRepository accounts,
    IAccountsUnitOfWork unitOfWork,
    IGetAccountAdmin details,
    TimeProvider clock) : IReactivateAccount
{
    public async Task<AdminAccountDetail> ExecuteAsync(AdminActionInput input, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(input.Request, cancellationToken);

        await using var transaction = await transactions.LockAccountAsync(input.AccountId, cancellationToken);
        var account = await accounts.FindTrackedAsync(input.AccountId, cancellationToken)
            ?? throw new NotFoundException("ACCOUNTS_NOT_FOUND", "The account was not found.");
        account.Reactivate(input.ActorId, input.Request.Reason!, clock.GetUtcNow());
        await unitOfWork.CommitAsync(cancellationToken);

        var detail = await details.ExecuteAsync(account.Id, cancellationToken);
        await transaction.CommitAsync(CancellationToken.None);
        return detail;
    }
}
