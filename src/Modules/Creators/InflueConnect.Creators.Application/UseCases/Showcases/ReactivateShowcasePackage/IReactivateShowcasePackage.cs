using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.SharedKernel.Application;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.ReactivateShowcasePackage;

public interface IReactivateShowcasePackage : IUseCase<ShowcasePackageTarget, Result<ShowcasePackageOutput>>;
