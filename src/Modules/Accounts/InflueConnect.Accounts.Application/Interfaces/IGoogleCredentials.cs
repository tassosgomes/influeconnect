namespace InflueConnect.Accounts.Application.Interfaces;

public interface IGoogleCredentials
{
    Task<Guid?> FindAccountIdAsync(string subject, CancellationToken cancellationToken);
    Task<bool> TryCreateAsync(Guid accountId, string email, CancellationToken cancellationToken);
    Task<bool> TryLinkAsync(Guid accountId, string subject, CancellationToken cancellationToken);
}
