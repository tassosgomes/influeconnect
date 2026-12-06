using InflueConnect.SharedKernel.Application;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.ConfirmEmail;

public interface IConfirmEmail : IUseCase<ConfirmEmailInput, Result>;
