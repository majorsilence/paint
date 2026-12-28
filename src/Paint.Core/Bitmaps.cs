// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using System.Runtime.InteropServices;
using SkiaSharp;

namespace PaintApp.Core;

/// <summary>Every bitmap in the app has the same pixel layout, made here.</summary>
public static class Bitmaps
{
    /// <summary>The largest side of a picture; keeps a mistyped size from exhausting memory.</summary>
    public const int MaxSide = 8192;

    public static SKBitmap Create (int width, int height, SKColor fill)
    {
        var info = new SKImageInfo (Math.Clamp (width, 1, MaxSide), Math.Clamp (height, 1, MaxSide), SKColorType.Bgra8888, SKAlphaType.Premul);
        var bitmap = new SKBitmap (info);
        bitmap.Erase (fill);
        return bitmap;
    }

    public static SKBitmap Clone (SKBitmap source) => Crop (source, new SKRectI (0, 0, source.Width, source.Height));

    public static SKBitmap Crop (SKBitmap source, SKRectI area)
    {
        var result = Create (area.Width, area.Height, SKColors.Transparent);
        using var canvas = new SKCanvas (result);
        using var paint = new SKPaint { BlendMode = SKBlendMode.Src };
        canvas.DrawBitmap (source, -area.Left, -area.Top, SKSamplingOptions.Default, paint);
        return result;
    }

    /// <summary>The pixels as 0xAARRGGBB values, <c>RowBytes / 4</c> of them to a row.</summary>
    public static Span<uint> Pixels (SKBitmap bitmap) => MemoryMarshal.Cast<byte, uint> (bitmap.GetPixelSpan ());
}
