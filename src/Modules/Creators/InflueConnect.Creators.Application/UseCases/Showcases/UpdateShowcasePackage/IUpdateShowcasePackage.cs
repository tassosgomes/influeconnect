using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.SharedKernel.Application;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.UpdateShowcasePackage;

public interface IUpdateShowcasePackage : IUseCase<UpdateShowcasePackageInput, Result<ShowcasePackageOutput>>;
