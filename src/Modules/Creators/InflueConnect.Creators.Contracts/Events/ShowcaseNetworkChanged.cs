using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Creators.Contracts.Events;

public sealed record ShowcaseNetworkChanged(Guid ShowcaseId, Guid AccountId, string Network) : IntegrationEvent(Type)
{
    public const string Type = "vitrine.rede_alterada.v1";
}
