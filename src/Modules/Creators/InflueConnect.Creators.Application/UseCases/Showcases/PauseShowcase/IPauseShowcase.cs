using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.SharedKernel.Application;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.PauseShowcase;

public interface IPauseShowcase : IUseCase<Guid, Result<ShowcaseOutput>>;
