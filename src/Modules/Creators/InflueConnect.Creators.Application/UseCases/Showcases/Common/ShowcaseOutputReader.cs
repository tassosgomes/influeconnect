using InflueConnect.Creators.Application.Interfaces;
using InflueConnect.Creators.Domain.Entities;
using InflueConnect.Creators.Domain.ValueObjects;

namespace InflueConnect.Creators.Application.UseCases.Showcases.Common;

public sealed class ShowcaseOutputReader(
    IRegionQueries regions, INicheQueries niches, IShowcasePhotoStorage storage, TimeProvider clock)
{
    public async Task<ShowcaseOutput> ReadAsync(Showcase showcase, CancellationToken cancellationToken)
    {
        var output = await ReadBaseAsync(showcase, cancellationToken);
        if (showcase.MunicipalityCode is not { } municipalityCode)
        {
            return output;
        }

        var city = await regions.FindMunicipalityAsync(municipalityCode, cancellationToken);
        var labels = await niches.ListByIdsAsync(
            showcase.Niches.Select(niche => niche.NicheId).ToArray(), cancellationToken);
        return output.WithPositioning(city, labels, showcase.MainNicheId);
    }

    public async Task<ShowcaseOutput> ReadBaseAsync(Showcase showcase, CancellationToken cancellationToken)
    {
        var output = ShowcaseOutput.FromShowcase(showcase);
        if (showcase.MediaKit is { } mediaKit)
        {
            var works = mediaKit.Works.Select(work => new ShowcaseWorkOutput(work.Title, work.Url, work.Network)).ToArray();
            var audience = await ReadAudienceAsync(mediaKit.Audience, cancellationToken);
            output = output with { MediaKit = new(works, audience) };
        }

        return showcase.PhotoKey is { } key && showcase.PhotoUpdatedAt is { } updatedAt
            ? output with { Photo = new(storage.CreateReadUrl(key, clock.GetUtcNow().AddHours(1)), updatedAt) }
            : output;
    }

    private async Task<ShowcaseAudienceOutput?> ReadAudienceAsync(
        ShowcaseAudience? audience, CancellationToken cancellationToken)
    {
        if (audience is null)
        {
            return null;
        }

        var municipalities = new List<MunicipalityOption>(audience.MunicipalityCodes.Count);
        foreach (var code in audience.MunicipalityCodes)
        {
            if (await regions.FindMunicipalityAsync(code, cancellationToken) is { } city)
            {
                municipalities.Add(city);
            }
        }

        return new(audience.AgeRanges, audience.PredominantGender, municipalities);
    }
}
