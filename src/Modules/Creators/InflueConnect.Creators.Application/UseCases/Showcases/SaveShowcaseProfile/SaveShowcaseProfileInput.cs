namespace InflueConnect.Creators.Application.UseCases.Showcases.SaveShowcaseProfile;

public sealed record SaveShowcaseProfileInput(Guid AccountId, string? PublicName, string? Bio);
