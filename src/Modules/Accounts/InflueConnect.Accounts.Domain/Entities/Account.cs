using InflueConnect.Accounts.Contracts.Events;
using InflueConnect.Accounts.Domain.ValueObjects;
using InflueConnect.SharedKernel.Exceptions;
using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Accounts.Domain.Entities;

public sealed class Account : AggregateRoot
{
    private readonly List<TermsAcceptance> _termsAcceptances = [];

    public string Role { get; private init; } = null!;
    public string Name { get; private init; } = null!;
    public string Email { get; private init; } = null!;
    public DateTimeOffset CreatedAt { get; private init; }
    public bool EmailConfirmed { get; private set; }
    public string Status { get; private set; } = "active";
    public AdvertiserProfile? AdvertiserProfile { get; private set; }
    public IReadOnlyCollection<TermsAcceptance> TermsAcceptances => _termsAcceptances.AsReadOnly();

    private Account()
    {
    }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public static Account Register(PasswordRegistration registration, DateTimeOffset acceptedAt)
        => Register(new()
        {
            Role = registration.Role,
            Name = registration.Name.Trim(),
            Email = NormalizeEmail(registration.Email),
            CreatedAt = acceptedAt
        }, registration.TermsVersion, "password");

    public static Account RegisterWithGoogle(GoogleRegistration registration, DateTimeOffset acceptedAt)
        => Register(new()
        {
            Role = registration.Role,
            Name = registration.Name,
            Email = NormalizeEmail(registration.Email),
            CreatedAt = acceptedAt,
            EmailConfirmed = true
        }, registration.TermsVersion, "google");

    public static Account ProvisionAdmin(string name, string email, TermsVersion terms, DateTimeOffset now)
    {
        var account = new Account
        {
            Role = "admin",
            Name = name.Trim(),
            Email = NormalizeEmail(email),
            CreatedAt = now,
            EmailConfirmed = true
        };
        account._termsAcceptances.Add(TermsAcceptance.RecordOperationalAcceptance(terms.Version, now));
        account.RequestPasswordReset();
        return account;
    }

    private static Account Register(Account account, string termsVersion, string method)
    {
        account._termsAcceptances.Add(TermsAcceptance.Create(termsVersion, account.CreatedAt));
        account.RaiseEvent(new AccountCreated(account.Id, account.Role, method));
        return account;
    }

    public void RecordExistingEmailRegistration()
        => RaiseEvent(new ExistingEmailRegistration(Id));

    public TermsAcceptance? LatestTermsAcceptance()
        => _termsAcceptances.OrderByDescending(acceptance => acceptance.AcceptedAt)
            .ThenByDescending(acceptance => acceptance.Id).FirstOrDefault();

    public void AcceptTerms(string version, DateTimeOffset acceptedAt)
    {
        if (LatestTermsAcceptance()?.Version == version)
        {
            return;
        }

        _termsAcceptances.Add(TermsAcceptance.Create(version, acceptedAt));
        RaiseEvent(new TermsAccepted(Id, version));
    }

    public AdvertiserProfile SaveAdvertiserProfile(string segmentId, TargetRegion region)
    {
        if (Role != "advertiser")
        {
            throw new EntityValidationException("ACCOUNTS_NOT_ADVERTISER", "Only advertisers can save an advertiser profile.");
        }

        return AdvertiserProfile = AdvertiserProfile.Create(segmentId, region);
    }

    public void RequestEmailConfirmation()
    {
        if (!EmailConfirmed)
        {
            RaiseEvent(new EmailConfirmationRequested(Id));
        }
    }

    public void RequestPasswordReset()
        => RaiseEvent(new PasswordResetRequested(Id));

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
