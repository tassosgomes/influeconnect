using FluentValidation;
using InflueConnect.Accounts.Application.Common;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Domain.SeedWork;
using InflueConnect.Accounts.Domain.ValueObjects;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.SaveAdvertiserProfile;

public sealed class SaveAdvertiserProfile(
    IAccountRepository accounts,
    IAdvertiserSegmentQueries segments,
    AdvertiserProfileReader profileReader,
    IAccountTransactions transactions,
    IAccountsUnitOfWork unitOfWork,
    IValidator<SaveAdvertiserProfileRequest> validator) : ISaveAdvertiserProfile
{
    public async Task<Result<AdvertiserProfileOutput>> ExecuteAsync(
        SaveAdvertiserProfileInput input, CancellationToken cancellationToken)
    {
        var current = await accounts.FindByIdWithTermsAsync(input.AccountId, cancellationToken);
        if (current is null)
        {
            return Result.Failure<AdvertiserProfileOutput>(SessionErrors.Unauthenticated);
        }

        if (current.Role != "advertiser")
        {
            return Result.Failure<AdvertiserProfileOutput>(Error.Forbidden(
                "ACCOUNTS_NOT_ADVERTISER", "Only advertisers can save an advertiser profile."));
        }

        await validator.ValidateAndThrowAsync(input.Request, cancellationToken);
        var segment = await segments.FindActiveAsync(input.Request.SegmentId!, cancellationToken);
        if (segment is null)
        {
            return Result.Failure<AdvertiserProfileOutput>(Error.BusinessRule(
                "ACCOUNTS_SEGMENT_NOT_AVAILABLE", "Select an available advertiser segment."));
        }

        var selection = input.Request.TargetRegion!;
        var region = TargetRegion.Create(selection.Scope, selection.StateCode, selection.MunicipalityCode);
        var label = await profileReader.GetRegionLabelAsync(region.StateCode, region.MunicipalityCode, cancellationToken);
        if (label is null)
        {
            return Result.Failure<AdvertiserProfileOutput>(Error.BusinessRule(
                "ACCOUNTS_REGION_INVALID", "Select a valid target region."));
        }

        await using var transaction = await transactions.LockAccountAsync(input.AccountId, cancellationToken);
        var account = await accounts.GetAsync(input.AccountId, cancellationToken);
        if (account.Status == "suspended")
        {
            return Result.Failure<AdvertiserProfileOutput>(SessionErrors.Suspended);
        }

        var profile = account.SaveAdvertiserProfile(segment.Id, region);
        await unitOfWork.CommitAsync(cancellationToken);
        await transaction.CommitAsync(CancellationToken.None);
        return Result.Success(AdvertiserProfileOutput.FromProfile(profile, segment, label));
    }
}
