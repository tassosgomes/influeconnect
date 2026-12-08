using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Creators.Contracts.Events;

public sealed record ShowcasePaused(Guid ShowcaseId, Guid AccountId) : IntegrationEvent(Type)
{
    public const string Type = "vitrine.pausada.v1";
}
