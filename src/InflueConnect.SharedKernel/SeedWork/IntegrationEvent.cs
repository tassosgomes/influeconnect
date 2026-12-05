namespace InflueConnect.SharedKernel.SeedWork;

public abstract record IntegrationEvent(string EventType) : IIntegrationEvent
{
    public Guid EventId { get; } = Guid.CreateVersion7();
    public DateTime OccurredOn { get; } = DateTime.UtcNow;
}
