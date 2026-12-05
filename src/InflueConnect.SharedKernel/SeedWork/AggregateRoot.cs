namespace InflueConnect.SharedKernel.SeedWork;

public abstract class AggregateRoot : Entity
{
    private readonly List<IIntegrationEvent> _integrationEvents = [];

    public IReadOnlyCollection<IIntegrationEvent> Events => _integrationEvents.AsReadOnly();

    protected AggregateRoot()
    {
    }

    protected AggregateRoot(Guid id)
        : base(id)
    {
    }

    protected void RaiseEvent(IIntegrationEvent integrationEvent)
        => _integrationEvents.Add(integrationEvent);

    public void ClearEvents()
        => _integrationEvents.Clear();
}
