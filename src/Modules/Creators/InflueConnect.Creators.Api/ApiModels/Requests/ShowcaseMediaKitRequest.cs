using System.Text.Json.Serialization;

namespace InflueConnect.Creators.Api.ApiModels.Requests;

internal sealed record ShowcaseMediaKitRequest(
    IReadOnlyList<ShowcaseWorkRequest?>? Works, [property: JsonRequired] ShowcaseAudienceRequest? Audience);
