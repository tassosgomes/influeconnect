using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.SharedKernel.Application;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.GetAccountAdmin;

public interface IGetAccountAdmin : IUseCase<Guid, AdminAccountDetail>;
