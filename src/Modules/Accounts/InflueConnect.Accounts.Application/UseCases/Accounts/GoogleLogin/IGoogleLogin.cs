using InflueConnect.Accounts.Application.UseCases.Accounts.Login;
using InflueConnect.SharedKernel.Application;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.GoogleLogin;

public interface IGoogleLogin : IUseCase<GoogleLoginInput, Result<LoginOutput>>;
