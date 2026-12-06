using InflueConnect.Accounts.Application.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace InflueConnect.Accounts.Infra.Data.Identity;

public sealed class AuthenticatorCredentials(UserManager<AccountCredential> users) : IAuthenticatorCredentials
{
    public async Task<string?> ResetKeyAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var user = await FindAsync(accountId, cancellationToken);
        if (user is null || !(await users.ResetAuthenticatorKeyAsync(user)).Succeeded)
        {
            return null;
        }

        return await users.GetAuthenticatorKeyAsync(user);
    }

    public async Task<string?> GetKeyAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var user = await FindAsync(accountId, cancellationToken);
        return user is null ? null : await users.GetAuthenticatorKeyAsync(user);
    }

    public async Task<bool> VerifyCodeAsync(Guid accountId, string code, CancellationToken cancellationToken)
    {
        var user = await FindAsync(accountId, cancellationToken);
        return user is not null && await users.VerifyTwoFactorTokenAsync(
            user, users.Options.Tokens.AuthenticatorTokenProvider, code);
    }

    public async Task<bool> TryEnableAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var user = await FindAsync(accountId, cancellationToken);
        return user is not null && (await users.SetTwoFactorEnabledAsync(user, true)).Succeeded;
    }

    private Task<AccountCredential?> FindAsync(Guid accountId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return users.FindByIdAsync(accountId.ToString());
    }
}
