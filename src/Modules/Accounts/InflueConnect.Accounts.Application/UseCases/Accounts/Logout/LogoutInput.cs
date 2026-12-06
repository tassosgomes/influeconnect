using InflueConnect.Accounts.Application.Common;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.Logout;

public sealed record LogoutInput(Guid AccountId, RefreshTokenInput Token);
