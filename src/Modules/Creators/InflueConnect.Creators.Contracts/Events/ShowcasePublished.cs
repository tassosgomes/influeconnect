using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Creators.Contracts.Events;

public sealed record ShowcasePublished(Guid ShowcaseId, Guid AccountId) : IntegrationEvent(Type)
{
    public const string Type = "vitrine.publicada.v1";
}
