using FluentValidation;
using InflueConnect.Accounts.Application.Common;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Domain.SeedWork;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.RefreshSession;

public sealed class RefreshSession(
    IValidator<RefreshTokenInput> validator,
    IAccountTransactions transactions,
    IAccountRepository accounts,
    IRefreshTokens tokens,
    IAccountsUnitOfWork unitOfWork,
    SessionIssuer sessions,
    TimeProvider clock) : IRefreshSession
{
    public async Task<Result<SessionOutput>> ExecuteAsync(RefreshTokenInput input, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(input, cancellationToken);
        var hash = OpaqueTokenSecret.Hash(input.RefreshToken!);
        var accountId = await tokens.FindAccountIdAsync(hash, cancellationToken);
        if (accountId is null)
        {
            return Result<SessionOutput>.Failure(SessionErrors.InvalidRefreshToken);
        }

        await using var transaction = await transactions.LockAccountAsync(accountId.Value, cancellationToken);
        var token = await tokens.FindAsync(hash, cancellationToken);
        var now = clock.GetUtcNow();
        if (token?.UsedAt is not null)
        {
            await tokens.RevokeFamilyAsync(token.FamilyId, now, cancellationToken);
            await transaction.CommitAsync(CancellationToken.None);
            return Result<SessionOutput>.Failure(SessionErrors.InvalidRefreshToken);
        }

        var secret = "rt_" + OpaqueTokenSecret.Create();
        var replacement = token?.TryRotate(OpaqueTokenSecret.Hash(secret), now);
        if (replacement is null)
        {
            return Result<SessionOutput>.Failure(SessionErrors.InvalidRefreshToken);
        }

        var account = await accounts.GetAsync(accountId.Value, cancellationToken);
        if (account.Status == "suspended")
        {
            return Result<SessionOutput>.Failure(SessionErrors.Suspended);
        }

        var output = sessions.Issue(account, replacement, secret);
        tokens.Add(replacement);
        await unitOfWork.CommitAsync(cancellationToken);
        await transaction.CommitAsync(CancellationToken.None);
        return Result<SessionOutput>.Success(output);
    }
}
