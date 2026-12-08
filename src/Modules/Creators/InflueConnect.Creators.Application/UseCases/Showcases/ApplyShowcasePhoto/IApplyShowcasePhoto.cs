using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.SharedKernel.Application;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.ApplyShowcasePhoto;

public interface IApplyShowcasePhoto : IUseCase<ApplyShowcasePhotoInput, Result<ShowcaseOutput>>;
