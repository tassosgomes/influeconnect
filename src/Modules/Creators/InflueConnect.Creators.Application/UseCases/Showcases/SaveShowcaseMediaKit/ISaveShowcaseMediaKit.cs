using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.SharedKernel.Application;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.SaveShowcaseMediaKit;

public interface ISaveShowcaseMediaKit : IUseCase<SaveShowcaseMediaKitInput, Result<ShowcaseOutput>>;
