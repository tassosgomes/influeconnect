using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.Interfaces;

public interface IShowcasePhotoProcessor
{
    Task<Result<byte[]>> ProcessAsync(byte[] input, PhotoCrop crop, CancellationToken cancellationToken);
}
