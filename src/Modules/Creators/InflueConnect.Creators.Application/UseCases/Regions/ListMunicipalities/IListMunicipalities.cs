using InflueConnect.Creators.Application.Interfaces;
using InflueConnect.SharedKernel.Application;

namespace InflueConnect.Creators.Application.UseCases.Regions.ListMunicipalities;

public interface IListMunicipalities : IUseCase<string, IReadOnlyList<RegionOption>>;
