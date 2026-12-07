namespace InflueConnect.Creators.Api.ApiModels.Requests;

internal sealed record ShowcaseNetworksRequest(IReadOnlyList<NetworkRequest?>? Networks, bool ConfirmPause = false);
