using InflueConnect.Accounts.Application.Common;
using InflueConnect.SharedKernel.Application;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.RefreshSession;

public interface IRefreshSession : IUseCase<RefreshTokenInput, Result<SessionOutput>>;
