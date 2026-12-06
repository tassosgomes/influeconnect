namespace InflueConnect.Accounts.Application.Interfaces;

public interface IAdminAccountQueries
{
    Task<AdminAccountPage> ListAsync(AdminAccountFilters filters, CancellationToken cancellationToken);
    Task<AdminAccountDetail?> FindAsync(Guid accountId, CancellationToken cancellationToken);
}
