using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.SharedKernel.Application;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.DeleteShowcasePackage;

public interface IDeleteShowcasePackage : IUseCase<ShowcasePackageTarget, Result<ShowcasePackageOutput>>;
