using InflueConnect.Accounts.Domain.ValueObjects;
using Microsoft.AspNetCore.Identity;

namespace InflueConnect.Accounts.Infra.Data.Identity;

/// <summary>
/// Applies the module's email format to every Identity write, on top of the framework's looser check.
/// </summary>
public sealed class AccountEmailValidator : IUserValidator<AccountCredential>
{
    public Task<IdentityResult> ValidateAsync(UserManager<AccountCredential> manager, AccountCredential user)
    {
        ArgumentNullException.ThrowIfNull(manager);
        ArgumentNullException.ThrowIfNull(user);

        return Task.FromResult(EmailAddressFormat.IsValid(user.Email)
            ? IdentityResult.Success
            : IdentityResult.Failed(manager.ErrorDescriber.InvalidEmail(user.Email)));
    }
}
