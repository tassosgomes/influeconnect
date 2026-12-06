using FluentValidation;
using FluentValidation.Results;
using InflueConnect.Accounts.Application.Common;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Domain.Entities;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Domain.SeedWork;
using InflueConnect.Accounts.Domain.ValueObjects;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.RegisterAccount;

public sealed class RegisterAccount(
    IValidator<RegisterAccountInput> validator,
    IAccountRepository accounts,
    ITermsVersions termsVersions,
    IPasswordCredentials credentials,
    IAccountTransactions transactions,
    IAccountsUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRegisterAccount
{
    public async Task<Result> ExecuteAsync(RegisterAccountInput input, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(input, cancellationToken);

        if (input.IsAdult != true)
        {
            return Result.Failure(Error.BusinessRule("ACCOUNTS_ADULT_DECLARATION_REQUIRED", "Declare that you are at least 18."));
        }

        var terms = await termsVersions.GetCurrentAsync(cancellationToken);
        if (input.AcceptedTermsVersion != terms.Version)
        {
            return Result.Failure(Error.BusinessRule("ACCOUNTS_TERMS_VERSION_OUTDATED", "Accept the current terms."));
        }

        var email = Account.NormalizeEmail(input.Email!);
        var password = input.Password!;
        if (!PasswordPolicy.IsSatisfiedBy(password, email))
        {
            return Result.Failure(Error.BusinessRule("ACCOUNTS_PASSWORD_POLICY", "Use at least eight characters and a password different from your email."));
        }

        // Perform the same password hashing work even if the address is already registered.
        var hash = credentials.HashPassword(password);
        await using var transaction = await transactions.LockEmailAsync(email, cancellationToken);
        var existing = await accounts.FindByEmailAsync(email, cancellationToken);
        if (existing is null)
        {
            var account = Account.Register(new(input.Role!, input.Name!, email, terms.Version), timeProvider.GetUtcNow());
            accounts.Add(account);
            if (!await credentials.TryCreateAsync(account.Id, email, hash, cancellationToken))
            {
                // Leaving without commit rolls back the transaction, so no account or event is kept.
                throw new ValidationException([new ValidationFailure("email", "Provide a valid email address.")]);
            }
        }
        else
        {
            existing.RecordExistingEmailRegistration();
        }

        await unitOfWork.CommitAsync(cancellationToken);
        await transaction.CommitAsync(CancellationToken.None);

        if (existing is null)
        {
            AccountsTelemetry.Signups.Add(1, new("role", input.Role), new("method", "password"));
        }

        return Result.Success();
    }
}
