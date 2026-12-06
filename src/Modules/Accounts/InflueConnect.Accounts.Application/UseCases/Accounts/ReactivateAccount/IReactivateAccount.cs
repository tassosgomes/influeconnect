using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Application.UseCases.Accounts.Common;
using InflueConnect.SharedKernel.Application;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.ReactivateAccount;

public interface IReactivateAccount : IUseCase<AdminActionInput, AdminAccountDetail>;
