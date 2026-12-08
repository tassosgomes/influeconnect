namespace InflueConnect.Creators.Application.UseCases.Showcases.Common;

public sealed record ShowcaseMediaKitOutput(IReadOnlyList<ShowcaseWorkOutput> Works, ShowcaseAudienceOutput? Audience);
