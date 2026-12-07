using InflueConnect.Creators.Domain.ValueObjects;

namespace InflueConnect.Creators.Application.UseCases.Showcases.SaveShowcaseMediaKit;

public sealed record SaveShowcaseMediaKitInput(
    Guid AccountId, IReadOnlyList<ShowcaseWorkInput?>? Works, ShowcaseAudience? Audience);
