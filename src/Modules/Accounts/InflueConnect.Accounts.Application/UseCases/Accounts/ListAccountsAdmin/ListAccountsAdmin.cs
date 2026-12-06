using FluentValidation;
using InflueConnect.Accounts.Application.Interfaces;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.ListAccountsAdmin;

public sealed class ListAccountsAdmin(IValidator<AdminAccountFilters> validator, IAdminAccountQueries queries)
    : IListAccountsAdmin
{
    public async Task<AdminAccountPage> ExecuteAsync(AdminAccountFilters input, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(input, cancellationToken);
        return await queries.ListAsync(input, cancellationToken);
    }
}
