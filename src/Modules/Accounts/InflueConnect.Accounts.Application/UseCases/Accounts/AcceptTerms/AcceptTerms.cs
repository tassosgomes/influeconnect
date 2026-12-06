using FluentValidation;
using InflueConnect.Accounts.Application.Common;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Domain.SeedWork;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.AcceptTerms;

public sealed class AcceptTerms(
    IValidator<AcceptTermsRequest> validator,
    IAccountRepository accounts,
    ITermsVersions terms,
    IAccountTransactions transactions,
    IAccountsUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IAcceptTerms
{
    public async Task<Result> ExecuteAsync(AcceptTermsInput input, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(input.Request, cancellationToken);

        await using var transaction = await transactions.LockAccountAsync(input.AccountId, cancellationToken);
        var account = await accounts.FindTrackedWithTermsAsync(input.AccountId, cancellationToken);
        if (account is null)
        {
            return Result.Failure(SessionErrors.Unauthenticated);
        }

        if (account.Status == "suspended")
        {
            return Result.Failure(SessionErrors.Suspended);
        }

        var current = await terms.GetCurrentAsync(cancellationToken);
        if (input.Request.Version != current.Version)
        {
            return Result.Failure(SignupErrors.TermsVersionOutdated);
        }

        account.AcceptTerms(current.Version, timeProvider.GetUtcNow());
        await unitOfWork.CommitAsync(cancellationToken);
        await transaction.CommitAsync(CancellationToken.None);
        return Result.Success();
    }
}
