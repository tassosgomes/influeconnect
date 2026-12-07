using InflueConnect.Creators.Domain.Entities;

namespace InflueConnect.Creators.Application.UseCases.Niches.Common;

public sealed record NicheOutput(string Id, string Name)
{
    public static NicheOutput FromNiche(Niche niche) => new(niche.Id, niche.Name);
}
