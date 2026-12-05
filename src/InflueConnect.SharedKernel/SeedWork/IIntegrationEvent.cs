namespace InflueConnect.SharedKernel.SeedWork;

public interface IIntegrationEvent
{
    Guid EventId { get; }
    string EventType { get; }
    DateTime OccurredOn { get; }
}
