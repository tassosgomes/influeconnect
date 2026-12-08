using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.SharedKernel.Application;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.SaveShowcaseProfile;

public interface ISaveShowcaseProfile : IUseCase<SaveShowcaseProfileInput, Result<ShowcaseOutput>>;
