using System.Collections.Concurrent;
using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Infra.Persistence.Outbox;

public sealed class IntegrationEventRegistry
{
    private readonly ConcurrentDictionary<string, Type> _types = new(StringComparer.Ordinal);

    public void Register<TEvent>(string eventType)
        where TEvent : IIntegrationEvent
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventType);
        _types[eventType] = typeof(TEvent);
    }

    public Type? Resolve(string eventType)
        => _types.TryGetValue(eventType, out var clrType) ? clrType : null;
}
