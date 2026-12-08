using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.SharedKernel.Application;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.SaveShowcasePositioning;

public interface ISaveShowcasePositioning : IUseCase<SaveShowcasePositioningInput, Result<ShowcaseOutput>>;
