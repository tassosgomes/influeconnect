namespace InflueConnect.SharedKernel.Application;

public interface IIntegrationEventDispatcher
{
    Task DispatchAsync(string eventType, string payload, CancellationToken cancellationToken);
}
