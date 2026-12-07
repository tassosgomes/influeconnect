using InflueConnect.Creators.Domain.ValueObjects;

namespace InflueConnect.Creators.Application.UseCases.Showcases.SaveShowcaseNetworks;

public sealed record SaveShowcaseNetworksInput(Guid AccountId, IReadOnlyList<ShowcaseNetworkInput?>? Networks, bool ConfirmPause);
