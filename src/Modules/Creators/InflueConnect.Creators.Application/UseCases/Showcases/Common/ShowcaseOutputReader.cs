using InflueConnect.Creators.Application.Interfaces;
using InflueConnect.Creators.Domain.Entities;

namespace InflueConnect.Creators.Application.UseCases.Showcases.Common;

public sealed class ShowcaseOutputReader(IRegionQueries regions, INicheQueries niches)
{
    public async Task<ShowcaseOutput> ReadAsync(Showcase showcase, CancellationToken cancellationToken)
    {
        var output = ShowcaseOutput.FromShowcase(showcase);
        if (showcase.MunicipalityCode is not { } municipalityCode)
        {
            return output;
        }

        var city = await regions.FindMunicipalityAsync(municipalityCode, cancellationToken);
        var labels = await niches.ListByIdsAsync(
            showcase.Niches.Select(niche => niche.NicheId).ToArray(), cancellationToken);
        return output.WithPositioning(city, labels, showcase.MainNicheId);
    }
}
