using InflueConnect.Creators.Application.UseCases.Niches.Common;

namespace InflueConnect.Creators.Application.UseCases.Niches.ListCreatorNiches;

public interface IListCreatorNiches
{
    Task<IReadOnlyList<NicheOutput>> ExecuteAsync(CancellationToken cancellationToken);
}
