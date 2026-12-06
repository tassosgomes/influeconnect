using FluentValidation;
using InflueConnect.Accounts.Application.Common;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Application.UseCases.Accounts.Login;
using InflueConnect.Accounts.Domain.Entities;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Domain.SeedWork;
using InflueConnect.Accounts.Domain.ValueObjects;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.GoogleLogin;

public sealed class GoogleLogin(
    IValidator<GoogleLoginInput> validator,
    IGoogleIdTokenVerifier verifier,
    IGoogleCredentials credentials,
    IAccountRepository accounts,
    IAccountTransactions transactions,
    ITermsVersions termsVersions,
    IAccountsUnitOfWork unitOfWork,
    LoginIssuer issuer,
    TimeProvider clock) : IGoogleLogin
{
    private const int MaximumNameLength = 120;
    private static readonly Error InvalidToken = Error.Unauthorized(
        "ACCOUNTS_GOOGLE_TOKEN_INVALID", "The Google ID token is invalid or has expired.");

    private static readonly Error SignupRequired = Error.BusinessRule(
        "ACCOUNTS_GOOGLE_SIGNUP_REQUIRED", "Choose a role, declare your age and accept the terms.");

    public async Task<Result<LoginOutput>> ExecuteAsync(GoogleLoginInput input, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(input, cancellationToken);

        var identity = await verifier.VerifyAsync(input.IdToken!, cancellationToken);
        if (identity is null || !EmailAddressFormat.IsValid(identity.Email))
        {
            return Record(Result<LoginOutput>.Failure(InvalidToken));
        }

        var email = Account.NormalizeEmail(identity.Email);
        await using var transaction = await transactions.LockGoogleLoginAsync(identity.Subject, email, cancellationToken);
        var accountId = await credentials.FindAccountIdAsync(identity.Subject, cancellationToken)
            ?? await accounts.FindIdByEmailAsync(email, cancellationToken);
        if (accountId is { } existingId)
        {
            return Record(await SignInAsync(existingId, identity.Subject, transaction, cancellationToken));
        }

        if (input.Signup is null)
        {
            return Record(Result<LoginOutput>.Failure(SignupRequired));
        }

        return Record(await SignUpAsync(identity, input.Signup, transaction, cancellationToken));
    }

    private async Task<Result<LoginOutput>> SignInAsync(
        Guid id, string subject, IAccountTransaction transaction, CancellationToken cancellationToken)
    {
        await transactions.LockAccountRowAsync(id, cancellationToken);
        var account = await accounts.GetAsync(id, cancellationToken);
        if (account.Status == "suspended")
        {
            return Result<LoginOutput>.Failure(SessionErrors.Suspended);
        }

        if (issuer.GetMfaBlock(account) is { } mfaBlock)
        {
            return Result<LoginOutput>.Failure(mfaBlock);
        }

        if (!await credentials.TryLinkAsync(id, subject, cancellationToken))
        {
            return Result<LoginOutput>.Failure(InvalidToken);
        }

        var confirmed = !account.EmailConfirmed;
        account.ConfirmEmail();
        var output = await issuer.IssueAsync(account, cancellationToken);
        await CommitAsync(transaction, cancellationToken);
        if (confirmed)
        {
            AccountsTelemetry.EmailConfirmations.Add(1);
        }

        return Result<LoginOutput>.Success(output);
    }

    private async Task<Result<LoginOutput>> SignUpAsync(
        VerifiedGoogleIdentity identity, GoogleSignup signup, IAccountTransaction transaction,
        CancellationToken cancellationToken)
    {
        if (signup.IsAdult != true)
        {
            return Result<LoginOutput>.Failure(SignupErrors.AdultDeclarationRequired);
        }

        var terms = await termsVersions.GetCurrentAsync(cancellationToken);
        if (signup.AcceptedTermsVersion != terms.Version)
        {
            return Result<LoginOutput>.Failure(SignupErrors.TermsVersionOutdated);
        }

        var account = Account.RegisterWithGoogle(
            new(signup.Role!, DisplayName(identity), identity.Email, terms.Version), clock.GetUtcNow());
        accounts.Add(account);
        if (!await credentials.TryCreateAsync(account.Id, account.Email, cancellationToken)
            || !await credentials.TryLinkAsync(account.Id, identity.Subject, cancellationToken))
        {
            return Result<LoginOutput>.Failure(InvalidToken);
        }

        var output = await issuer.IssueAsync(account, cancellationToken);
        await CommitAsync(transaction, cancellationToken);
        AccountsTelemetry.Signups.Add(1, new("role", account.Role), new("method", "google"));
        return Result<LoginOutput>.Success(output);
    }

    private static string DisplayName(VerifiedGoogleIdentity identity)
    {
        var name = identity.Name?.Trim();
        if (name is { Length: >= 2 and <= MaximumNameLength } && !name.Any(char.IsControl))
        {
            return name;
        }

        var localPart = identity.Email[..identity.Email.IndexOf('@')];
        var fallback = localPart.Length >= 2 ? localPart : identity.Email;
        return fallback[..Math.Min(fallback.Length, MaximumNameLength)];
    }

    private async Task CommitAsync(IAccountTransaction transaction, CancellationToken cancellationToken)
    {
        await unitOfWork.CommitAsync(cancellationToken);
        await transaction.CommitAsync(CancellationToken.None);
    }

    private static Result<LoginOutput> Record(Result<LoginOutput> result)
    {
        if (result.IsSuccess && result.Value.MfaChallenge is not null)
        {
            return result;
        }

        var outcome = result.IsSuccess ? "success"
            : result.Error.Type is ErrorType.Forbidden or ErrorType.TooManyRequests ? "blocked" : "failure";
        AccountsTelemetry.RecordLogin(outcome);
        return result;
    }
}
