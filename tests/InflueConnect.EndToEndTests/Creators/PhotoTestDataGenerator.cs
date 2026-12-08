using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using SkiaSharp;

namespace InflueConnect.EndToEndTests.Creators;

internal static class PhotoTestDataGenerator
{
    private static readonly uint[] CrcTable = BuildCrcTable();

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

    public static byte[] SolidPng(int width, int height)
    {
        using var output = new MemoryStream();
        output.Write([137, 80, 78, 71, 13, 10, 26, 10]);

        Span<byte> ihdr = stackalloc byte[13];
        BinaryPrimitives.WriteInt32BigEndian(ihdr[..4], width);
        BinaryPrimitives.WriteInt32BigEndian(ihdr[4..8], height);
        ihdr[8] = 1; // 1-bit grayscale keeps multi-megapixel test fixtures a few kilobytes.
        WritePngChunk(output, "IHDR", ihdr);

        using var idat = new MemoryStream();
        using (var zlib = new ZLibStream(idat, CompressionLevel.Optimal, leaveOpen: true))
        {
            var row = new byte[1 + ((width + 7) / 8)];
            for (var y = 0; y < height; y++)
            {
                zlib.Write(row);
            }
        }

        WritePngChunk(output, "IDAT", idat.ToArray());
        WritePngChunk(output, "IEND", []);
        return output.ToArray();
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

    private static void WritePngChunk(Stream output, string type, ReadOnlySpan<byte> data)
    {
        Span<byte> intBuffer = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(intBuffer, data.Length);
        output.Write(intBuffer);
        Span<byte> typeBytes = stackalloc byte[4];
        Encoding.ASCII.GetBytes(type, typeBytes);
        output.Write(typeBytes);
        output.Write(data);
        var crc = UpdateCrc(UpdateCrc(0xFFFF_FFFFu, typeBytes), data) ^ 0xFFFF_FFFFu;
        BinaryPrimitives.WriteUInt32BigEndian(intBuffer, crc);
        output.Write(intBuffer);
    }

    private static uint UpdateCrc(uint crc, ReadOnlySpan<byte> bytes)
    {
        foreach (var value in bytes)
        {
            crc = CrcTable[(crc ^ value) & 0xFF] ^ (crc >> 8);
        }

        return crc;
    }

    private static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            var c = n;
            for (var k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? 0xEDB8_8320u ^ (c >> 1) : c >> 1;
            }

            table[n] = c;
        }

        return table;
    }
}
