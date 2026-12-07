using InflueConnect.Creators.Application.Interfaces;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.EndToEndTests.Creators;

internal sealed class PhotoProcessingPause(IShowcasePhotoProcessor inner) : IShowcasePhotoProcessor
{
    public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public async Task<Result<byte[]>> ProcessAsync(byte[] input, PhotoCrop crop, CancellationToken cancellationToken)
    {
        Entered.TrySetResult();
        await Release.Task.WaitAsync(cancellationToken);
        return await inner.ProcessAsync(input, crop, cancellationToken);
    }
}
