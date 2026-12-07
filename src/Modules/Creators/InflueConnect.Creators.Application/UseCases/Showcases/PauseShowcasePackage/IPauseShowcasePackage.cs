using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.SharedKernel.Application;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.PauseShowcasePackage;

public interface IPauseShowcasePackage : IUseCase<ShowcasePackageTarget, Result<ShowcasePackageOutput>>;
