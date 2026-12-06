using InflueConnect.SharedKernel.Application;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.ResetPassword;

public interface IResetPassword : IUseCase<ResetPasswordInput, Result>;
