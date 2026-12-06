namespace InflueConnect.Accounts.Application.Interfaces;

public sealed record AdminAccountPage(IReadOnlyList<AdminAccountSummary> Data, AdminAccountPagination Pagination);
