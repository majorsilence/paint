// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using SkiaSharp;

namespace PaintApp.Core;

/// <summary>Whole-bitmap transforms. Each returns a new bitmap and leaves its input alone.</summary>
public static class ImageOps
{
    public static SKBitmap FlipHorizontal (SKBitmap source) => Remap (source, source.Width, source.Height, (x, y) => (source.Width - 1 - x, y));

    public static SKBitmap FlipVertical (SKBitmap source) => Remap (source, source.Width, source.Height, (x, y) => (x, source.Height - 1 - y));

    /// <summary>Rotates clockwise by 90, 180 or 270 degrees.</summary>
    public static SKBitmap Rotate (SKBitmap source, int degrees) => degrees switch {
        90 => Remap (source, source.Height, source.Width, (x, y) => (y, source.Height - 1 - x)),
        180 => Remap (source, source.Width, source.Height, (x, y) => (source.Width - 1 - x, source.Height - 1 - y)),
        270 => Remap (source, source.Height, source.Width, (x, y) => (source.Width - 1 - y, x)),
        _ => throw new ArgumentOutOfRangeException (nameof (degrees)),
    };

    public static SKBitmap Invert (SKBitmap source) => Map (source, p => p ^ 0x00FFFFFF);

    public static SKBitmap ToMonochrome (SKBitmap source)
        => Map (source, p => {
            var luminance = ((p >> 16 & 0xFF) * 299 + (p >> 8 & 0xFF) * 587 + (p & 0xFF) * 114) / 1000;
            return luminance >= 128 ? 0xFFFFFFFF : 0xFF000000;
        });

    /// <summary>Changes the canvas size, keeping the picture in the top-left corner.</summary>
    public static SKBitmap Resize (SKBitmap source, int width, int height, SKColor fill)
    {
        var result = Bitmaps.Create (width, height, fill);
        using var canvas = new SKCanvas (result);
        canvas.DrawBitmap (source, 0, 0, SKSamplingOptions.Default);
        return result;
    }

    public static SKBitmap Stretch (SKBitmap source, int percentX, int percentY)
    {
        var result = Bitmaps.Create (Math.Max (1, source.Width * percentX / 100), Math.Max (1, source.Height * percentY / 100), SKColors.Transparent);
        using var canvas = new SKCanvas (result);
        using var image = SKImage.FromBitmap (source);
        canvas.DrawImage (image, new SKRect (0, 0, result.Width, result.Height), new SKSamplingOptions (SKFilterMode.Nearest));
        return result;
    }

    /// <summary>Slants the picture; angles are in degrees, within 89 either way.</summary>
    public static SKBitmap Skew (SKBitmap source, int degreesX, int degreesY, SKColor fill)
    {
        var kx = (float) Math.Tan (Math.Clamp (degreesX, -89, 89) * Math.PI / 180);
        var ky = (float) Math.Tan (Math.Clamp (degreesY, -89, 89) * Math.PI / 180);

        // One axis after the other, so that each result is a parallelogram of the expected size.
        var matrix = SKMatrix.CreateSkew (0, ky).PreConcat (SKMatrix.CreateSkew (kx, 0));
        var bounds = matrix.MapRect (new SKRect (0, 0, source.Width, source.Height));
        var result = Bitmaps.Create ((int) Math.Ceiling (bounds.Width), (int) Math.Ceiling (bounds.Height), fill);

        using var canvas = new SKCanvas (result);
        canvas.Translate (-bounds.Left, -bounds.Top);
        canvas.Concat (in matrix);
        canvas.DrawBitmap (source, 0, 0, SKSamplingOptions.Default);
        return result;
    }

    private static SKBitmap Map (SKBitmap source, Func<uint, uint> map)
    {
        var result = Bitmaps.Clone (source);
        var pixels = Bitmaps.Pixels (result);

        // Fully transparent pixels belong to the outside of a free-form selection; leave them.
        for (var i = 0; i < pixels.Length; i++)
            if (pixels[i] >> 24 != 0)
                pixels[i] = map (pixels[i]);

        return result;
    }

    private static SKBitmap Remap (SKBitmap source, int width, int height, Func<int, int, (int X, int Y)> from)
    {
        var result = Bitmaps.Create (width, height, SKColors.Transparent);
        var input = Bitmaps.Pixels (source);
        var output = Bitmaps.Pixels (result);
        int inStride = source.RowBytes / 4, outStride = result.RowBytes / 4;

        for (var y = 0; y < height; y++) {
            for (var x = 0; x < width; x++) {
                var (sx, sy) = from (x, y);
                output[y * outStride + x] = input[sy * inStride + sx];
            }
        }

        return result;
    }
}
