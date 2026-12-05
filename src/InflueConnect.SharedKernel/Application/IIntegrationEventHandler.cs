using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.SharedKernel.Application;

public interface IIntegrationEventHandler<in TEvent>
    where TEvent : IIntegrationEvent
{
    Task HandleAsync(TEvent integrationEvent, CancellationToken cancellationToken);
}
