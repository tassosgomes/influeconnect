using InflueConnect.Accounts.Application.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace InflueConnect.Accounts.Infra.Data.Identity;

public sealed class PasswordCredentials(
    UserManager<AccountCredential> userManager,
    ILogger<PasswordCredentials> logger) : IPasswordCredentials
{
    private static readonly string MissingPasswordHash =
        new PasswordHasher<AccountCredential>().HashPassword(new AccountCredential(), "unused login comparison");

    public async Task<bool> VerifyPasswordAsync(Guid? accountId, string password, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await userManager.FindByIdAsync((accountId ?? Guid.Empty).ToString());
        var hash = user?.PasswordHash;
        try
        {
            var result = userManager.PasswordHasher.VerifyHashedPassword(
                user ?? new AccountCredential(), hash ?? MissingPasswordHash, password);
            return hash is not null && result != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            // A malformed stored hash must give the same response as a wrong password.
            userManager.PasswordHasher.VerifyHashedPassword(new AccountCredential(), MissingPasswordHash, password);
            return false;
        }
    }

    public async Task<bool> HasTwoFactorAsync(Guid accountId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await userManager.FindByIdAsync(accountId.ToString());
        return user is not null && await userManager.GetTwoFactorEnabledAsync(user);
    }

    public async Task<IReadOnlyList<string>> GetLoginMethodsAsync(Guid accountId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await userManager.FindByIdAsync(accountId.ToString());
        if (user is null)
        {
            return [];
        }

        var methods = new List<string>();
        if (await userManager.HasPasswordAsync(user))
        {
            methods.Add("password");
        }

        var logins = await userManager.GetLoginsAsync(user);
        if (logins.Any(login => string.Equals(login.LoginProvider, GoogleCredentials.Provider, StringComparison.OrdinalIgnoreCase)))
        {
            methods.Add("google");
        }

        return methods;
    }

    public async Task<bool> TrySetPasswordAsync(Guid accountId, string password, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await userManager.FindByIdAsync(accountId.ToString());
        if (user is null)
        {
            return false;
        }

        user.PasswordHash = userManager.PasswordHasher.HashPassword(user, password);
        var result = await userManager.UpdateSecurityStampAsync(user);
        if (!result.Succeeded)
        {
            var codes = string.Join(", ", result.Errors.Select(error => error.Code));
            logger.LogWarning("Identity rejected a credential update ({ErrorCodes})", codes);
        }

        return result.Succeeded;
    }

    public string HashPassword(string password)
        => userManager.PasswordHasher.HashPassword(new AccountCredential(), password);

    public Task<bool> TryCreateAsync(Guid accountId, string email, string passwordHash, CancellationToken cancellationToken)
        => TrySaveAsync(new AccountCredential
        {
            Id = accountId,
            UserName = accountId.ToString("N"),
            Email = email,
            PasswordHash = passwordHash
        }, cancellationToken);

    public Task<bool> TryCreateConfirmedWithoutPasswordAsync(Guid accountId, string email, CancellationToken cancellationToken)
        => TrySaveAsync(new AccountCredential
        {
            Id = accountId,
            UserName = accountId.ToString("N"),
            Email = email,
            EmailConfirmed = true
        }, cancellationToken);

    private async Task<bool> TrySaveAsync(AccountCredential user, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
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
