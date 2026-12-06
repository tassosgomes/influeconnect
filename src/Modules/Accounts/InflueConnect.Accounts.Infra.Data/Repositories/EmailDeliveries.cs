using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Infra.Data.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InflueConnect.Accounts.Infra.Data.Repositories;

public sealed class EmailDeliveries(AccountsDbContext dbContext) : IEmailDeliveries
{
    public Task<bool> ExistsAsync(Guid eventId, CancellationToken cancellationToken)
        => dbContext.Set<EmailDelivery>().AnyAsync(delivery => delivery.EventId == eventId, cancellationToken);

    public void Record(Guid eventId) => dbContext.Set<EmailDelivery>().Add(new(eventId));
}
