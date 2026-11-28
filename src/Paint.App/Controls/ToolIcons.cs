// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using PaintApp.Core.Tools;
using SkiaSharp;

namespace PaintApp.Controls;

/// <summary>Original tool icons, drawn as vectors on a 16 by 16 grid so they scale to any button size.</summary>
internal static class ToolIcons
{
    private static readonly SKColor Ink = SKColors.Black;
    private static readonly SKColor Accent = new (0xFF000080);
    private static readonly SKColor Yellow = new (0xFFE8C840);
    private static readonly SKColor Pink = new (0xFFE890A0);
    private static readonly SKColor Blue = new (0xFF3070D0);

    public static void Draw (SKCanvas canvas, ToolKind kind)
    {
        using var line = new SKPaint { Color = Ink, Style = SKPaintStyle.Stroke, StrokeWidth = 1.2f, IsAntialias = true };
        using var fill = new SKPaint { Color = Ink, IsAntialias = true };
        using var dash = SKPathEffect.CreateDash (new[] { 2.5f, 1.5f }, 0);

        switch (kind) {
            case ToolKind.FreeSelect:
                line.PathEffect = dash;
                line.Color = Accent;
                Path (canvas, line, "M3 6 C4 1 9 5 12 2 C16 5 12 8 14 12 C10 16 7 10 4 13 C0 12 4 9 3 6 Z");
                break;
            case ToolKind.Select:
                line.PathEffect = dash;
                line.Color = Accent;
                canvas.DrawRect (2, 3, 12, 10, line);
                break;
            case ToolKind.Eraser:
                Shape (canvas, fill, line, Pink, "M2 10 L9 3 L14 8 L7 15 Z");
                Shape (canvas, fill, line, SKColors.White, "M2 10 L5 7 L10 12 L7 15 Z");
                break;
            case ToolKind.Fill:
                Shape (canvas, fill, line, SKColors.White, "M3 8 L8 3 L13 8 L8 13 Z");
                Shape (canvas, fill, line, Blue, "M12 7 C15 9 15 12 14 14 C13 12 12 10 12 7 Z");
                canvas.DrawLine (8, 8, 6, 1, line);
                break;
            case ToolKind.Pick:
                Shape (canvas, fill, line, Ink, "M10 2 C12 0 16 4 14 6 L12 8 L8 4 Z");
                Shape (canvas, fill, line, SKColors.White, "M8 5 L11 8 L5 14 L2 14 L2 11 Z");
                break;
            case ToolKind.Magnifier:
                fill.Color = new SKColor (0xFFC8E8F8);
                canvas.DrawCircle (6.5f, 6.5f, 4.5f, fill);
                canvas.DrawCircle (6.5f, 6.5f, 4.5f, line);
                line.StrokeWidth = 2.4f;
                canvas.DrawLine (10, 10, 14.5f, 14.5f, line);
                break;
            case ToolKind.Pencil:
                Shape (canvas, fill, line, Yellow, "M11 1 L15 5 L7 13 L3 9 Z");
                Shape (canvas, fill, line, SKColors.White, "M3 9 L7 13 L1 15 Z");
                break;
            case ToolKind.Brush:
                Shape (canvas, fill, line, Yellow, "M13 1 L15 3 L9 10 L6 7 Z");
                Shape (canvas, fill, line, Accent, "M6 8 L9 11 C7 15 3 15 1 14 C4 13 2 9 6 8 Z");
                break;
            case ToolKind.Airbrush:
                Shape (canvas, fill, line, SKColors.White, "M8 6 L14 6 L14 15 L8 15 Z");
                canvas.DrawRect (9.5f, 3, 3, 3, line);

                foreach (var (x, y) in new[] { (6f, 3f), (4f, 2f), (4f, 5f), (2f, 3f), (1.5f, 6f), (2f, 1f) })
                    canvas.DrawCircle (x, y, 0.7f, fill);
                break;
            case ToolKind.Text:
                line.StrokeWidth = 1.8f;
                Path (canvas, line, "M2 14 L8 2 L14 14 M4.5 10 L11.5 10");
                break;
            case ToolKind.Line:
                canvas.DrawLine (2, 3, 14, 13, line);
                break;
            case ToolKind.Curve:
                Path (canvas, line, "M2 13 C4 -2 11 18 14 3");
                break;
            case ToolKind.Rectangle:
                canvas.DrawRect (2, 4, 12, 9, line);
                break;
            case ToolKind.Polygon:
                Path (canvas, line, "M2 14 L2 3 L7 3 L8 8 L14 8 L14 14 Z");
                break;
            case ToolKind.Ellipse:
                canvas.DrawOval (8, 8, 6.5f, 5, line);
                break;
            case ToolKind.RoundedRectangle:
                canvas.DrawRoundRect (2, 4, 12, 9, 3, 3, line);
                break;
        }
    }

    private static void Path (SKCanvas canvas, SKPaint paint, string data)
    {
        using var path = SKPath.ParseSvgPathData (data);
        canvas.DrawPath (path, paint);
    }

    private static void Shape (SKCanvas canvas, SKPaint fill, SKPaint line, SKColor color, string data)
    {
        fill.Color = color;
        Path (canvas, fill, data);
        Path (canvas, line, data);
        fill.Color = Ink;
    }
}
