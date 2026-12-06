using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.SharedKernel.Application;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.ListAccountsAdmin;

public interface IListAccountsAdmin : IUseCase<AdminAccountFilters, AdminAccountPage>;
