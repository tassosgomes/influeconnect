using InflueConnect.Accounts.Contracts.Events;
using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Accounts.Domain.Entities;

public sealed class Account : AggregateRoot
{
    private readonly List<TermsAcceptance> _termsAcceptances = [];

    public string Role { get; private init; } = null!;
    public string Name { get; private init; } = null!;
    public string Email { get; private init; } = null!;
    public bool EmailConfirmed { get; private set; }
    public string Status { get; private set; } = "active";
    public IReadOnlyCollection<TermsAcceptance> TermsAcceptances => _termsAcceptances.AsReadOnly();

    private Account()
    {
    }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public static Account Register(PasswordRegistration registration, DateTimeOffset acceptedAt)
    {
        var account = new Account
        {
            Role = registration.Role,
            Name = registration.Name.Trim(),
            Email = NormalizeEmail(registration.Email)
        };
        account._termsAcceptances.Add(TermsAcceptance.Create(registration.TermsVersion, acceptedAt));
        account.RaiseEvent(new AccountCreated(account.Id, account.Role, "password"));
        return account;
    }

    public void RecordExistingEmailRegistration()
        => RaiseEvent(new ExistingEmailRegistration(Id));

    public void ConfirmEmail()
    {
        if (EmailConfirmed)
        {
            return;
        }

        EmailConfirmed = true;
        RaiseEvent(new InflueConnect.Accounts.Contracts.Events.EmailConfirmed(Id));
    }
}
