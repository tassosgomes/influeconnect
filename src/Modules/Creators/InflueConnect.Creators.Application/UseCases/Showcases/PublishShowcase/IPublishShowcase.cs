using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.SharedKernel.Application;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.PublishShowcase;

public interface IPublishShowcase : IUseCase<Guid, Result<ShowcaseOutput>>;
