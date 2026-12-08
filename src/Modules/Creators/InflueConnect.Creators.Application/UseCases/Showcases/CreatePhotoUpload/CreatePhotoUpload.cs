using InflueConnect.Creators.Application.Common;
using InflueConnect.Creators.Application.Interfaces;
using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.Creators.Domain.Entities;
using InflueConnect.Creators.Domain.Repositories;
using InflueConnect.Creators.Domain.SeedWork;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.CreatePhotoUpload;

public sealed class CreatePhotoUpload(
    IShowcaseRepository showcases, IPhotoUploadRepository uploads, ICreatorsUnitOfWork unitOfWork,
    IShowcasePhotoStorage storage, TimeProvider clock) : ICreatePhotoUpload
{
    public async Task<Result<PhotoUploadOutput>> ExecuteAsync(
        CreatePhotoUploadInput input, CancellationToken cancellationToken)
    {
        if (!ShowcasePhotoRules.Supports(input.ContentType))
        {
            return Reject(ShowcasePhotoRules.Unsupported);
        }

        if (input.SizeInBytes is < 1 or > ShowcasePhotoRules.MaxBytes)
        {
            return Reject(ShowcasePhotoRules.TooLarge);
        }

        var showcase = await showcases.FindByAccountIdAsync(input.AccountId, cancellationToken);
        if (showcase is null)
        {
            return Reject(ShowcaseErrors.NotFound);
        }

        var upload = PhotoUpload.Create(showcase.Id, input.ContentType, input.SizeInBytes, clock.GetShowcaseTimestamp());
        string url;
        try
        {
            url = storage.CreateUploadUrl(upload.Key, upload.ContentType, upload.SizeInBytes, upload.ExpiresAt);
        }
        catch (PhotoStorageException)
        {
            CreatorsTelemetry.RecordPhotoUpload(CreatorsTelemetry.AuthorizeStage, CreatorsTelemetry.StorageErrorResult);
            throw;
        }

        uploads.Add(upload);
        await unitOfWork.CommitAsync(cancellationToken);
        CreatorsTelemetry.RecordPhotoUpload(CreatorsTelemetry.AuthorizeStage, CreatorsTelemetry.SuccessResult);
        return Result.Success(new PhotoUploadOutput(upload.Id, url,
            new Dictionary<string, string>(StringComparer.Ordinal) { ["Content-Type"] = input.ContentType },
            upload.ExpiresAt));
    }

    private static Result<PhotoUploadOutput> Reject(Error error)
    {
        CreatorsTelemetry.RecordPhotoUploadError(CreatorsTelemetry.AuthorizeStage, error);
        return Result.Failure<PhotoUploadOutput>(error);
    }
}
