using InflueConnect.SharedKernel.Application;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.RegisterAccount;

public interface IRegisterAccount : IUseCase<RegisterAccountInput, Result>;
