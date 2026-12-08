using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.SharedKernel.Application;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.CreateShowcasePackage;

public interface ICreateShowcasePackage : IUseCase<CreateShowcasePackageInput, Result<ShowcasePackageOutput>>;
