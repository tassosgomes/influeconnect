using InflueConnect.SharedKernel.Application;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.GetCurrentAccount;

public interface IGetCurrentAccount : IUseCase<Guid, Result<CurrentAccountOutput>>;
