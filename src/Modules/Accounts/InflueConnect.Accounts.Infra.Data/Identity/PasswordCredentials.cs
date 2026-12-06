using InflueConnect.Accounts.Application.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace InflueConnect.Accounts.Infra.Data.Identity;

public sealed class PasswordCredentials(
    UserManager<AccountCredential> userManager,
    ILogger<PasswordCredentials> logger) : IPasswordCredentials
{
    public string HashPassword(string password)
        => userManager.PasswordHasher.HashPassword(new AccountCredential(), password);

    public async Task<bool> TryCreateAsync(Guid accountId, string email, string passwordHash, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = new AccountCredential
        {
            Id = accountId,
            UserName = accountId.ToString("N"),
            Email = email,
            PasswordHash = passwordHash
        };

        var result = await userManager.CreateAsync(user);
        if (!result.Succeeded)
        {
            // Only the codes: Identity descriptions repeat the rejected address.
            var codes = string.Join(", ", result.Errors.Select(error => error.Code));
            logger.LogWarning("Identity rejected a new credential ({ErrorCodes})", codes);
        }

        return result.Succeeded;
    }
}
