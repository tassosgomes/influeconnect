using InflueConnect.SharedKernel.Application;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.Login;

public interface ILogin : IUseCase<LoginInput, Result<LoginOutput>>;
