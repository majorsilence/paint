// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using System.Buffers.Binary;
using SkiaSharp;

namespace PaintApp.Core;

public enum ImageFileFormat { Bmp, MonochromeBmp, Png, Jpeg }

/// <summary>Reads BMP, PNG, JPEG and GIF; writes BMP, PNG and JPEG.</summary>
public static class ImageCodec
{
    public static ImageFileFormat FormatFor (string fileName, bool monochrome)
        => Path.GetExtension (fileName).ToLowerInvariant () switch {
            ".png" => ImageFileFormat.Png,
            ".jpg" or ".jpeg" => ImageFileFormat.Jpeg,
            _ => monochrome ? ImageFileFormat.MonochromeBmp : ImageFileFormat.Bmp,
        };

    /// <summary>Decodes a picture. Transparent areas come out white, as there is no alpha here.</summary>
    /// <exception cref="InvalidDataException">The data is not a picture this app can read.</exception>
    public static SKBitmap Load (Stream stream)
    {
        // Browser and mobile streams cannot seek, which the decoder needs.
        var buffer = new MemoryStream ();
        stream.CopyTo (buffer);
        buffer.Position = 0;

        using var codec = SKCodec.Create (buffer) ?? throw new InvalidDataException ("This is not a picture file that Paint can read.");

        if (codec.Info.Width > Bitmaps.MaxSide || codec.Info.Height > Bitmaps.MaxSide)
            throw new InvalidDataException ($"The picture is larger than {Bitmaps.MaxSide} pixels on a side.");

        using var decoded = SKBitmap.Decode (codec) ?? throw new InvalidDataException ("The picture file is damaged.");
        var result = Bitmaps.Create (decoded.Width, decoded.Height, SKColors.White);
        using var canvas = new SKCanvas (result);
        canvas.DrawBitmap (decoded, 0, 0, SKSamplingOptions.Default);
        return result;
    }

    public static void Save (SKBitmap bitmap, Stream stream, ImageFileFormat format)
    {
        switch (format) {
            case ImageFileFormat.Bmp:
                WriteBmp (bitmap, stream, 24);
                break;
            case ImageFileFormat.MonochromeBmp:
                WriteBmp (bitmap, stream, 1);
                break;
            default:
                // Skia cannot encode BMP, but does these.
                using (var data = bitmap.Encode (format == ImageFileFormat.Png ? SKEncodedImageFormat.Png : SKEncodedImageFormat.Jpeg, 95))
                    data.SaveTo (stream);
                break;
        }
    }

    // An uncompressed, bottom-up Windows bitmap: file header, BITMAPINFOHEADER, palette, pixels.
    private static void WriteBmp (SKBitmap bitmap, Stream stream, int bitsPerPixel)
    {
        int width = bitmap.Width, height = bitmap.Height;
        var paletteSize = bitsPerPixel == 1 ? 8 : 0;
        var rowSize = (width * bitsPerPixel + 31) / 32 * 4;
        var offset = 14 + 40 + paletteSize;
        var header = new byte[offset];
        var span = header.AsSpan ();

        header[0] = (byte) 'B';
        header[1] = (byte) 'M';
        BinaryPrimitives.WriteInt32LittleEndian (span[2..], offset + rowSize * height);
        BinaryPrimitives.WriteInt32LittleEndian (span[10..], offset);
        BinaryPrimitives.WriteInt32LittleEndian (span[14..], 40);
        BinaryPrimitives.WriteInt32LittleEndian (span[18..], width);
        BinaryPrimitives.WriteInt32LittleEndian (span[22..], height);
        BinaryPrimitives.WriteInt16LittleEndian (span[26..], 1);
        BinaryPrimitives.WriteInt16LittleEndian (span[28..], (short) bitsPerPixel);
        BinaryPrimitives.WriteInt32LittleEndian (span[34..], rowSize * height);
        BinaryPrimitives.WriteInt32LittleEndian (span[38..], 2835);   // 72 dpi
        BinaryPrimitives.WriteInt32LittleEndian (span[42..], 2835);

        // The monochrome palette: entry 0 black (already zero), entry 1 white.
        if (paletteSize > 0)
            header.AsSpan (58, 3).Fill (255);

        stream.Write (header);

        var pixels = Bitmaps.Pixels (bitmap);
        var stride = bitmap.RowBytes / 4;
        var row = new byte[rowSize];

        for (var y = height - 1; y >= 0; y--) {
            Array.Clear (row);

            for (var x = 0; x < width; x++) {
                var p = pixels[y * stride + x];

                if (bitsPerPixel == 24) {
                    row[x * 3] = (byte) p;
                    row[x * 3 + 1] = (byte) (p >> 8);
                    row[x * 3 + 2] = (byte) (p >> 16);
                } else if (((p >> 16 & 0xFF) * 299 + (p >> 8 & 0xFF) * 587 + (p & 0xFF) * 114) / 1000 >= 128) {
                    row[x / 8] |= (byte) (0x80 >> (x % 8));
                }
            }

            stream.Write (row);
        }
    }
}
