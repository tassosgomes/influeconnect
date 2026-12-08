using InflueConnect.Creators.Application.Interfaces;
using InflueConnect.SharedKernel.Results;
using SkiaSharp;

namespace InflueConnect.Creators.Infra.Photos;

public sealed class ShowcasePhotoProcessor : IShowcasePhotoProcessor, IDisposable
{
    private readonly SemaphoreSlim _processing = new(2);

    public async Task<Result<byte[]>> ProcessAsync(byte[] input, PhotoCrop crop, CancellationToken cancellationToken)
    {
        await _processing.WaitAsync(cancellationToken);
        try
        {
            return EncodeCrop(input, crop);
        }
        finally
        {
            _processing.Release();
        }
    }

    public void Dispose() => _processing.Dispose();

    private static Result<byte[]> EncodeCrop(byte[] input, PhotoCrop crop)
    {
        using var data = SKData.CreateCopy(input);
        using var codec = SKCodec.Create(data);
        if (codec is null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg
            or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp))
        {
            return Result.Failure<byte[]>(ShowcasePhotoRules.Unsupported);
        }

        var size = codec.Info.Size;
        if ((long)size.Width * size.Height > ShowcasePhotoRules.MaximumPixels)
        {
            return Result.Failure<byte[]>(ShowcasePhotoRules.TooLarge);
        }

        if (Math.Min(size.Width, size.Height) < ShowcasePhotoRules.MinimumSide)
        {
            return Result.Failure<byte[]>(ShowcasePhotoRules.TooSmall);
        }

        var transposed = codec.EncodedOrigin is >= SKEncodedOrigin.LeftTop and <= SKEncodedOrigin.LeftBottom;
        var width = transposed ? size.Height : size.Width;
        var height = transposed ? size.Width : size.Height;
        if (crop.Size < ShowcasePhotoRules.MinimumSide || crop.X < 0 || crop.Y < 0
            || crop.X > width - crop.Size || crop.Y > height - crop.Size)
        {
            return Result.Failure<byte[]>(ShowcasePhotoRules.InvalidCrop);
        }

        using var decoded = new SKBitmap(new SKImageInfo(size.Width, size.Height, SKColorType.Rgba8888));
        if (codec.GetPixels(decoded.Info, decoded.GetPixels()) != SKCodecResult.Success)
        {
            return Result.Failure<byte[]>(ShowcasePhotoRules.Unsupported);
        }

        return DrawCrop(decoded, crop, codec.EncodedOrigin);
    }

    private static Result<byte[]> DrawCrop(SKBitmap decoded, PhotoCrop crop, SKEncodedOrigin origin)
    {
        var side = Math.Min(crop.Size, ShowcasePhotoRules.MaximumOutputSide);
        using var cropped = new SKBitmap(new SKImageInfo(side, side, SKColorType.Rgba8888));
        using var canvas = new SKCanvas(cropped);
        canvas.Clear(SKColors.Transparent);
        var scale = (float)side / crop.Size;
        canvas.Scale(scale);
        canvas.Translate(-crop.X, -crop.Y);
        canvas.Concat(Orientation(origin, decoded.Width, decoded.Height));
        using var pixels = SKImage.FromBitmap(decoded);
        canvas.DrawImage(pixels, 0, 0, new SKSamplingOptions(SKFilterMode.Linear));
        canvas.Flush();

        using var webp = cropped.Encode(SKEncodedImageFormat.Webp, quality: 85);
        return webp is null
            ? Result.Failure<byte[]>(ShowcasePhotoRules.Unsupported)
            : Result.Success(webp.ToArray());
    }

    // Encoded coordinates to the top-left, upright coordinates used by the browser.
    private static SKMatrix Orientation(SKEncodedOrigin origin, int w, int h) => origin switch
    {
        SKEncodedOrigin.TopRight => new(-1, 0, w, 0, 1, 0, 0, 0, 1),
        SKEncodedOrigin.BottomRight => new(-1, 0, w, 0, -1, h, 0, 0, 1),
        SKEncodedOrigin.BottomLeft => new(1, 0, 0, 0, -1, h, 0, 0, 1),
        SKEncodedOrigin.LeftTop => new(0, 1, 0, 1, 0, 0, 0, 0, 1),
        SKEncodedOrigin.RightTop => new(0, -1, h, 1, 0, 0, 0, 0, 1),
        SKEncodedOrigin.RightBottom => new(0, -1, h, -1, 0, w, 0, 0, 1),
        SKEncodedOrigin.LeftBottom => new(0, 1, 0, -1, 0, w, 0, 0, 1),
        _ => SKMatrix.Identity
    };
}
