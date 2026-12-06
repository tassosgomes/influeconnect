using InflueConnect.SharedKernel.Application;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.RequestPasswordReset;

public interface IRequestPasswordReset : IUseCase<RequestPasswordResetInput, Result>;
