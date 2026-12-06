namespace InflueConnect.Accounts.Application.Interfaces;

public interface IEmailDeliveries
{
    Task<bool> ExistsAsync(Guid eventId, CancellationToken cancellationToken);
    void Record(Guid eventId);
}
