using InflueConnect.Accounts.Application.Common;
using InflueConnect.SharedKernel.Application;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.VerifyMfa;

public interface IVerifyMfa : IUseCase<VerifyMfaInput, Result<SessionOutput>>;
