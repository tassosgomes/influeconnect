using FluentValidation;
using InflueConnect.Accounts.Application.Common;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.Logout;

public sealed class Logout(
    IValidator<RefreshTokenInput> validator,
    IAccountTransactions transactions,
    IRefreshTokens tokens,
    TimeProvider clock) : ILogout
{
    public async Task<Result> ExecuteAsync(LogoutInput input, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(input.Token, cancellationToken);
        await using var transaction = await transactions.LockAccountAsync(input.AccountId, cancellationToken);
        var token = await tokens.FindAsync(OpaqueTokenSecret.Hash(input.Token.RefreshToken!), cancellationToken);
        if (token?.AccountId == input.AccountId)
        {
            // A device still owns its family when its refresh raced with this logout.
            await tokens.RevokeFamilyAsync(token.FamilyId, clock.GetUtcNow(), cancellationToken);
            await transaction.CommitAsync(CancellationToken.None);
        }

        return Result.Success();
    }
}
