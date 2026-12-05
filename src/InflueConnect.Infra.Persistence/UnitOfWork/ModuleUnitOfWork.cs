using System.Diagnostics;
using System.Text.Json;
using InflueConnect.Infra.Persistence.Outbox;
using InflueConnect.Infra.Persistence.Persistence;
using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Infra.Persistence.UnitOfWork;

public abstract class ModuleUnitOfWork<TDbContext>(TDbContext dbContext) : IUnitOfWork
    where TDbContext : ModuleDbContext
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public async Task CommitAsync(CancellationToken cancellationToken)
    {
        var aggregates = dbContext.ChangeTracker
            .Entries<AggregateRoot>()
            .Select(entry => entry.Entity)
            .Where(aggregate => aggregate.Events.Count > 0)
            .ToList();

        var traceParent = Activity.Current?.Id;

        foreach (var aggregate in aggregates)
        {
            foreach (var integrationEvent in aggregate.Events)
            {
                var payload = JsonSerializer.Serialize(
                    integrationEvent,
                    integrationEvent.GetType(),
                    SerializerOptions);

                var outboxMessage = OutboxMessage.Create(
                    integrationEvent.EventId,
                    integrationEvent.EventType,
                    payload,
                    integrationEvent.OccurredOn,
                    traceParent);

                await dbContext.OutboxMessages.AddAsync(outboxMessage, cancellationToken);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        foreach (var aggregate in aggregates)
        {
            aggregate.ClearEvents();
        }
    }
}
