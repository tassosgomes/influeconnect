using FluentValidation;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Domain.Entities;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Domain.SeedWork;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.ProvisionAdmin;

public sealed class ProvisionAdmin(
    IValidator<ProvisionAdminInput> validator,
    IAccountRepository accounts,
    IAccountTransactions transactions,
    ITermsVersions termsVersions,
    IPasswordCredentials credentials,
    IAccountsUnitOfWork unitOfWork,
    TimeProvider clock) : IProvisionAdmin
{
    public async Task<Result> ExecuteAsync(ProvisionAdminInput input, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(input, cancellationToken);
        var email = Account.NormalizeEmail(input.Email);
        await using var transaction = await transactions.LockEmailAsync(email, cancellationToken);
        if (await accounts.FindIdByEmailAsync(email, cancellationToken) is not null)
        {
            return Result.Failure(Error.Conflict("ACCOUNTS_EMAIL_ALREADY_REGISTERED", "The address is already registered."));
        }

        var terms = await termsVersions.GetCurrentAsync(cancellationToken);
        var account = Account.ProvisionAdmin(input.Name, email, terms, clock.GetUtcNow());
        accounts.Add(account);
        if (!await credentials.TryCreateConfirmedWithoutPasswordAsync(account.Id, email, cancellationToken))
        {
            return Result.Failure(Error.BusinessRule("ACCOUNTS_CREDENTIAL_REJECTED", "The credential could not be created."));
        }

        await unitOfWork.CommitAsync(cancellationToken);
        await transaction.CommitAsync(CancellationToken.None);
        return Result.Success();
    }
}
