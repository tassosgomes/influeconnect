using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Creators.Contracts.Events;

public sealed record ShowcaseUpdated(Guid ShowcaseId, Guid AccountId) : IntegrationEvent(Type)
{
    public const string Type = "vitrine.atualizada.v1";
}
