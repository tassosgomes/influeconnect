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
            return Result.Failure<PhotoUploadOutput>(ShowcasePhotoRules.Unsupported);
        }

        if (input.SizeInBytes is < 1 or > ShowcasePhotoRules.MaxBytes)
        {
            return Result.Failure<PhotoUploadOutput>(ShowcasePhotoRules.TooLarge);
        }

        var showcase = await showcases.FindByAccountIdAsync(input.AccountId, cancellationToken);
        if (showcase is null)
        {
            return Result.Failure<PhotoUploadOutput>(ShowcaseErrors.NotFound);
        }

        var upload = PhotoUpload.Create(showcase.Id, input.ContentType, input.SizeInBytes, clock.GetShowcaseTimestamp());
        var url = storage.CreateUploadUrl(upload.Key, upload.ContentType, upload.SizeInBytes, upload.ExpiresAt);
        uploads.Add(upload);
        await unitOfWork.CommitAsync(cancellationToken);
        return Result.Success(new PhotoUploadOutput(upload.Id, url,
            new Dictionary<string, string>(StringComparer.Ordinal) { ["Content-Type"] = input.ContentType },
            upload.ExpiresAt));
    }
}
