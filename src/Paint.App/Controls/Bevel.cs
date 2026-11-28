// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using SkiaSharp;

namespace PaintApp.Controls;

/// <summary>The raised and sunken edges of the period.</summary>
internal static class Bevel
{
    public static readonly SKColor Face = new (0xFFC0C0C0);
    private static readonly SKColor Light = SKColors.White;
    private static readonly SKColor Shadow = new (0xFF808080);

    public static void Raised (SKCanvas canvas, SKRect area) => Draw (canvas, area, Light, Shadow);

    public static void Sunken (SKCanvas canvas, SKRect area) => Draw (canvas, area, Shadow, Light);

    private static void Draw (SKCanvas canvas, SKRect area, SKColor topLeft, SKColor bottomRight)
    {
        using var first = new SKPaint { Color = topLeft };
        using var second = new SKPaint { Color = bottomRight };
        canvas.DrawRect (SKRect.Create (area.Left, area.Top, area.Width, 1), first);
        canvas.DrawRect (SKRect.Create (area.Left, area.Top, 1, area.Height), first);
        canvas.DrawRect (SKRect.Create (area.Left, area.Bottom - 1, area.Width, 1), second);
        canvas.DrawRect (SKRect.Create (area.Right - 1, area.Top, 1, area.Height), second);
    }
}
