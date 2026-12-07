using InflueConnect.Creators.Application.Common;
using InflueConnect.Creators.Application.Interfaces;
using InflueConnect.Creators.Application.UseCases.Showcases.Common;
using InflueConnect.Creators.Domain.Entities;
using InflueConnect.Creators.Domain.Repositories;
using InflueConnect.Creators.Domain.SeedWork;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.ApplyShowcasePhoto;

public sealed class ApplyShowcasePhoto(
    IShowcaseRepository showcases, IPhotoUploadRepository uploads, ICreatorsUnitOfWork unitOfWork,
    IShowcasePhotoStorage storage, IShowcasePhotoProcessor processor, TimeProvider clock,
    ShowcaseOutputReader outputReader) : IApplyShowcasePhoto
{
    public async Task<Result<ShowcaseOutput>> ExecuteAsync(
        ApplyShowcasePhotoInput input, CancellationToken cancellationToken)
    {
        if (input.Crop.X < 0 || input.Crop.Y < 0 || input.Crop.Size < 1)
        {
            return Reject(Error.Validation("CREATORS_VALIDATION_ERROR", "The photo crop is invalid."));
        }

        var showcase = await showcases.FindByAccountIdAsync(input.AccountId, cancellationToken);
        if (showcase is null)
        {
            return Reject(ShowcaseErrors.NotFound);
        }

        var upload = await uploads.FindAsync(showcase.Id, input.UploadId, cancellationToken);
        if (upload is null || !upload.IsAvailable(clock.GetShowcaseTimestamp()))
        {
            return Reject(ShowcasePhotoRules.Unavailable);
        }

        if (input.Crop.Size < ShowcasePhotoRules.MinimumSide)
        {
            return Reject(ShowcasePhotoRules.InvalidCrop);
        }

        var photo = await ProcessAsync(upload, input.Crop, cancellationToken);
        if (photo.IsFailure)
        {
            if (IsDefinitiveFileError(photo.Error))
            {
                await ConsumeFailedUploadAsync(showcase.Id, upload.Id, cancellationToken);
            }

            return Reject(photo.Error);
        }

        var attempt = PhotoAttempt.Create(upload.Id);
        uploads.AddAttempt(attempt);
        await unitOfWork.CommitAsync(cancellationToken);
        await WriteAttemptAsync(attempt, photo.Value, cancellationToken);

        // If the commit outcome is uncertain, the durable attempt lets the sweeper reconcile it
        // against the active photo. Deleting it here could remove a photo that was committed.
        var applied = await ApplyAsync(input, attempt, cancellationToken);
        if (applied.IsFailure)
        {
            await DeleteRejectedAttemptAsync(attempt);
            return Reject(applied.Error);
        }

        CreatorsTelemetry.RecordPhotoUpload(CreatorsTelemetry.ApplyStage, CreatorsTelemetry.SuccessResult);
        return Result.Success(await outputReader.ReadAsync(applied.Value, cancellationToken));
    }

    private static Result<ShowcaseOutput> Reject(Error error)
    {
        CreatorsTelemetry.RecordPhotoUploadError(CreatorsTelemetry.ApplyStage, error);
        return Result.Failure<ShowcaseOutput>(error);
    }

    private static bool IsDefinitiveFileError(Error error) =>
        error == ShowcasePhotoRules.Unsupported
        || error == ShowcasePhotoRules.TooLarge
        || error == ShowcasePhotoRules.TooSmall;

    private async Task ConsumeFailedUploadAsync(
        Guid showcaseId, Guid uploadId, CancellationToken cancellationToken)
    {
        var tracked = await uploads.FindForUpdateAsync(showcaseId, uploadId, cancellationToken);
        var now = clock.GetShowcaseTimestamp();
        if (tracked is null || !tracked.IsAvailable(now))
        {
            return;
        }

        tracked.MarkUsed(now);
        await unitOfWork.CommitAsync(cancellationToken);
    }

    private async Task<Result<byte[]>> ProcessAsync(
        PhotoUpload upload, PhotoCrop crop, CancellationToken cancellationToken)
    {
        byte[]? data;
        try
        {
            data = await storage.ReadAsync(upload.Key, ShowcasePhotoRules.MaxBytes + 1, cancellationToken);
        }
        catch (PhotoStorageException)
        {
            CreatorsTelemetry.RecordPhotoUpload(CreatorsTelemetry.ApplyStage, CreatorsTelemetry.StorageErrorResult);
            throw;
        }

        if (data is null)
        {
            return Result.Failure<byte[]>(ShowcasePhotoRules.Unavailable);
        }

        return data.Length > upload.SizeInBytes
            ? Result.Failure<byte[]>(ShowcasePhotoRules.TooLarge)
            : await processor.ProcessAsync(data, crop, cancellationToken);
    }

    private async Task WriteAttemptAsync(PhotoAttempt attempt, byte[] photo, CancellationToken cancellationToken)
    {
        try
        {
            await storage.WriteAsync(attempt.Key, photo, cancellationToken);
        }
        catch (PhotoStorageException)
        {
            CreatorsTelemetry.RecordPhotoUpload(CreatorsTelemetry.ApplyStage, CreatorsTelemetry.StorageErrorResult);
            throw;
        }
    }

    private async Task DeleteRejectedAttemptAsync(PhotoAttempt attempt)
    {
        try
        {
            await storage.DeleteAsync(attempt.Key, CancellationToken.None);
        }
        catch (PhotoStorageException)
        {
            // The sweeper can retry using the registered key.
        }
    }

    private async Task<Result<Showcase>> ApplyAsync(
        ApplyShowcasePhotoInput input, PhotoAttempt attempt, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.LockShowcaseAsync(input.AccountId, cancellationToken);
        var showcase = await showcases.FindForUpdateAsync(input.AccountId, cancellationToken);
        if (showcase is null)
        {
            return Result.Failure<Showcase>(ShowcasePhotoRules.Unavailable);
        }

        var upload = await uploads.FindForUpdateAsync(showcase.Id, input.UploadId, cancellationToken);
        var now = clock.GetShowcaseTimestamp();
        if (upload is null || !upload.IsAvailable(now))
        {
            return Result.Failure<Showcase>(ShowcasePhotoRules.Unavailable);
        }

        var applied = showcase.ApplyPhoto(attempt, upload, now);
        if (applied.IsFailure)
        {
            return Result.Failure<Showcase>(applied.Error);
        }

        await unitOfWork.CommitAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success(showcase);
    }
}
