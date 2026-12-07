using System.Buffers.Binary;
using SkiaSharp;

namespace InflueConnect.EndToEndTests.Creators;

internal static class PhotoTestDataGenerator
{
    public static byte[] Image(SKEncodedImageFormat format, int width = 500, int height = 640)
    {
        using var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Red);
        using var paint = new SKPaint { Color = SKColors.Blue };
        canvas.DrawRect(new SKRect(width / 2f, 0, width, height), paint);
        using var data = bitmap.Encode(format, 90);
        return data.ToArray();
    }

    public static byte[] OrientedJpeg()
    {
        // Little-endian EXIF with orientation 6 and an IFD containing GPS latitude.
        byte[] exif = [
            0x45, 0x78, 0x69, 0x66, 0, 0, 0x49, 0x49, 42, 0, 8, 0, 0, 0,
            2, 0,
            0x12, 0x01, 3, 0, 1, 0, 0, 0, 6, 0, 0, 0,
            0x25, 0x88, 4, 0, 1, 0, 0, 0, 38, 0, 0, 0,
            0, 0, 0, 0,
            2, 0,
            1, 0, 2, 0, 2, 0, 0, 0, 78, 0, 0, 0,
            2, 0, 5, 0, 3, 0, 0, 0, 68, 0, 0, 0,
            0, 0, 0, 0,
            12, 0, 0, 0, 1, 0, 0, 0, 34, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0
        ];
        var xmp = "http://ns.adobe.com/xap/1.0/\0<x:xmpmeta xmlns:x='adobe:ns:meta/'/>"u8;
        var jpeg = Image(SKEncodedImageFormat.Jpeg, 800, 540);
        using var output = new MemoryStream();
        output.Write(jpeg.AsSpan(0, 2));
        WriteApp1(output, exif);
        WriteApp1(output, xmp);
        output.Write(jpeg.AsSpan(2));
        return output.ToArray();
    }

    private static void WriteApp1(Stream output, ReadOnlySpan<byte> payload)
    {
        Span<byte> header = [0xff, 0xe1, 0, 0];
        BinaryPrimitives.WriteUInt16BigEndian(header[2..], (ushort)(payload.Length + 2));
        output.Write(header);
        output.Write(payload);
    }
}
