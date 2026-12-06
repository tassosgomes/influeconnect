using System.Text.Json;
using InflueConnect.SharedKernel.Application;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace InflueConnect.Infra.Persistence.Outbox;

public sealed class InProcessIntegrationEventDispatcher(
    IServiceScopeFactory scopeFactory,
    IntegrationEventRegistry registry,
    ILogger<InProcessIntegrationEventDispatcher> logger) : IIntegrationEventDispatcher
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public async Task DispatchAsync(string eventType, string payload, CancellationToken cancellationToken)
    {
        var clrType = registry.Resolve(eventType);
        if (clrType is null)
        {
            logger.LogWarning("No integration event CLR type registered for event type {EventType}", eventType);
            return;
        }

        var integrationEvent = JsonSerializer.Deserialize(payload, clrType, SerializerOptions)
            ?? throw new InvalidOperationException($"Failed to deserialize integration event '{eventType}'.");

        var handlerInterfaceType = typeof(IIntegrationEventHandler<>).MakeGenericType(clrType);
        var handleMethod = handlerInterfaceType.GetMethod(nameof(IIntegrationEventHandler<>.HandleAsync))
            ?? throw new InvalidOperationException($"HandleAsync not found on '{handlerInterfaceType.Name}'.");

        // Each handler invocation owns its changes independently of the locked outbox batch.
        await using var scope = scopeFactory.CreateAsyncScope();
        var handlers = scope.ServiceProvider.GetServices(handlerInterfaceType);
        foreach (var handler in handlers)
        {
            if (handler is null)
            {
                continue;
            }

            var task = (Task?)handleMethod.Invoke(handler, [integrationEvent, cancellationToken]);
            if (task is not null)
            {
                await task;
            }
        }
    }
}
