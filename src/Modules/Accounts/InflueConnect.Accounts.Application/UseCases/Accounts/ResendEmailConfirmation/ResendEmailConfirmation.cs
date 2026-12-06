using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Domain.SeedWork;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.ResendEmailConfirmation;

public sealed class ResendEmailConfirmation(
    IAccountRepository accounts,
    IAccountTransactions transactions,
    IAccountsUnitOfWork unitOfWork) : IResendEmailConfirmation
{
    public async Task ExecuteAsync(Guid accountId, CancellationToken cancellationToken)
    {
        await using var transaction = await transactions.LockAccountAsync(accountId, cancellationToken);
        var account = await accounts.GetAsync(accountId, cancellationToken);
        account.RequestEmailConfirmation();
        await unitOfWork.CommitAsync(cancellationToken);
        await transaction.CommitAsync(CancellationToken.None);
    }
}
