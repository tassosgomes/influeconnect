using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.SharedKernel.Exceptions;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.GetAccountAdmin;

public sealed class GetAccountAdmin(IAdminAccountQueries queries) : IGetAccountAdmin
{
    public async Task<AdminAccountDetail> ExecuteAsync(Guid accountId, CancellationToken cancellationToken)
        => await queries.FindAsync(accountId, cancellationToken) ?? throw new NotFoundException(
            "ACCOUNTS_NOT_FOUND", "The account was not found.");
}
