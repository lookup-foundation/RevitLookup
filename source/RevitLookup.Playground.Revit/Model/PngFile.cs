// Copyright (c) Lookup Foundation and Contributors
// 
// Permission to use, copy, modify, and distribute this software in
// object code form for any purpose and without fee is hereby granted,
// provided that the above copyright notice appears in all copies and
// that both that copyright notice and the limited warranty and
// restricted rights notice below appear in all supporting
// documentation.
// 
// THIS PROGRAM IS PROVIDED "AS IS" AND WITH ALL FAULTS.
// NO IMPLIED WARRANTY OF MERCHANTABILITY OR FITNESS FOR A PARTICULAR USE IS PROVIDED.
// THERE IS NO GUARANTEE THAT THE OPERATION OF THE PROGRAM WILL BE
// UNINTERRUPTED OR ERROR FREE.

using System.Buffers.Binary;
using System.IO.Compression;

namespace RevitLookup.Playground.Revit.Model;

/// <summary>
///     Creates files in the format <see href="https://www.w3.org/TR/png-3/">PNG</see>.
/// </summary>
internal static class PngFile
{
    private const uint ChecksumPolynomial = 0xEDB88320;
    private const int BytesPerPixel = 4;

    /// <summary>
    ///     Creates a file.
    /// </summary>
    /// <param name="width">The number of pixels in a row.</param>
    /// <param name="height">The number of rows.</param>
    /// <param name="getColor">The function that returns the color <c>0xAARRGGBB</c> of a point. The coordinates of the point are between 0 and 1.</param>
    /// <returns>The bytes of the file.</returns>
    public static byte[] Create(int width, int height, Func<double, double, uint> getColor)
    {
        using var file = new MemoryStream();
        file.Write([0x89, (byte)'P', (byte)'N', (byte)'G', (byte)'\r', (byte)'\n', 0x1A, (byte)'\n']);

        // Eight bits for each of the channels red, green, blue, and alpha
        Span<byte> header = stackalloc byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header[4..], height);
        header[8] = 8;
        header[9] = 6;

        WriteChunk(file, "IHDR"u8, header);
        WriteChunk(file, "IDAT"u8, CompressPixels(width, height, getColor));
        WriteChunk(file, "IEND"u8, []);

        return file.ToArray();
    }

    private static byte[] CompressPixels(int width, int height, Func<double, double, uint> getColor)
    {
        using var pixels = new MemoryStream();

        using (var compression = new ZLibStream(pixels, CompressionLevel.Optimal, leaveOpen: true))
        {
            // The first byte of a row is the number of its filter, and 0 is a row without a filter
            var row = new byte[1 + width * BytesPerPixel];

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var color = getColor.Invoke((x + 0.5) / width, (y + 0.5) / height);
                    BinaryPrimitives.WriteUInt32BigEndian(row.AsSpan(1 + x * BytesPerPixel), uint.RotateLeft(color, 8));
                }

                compression.Write(row);
            }
        }

        return pixels.ToArray();
    }

    private static void WriteChunk(MemoryStream file, ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        Span<byte> number = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
        file.Write(number);
        file.Write(type);
        file.Write(data);

        BinaryPrimitives.WriteUInt32BigEndian(number, ~UpdateChecksum(UpdateChecksum(uint.MaxValue, type), data));
        file.Write(number);
    }

    private static uint UpdateChecksum(uint checksum, ReadOnlySpan<byte> data)
    {
        foreach (var value in data)
        {
            checksum ^= value;

            for (var bit = 0; bit < 8; bit++)
            {
                checksum = (checksum & 1) == 0 ? checksum >> 1 : (checksum >> 1) ^ ChecksumPolynomial;
            }
        }

        return checksum;
    }
}
