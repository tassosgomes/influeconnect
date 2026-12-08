using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.SharedKernel.Application;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.GetMyShowcase;

public interface IGetMyShowcase : IUseCase<Guid, Result<ShowcaseOutput>>;
