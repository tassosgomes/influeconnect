namespace InflueConnect.Accounts.Application.UseCases.Accounts.SaveAdvertiserProfile;

public sealed record SaveAdvertiserProfileRequest(string? SegmentId, TargetRegionInput? TargetRegion);
