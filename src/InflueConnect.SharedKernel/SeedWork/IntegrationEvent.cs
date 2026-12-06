using System.Text.Json.Serialization;

namespace InflueConnect.SharedKernel.SeedWork;

public abstract record IntegrationEvent([property: JsonIgnore] string EventType) : IIntegrationEvent
{
    [JsonInclude]
    public Guid EventId { get; private init; } = Guid.CreateVersion7();

    [JsonInclude]
    public DateTime OccurredOn { get; private init; } = DateTime.UtcNow;
}
