using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.SharedKernel.Application;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.SaveShowcaseNetworks;

public interface ISaveShowcaseNetworks : IUseCase<SaveShowcaseNetworksInput, Result<ShowcaseOutput>>;
