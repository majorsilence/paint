// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using SkiaSharp;

namespace PaintApp.Core;

/// <summary>
/// A selected part of the picture. It starts as an outline over the picture and, once moved or
/// pasted, "floats": it has pixels of its own that are put down when the selection ends.
/// </summary>
public sealed class Selection : IDisposable
{
    public Selection (SKRectI bounds, SKPath? outline = null)
    {
        Bounds = bounds;
        Outline = outline;
    }

    /// <summary>A floating selection holding <paramref name="pixels"/>, of which it takes ownership.</summary>
    public Selection (SKBitmap pixels, SKPointI location)
    {
        Floating = pixels;
        Bounds = SKRectI.Create (location.X, location.Y, pixels.Width, pixels.Height);
    }

    public SKRectI Bounds { get; private set; }

    /// <summary>The free-form outline, relative to the top-left of <see cref="Bounds"/>.</summary>
    public SKPath? Outline { get; private set; }

    public SKBitmap? Floating { get; private set; }

    public bool Contains (SKPointI point) => Bounds.Contains (point.X, point.Y);

    public void MoveTo (SKPointI location) => Bounds = SKRectI.Create (location.X, location.Y, Bounds.Width, Bounds.Height);

    /// <summary>A copy of the selected pixels; transparent outside a free-form outline.</summary>
    public SKBitmap Extract (SKBitmap image)
    {
        if (Floating is not null)
            return Bitmaps.Clone (Floating);

        var result = Bitmaps.Create (Bounds.Width, Bounds.Height, SKColors.Transparent);
        using var canvas = new SKCanvas (result);

        if (Outline is not null)
            canvas.ClipPath (Outline, SKClipOperation.Intersect, antialias: false);

        canvas.DrawBitmap (image, -Bounds.Left, -Bounds.Top, SKSamplingOptions.Default);
        return result;
    }

    /// <summary>Takes the pixels off the picture, filling the hole they leave with <paramref name="hole"/>.</summary>
    public void Lift (SKBitmap image, SKColor? hole)
    {
        if (Floating is not null)
            return;

        Floating = Extract (image);

        if (hole is { } color) {
            using var canvas = new SKCanvas (image);
            using var paint = Drawing.Fill (color);
            canvas.Translate (Bounds.Left, Bounds.Top);

            if (Outline is not null)
                canvas.DrawPath (Outline, paint);
            else
                canvas.DrawRect (0, 0, Bounds.Width, Bounds.Height, paint);
        }
    }

    /// <summary>Draws the floating pixels at their position. <paramref name="clear"/> is see-through.</summary>
    public void Draw (SKCanvas canvas, SKColor? clear)
    {
        if (Floating is null)
            return;

        if (clear is not { } color) {
            canvas.DrawBitmap (Floating, Bounds.Left, Bounds.Top, SKSamplingOptions.Default);
            return;
        }

        using var masked = Bitmaps.Clone (Floating);
        var pixels = Bitmaps.Pixels (masked);
        var key = (uint) color.WithAlpha (255);

        for (var i = 0; i < pixels.Length; i++)
            if (pixels[i] == key)
                pixels[i] = 0;

        masked.NotifyPixelsChanged ();
        canvas.DrawBitmap (masked, Bounds.Left, Bounds.Top, SKSamplingOptions.Default);
    }

    /// <summary>Replaces the floating pixels (after a flip, rotate and so on). Takes ownership.</summary>
    public void Replace (SKBitmap pixels)
    {
        Floating?.Dispose ();
        Floating = pixels;
        Outline?.Dispose ();
        Outline = null;
        Bounds = SKRectI.Create (Bounds.Left, Bounds.Top, pixels.Width, pixels.Height);
    }

    public void Dispose ()
    {
        Floating?.Dispose ();
        Outline?.Dispose ();
    }
}
