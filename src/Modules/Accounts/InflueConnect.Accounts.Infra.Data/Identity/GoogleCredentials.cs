using System.Security.Cryptography;
using System.Text;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Infra.Data.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace InflueConnect.Accounts.Infra.Data.Identity;

public sealed class GoogleCredentials(
    UserManager<AccountCredential> userManager, AccountsDbContext dbContext) : IGoogleCredentials
{
    internal const string Provider = "Google";
    private const int MaximumProviderKeyLength = 128;
    private const string HashedKeyPrefix = "sha256:";

    public Task<Guid?> FindAccountIdAsync(string subject, CancellationToken cancellationToken)
    {
        var key = ProviderKey(subject);
        return dbContext.Set<IdentityUserLogin<Guid>>()
            .Where(login => login.LoginProvider == Provider && login.ProviderKey == key)
            .Select(login => (Guid?)login.UserId)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> TryCreateAsync(Guid accountId, string email, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var credential = new AccountCredential { Id = accountId, UserName = accountId.ToString("N"), Email = email };
        return (await userManager.CreateAsync(credential)).Succeeded;
    }

    public async Task<bool> TryLinkAsync(Guid accountId, string subject, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var credential = await userManager.FindByIdAsync(accountId.ToString());
        if (credential is null)
        {
            return false;
        }

        var logins = await userManager.GetLoginsAsync(credential);
        var google = logins.FirstOrDefault(login => login.LoginProvider == Provider);
        var key = ProviderKey(subject);
        return google is not null
            ? google.ProviderKey == key
            : (await userManager.AddLoginAsync(credential, new UserLoginInfo(Provider, key, Provider))).Succeeded;
    }

    // Identity limits provider keys to 128 characters, while OIDC allows longer subjects.
    private static string ProviderKey(string subject)
        => subject.Length <= MaximumProviderKeyLength && !subject.StartsWith(HashedKeyPrefix, StringComparison.Ordinal)
            ? subject
            : HashedKeyPrefix + Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(subject)));
}
