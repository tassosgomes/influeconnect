using InflueConnect.SharedKernel.Application;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.EnrollMfa;

public interface IEnrollMfa : IUseCase<EnrollMfaInput, Result<MfaEnrollmentOutput>>;
