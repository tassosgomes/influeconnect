using InflueConnect.Accounts.Application.Common;
using InflueConnect.SharedKernel.Application;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.SaveAdvertiserProfile;

public interface ISaveAdvertiserProfile : IUseCase<SaveAdvertiserProfileInput, Result<AdvertiserProfileOutput>>;
