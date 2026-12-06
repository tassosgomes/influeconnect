using FluentValidation;
using InflueConnect.Accounts.Application.Common;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Domain.SeedWork;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.EnrollMfa;

public sealed class EnrollMfa(
    IValidator<EnrollMfaInput> validator,
    IAccountRepository accounts,
    IMfaChallenges challenges,
    IAccountTransactions transactions,
    IPasswordCredentials credentials,
    IAuthenticatorCredentials authenticator,
    IAccountsUnitOfWork unitOfWork,
    TimeProvider clock) : IEnrollMfa
{
    private const string Issuer = "InflueConnect";

    public async Task<Result<MfaEnrollmentOutput>> ExecuteAsync(EnrollMfaInput input, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(input, cancellationToken);
        var hash = OpaqueTokenSecret.Hash(input.ChallengeToken!);
        var accountId = await challenges.FindAccountIdAsync(hash, cancellationToken);
        if (accountId is not { } id)
        {
            return Result<MfaEnrollmentOutput>.Failure(MfaErrors.InvalidChallenge);
        }

        await using var transaction = await transactions.LockAccountAsync(id, cancellationToken);
        var challenge = await challenges.FindAsync(hash, cancellationToken);
        var account = await accounts.GetAsync(id, cancellationToken);
        if (challenge is null || !challenge.IsUsable(clock.GetUtcNow()) || account is not { Role: "admin", Status: "active" })
        {
            return Result<MfaEnrollmentOutput>.Failure(MfaErrors.InvalidChallenge);
        }

        if (await credentials.HasTwoFactorAsync(id, cancellationToken))
        {
            return Result<MfaEnrollmentOutput>.Failure(MfaErrors.AlreadyEnrolled);
        }

        var secret = challenge.EnrollmentStarted
            ? await authenticator.GetKeyAsync(id, cancellationToken)
            : await authenticator.ResetKeyAsync(id, cancellationToken);
        if (string.IsNullOrEmpty(secret))
        {
            return Result<MfaEnrollmentOutput>.Failure(MfaErrors.InvalidChallenge);
        }

        challenge.StartEnrollment();
        await unitOfWork.CommitAsync(cancellationToken);
        await transaction.CommitAsync(CancellationToken.None);

        var label = Uri.EscapeDataString(account.Email);
        var uri = $"otpauth://totp/{Issuer}:{label}?secret={Uri.EscapeDataString(secret)}&issuer={Issuer}";
        return Result<MfaEnrollmentOutput>.Success(new(uri, secret));
    }
}
