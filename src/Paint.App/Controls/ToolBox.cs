// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.Forms.Skia;
using PaintApp.Core;
using PaintApp.Core.Tools;
using SkiaSharp;

namespace PaintApp.Controls;

/// <summary>The tools in columns with the current tool's options below, or as a strip with them alongside.</summary>
public sealed class ToolBox : Control
{
    private const int Pad = 3;
    private const int OptionsHeight = 70;
    private const int OptionsWidth = 68;
    private const int StripColumns = 8;
    private static readonly SKColor Highlight = new (0xFF000080);

    private readonly PaintEditor editor;
    private readonly int largestCell, columnWidth;
    private int columns = 2;

    public ToolBox (PaintEditor editor, bool touch)
    {
        this.editor = editor;
        largestCell = touch ? 40 : 26;
        columnWidth = touch ? 36 : 26;
        Width = columnWidth * 2 + Pad * 2;
        editor.ToolChanged += (_, _) => Invalidate ();
    }

    private int Rows => Enum.GetValues<ToolKind> ().Length / columns;

    private bool IsStrip => columns == StripColumns;

    private int CellWidth => (Width - Pad * 2 - (IsStrip ? OptionsWidth + Pad * 2 : 0)) / columns;

    // Rows shrink so that every tool and the options box stay on screen on a short display.
    private int CellHeight => IsStrip ? (Height - Pad * 2) / Rows : Math.Clamp ((Height - OptionsHeight - Pad * 3) / Rows, 18, largestCell);

    /// <summary>Stands at the left with this many columns.</summary>
    public void ShowAsColumns (int count)
    {
        columns = count;
        Dock = DockStyle.Left;
        Width = columnWidth * count + Pad * 2;
        Invalidate ();
    }

    /// <summary>Lies across the bottom in two rows, which leaves a narrow screen's width to the picture.</summary>
    public void ShowAsStrip ()
    {
        columns = StripColumns;
        Dock = DockStyle.Bottom;
        Height = 40 * Rows + Pad * 2;
        Invalidate ();
    }

    public Rectangle ToolBounds (ToolKind kind)
    {
        var index = (int) kind;
        return new Rectangle (Pad + index % columns * CellWidth, Pad + index / columns * CellHeight, CellWidth, CellHeight);
    }

    public Rectangle OptionsBounds => IsStrip
        ? new (Width - Pad - OptionsWidth, Pad, OptionsWidth, Height - Pad * 2)
        : new (Pad + 2, Pad * 2 + CellHeight * Rows, Width - Pad * 2 - 4, OptionsHeight);

    private sealed record Option (Rectangle Bounds, bool Selected, Action Choose, Action<SKCanvas, SKRect, SKColor> Draw);

    protected override void OnMouseDown (MouseEventArgs e)
    {
        base.OnMouseDown (e);

        foreach (var kind in Enum.GetValues<ToolKind> ()) {
            if (ToolBounds (kind).Contains (e.Location)) {
                editor.ToolKind = kind;
                return;
            }
        }

        if (Options ().FirstOrDefault (o => o.Bounds.Contains (e.Location)) is { } option) {
            option.Choose ();
            editor.Invalidate ();
            Invalidate ();
        }
    }

    protected override void OnPaintBackground (PaintEventArgs e) => e.Canvas.Clear (Bevel.Face);

    protected override void OnPaint (PaintEventArgs e)
    {
        var canvas = e.Canvas;

        foreach (var kind in Enum.GetValues<ToolKind> ()) {
            var cell = ToolBounds (kind);
            var area = SKRect.Create (cell.X, cell.Y, cell.Width, cell.Height);
            var selected = editor.ToolKind == kind;

            if (selected) {
                using var pressed = new SKPaint { Color = new SKColor (0xFFE0E0E0) };
                canvas.DrawRect (area, pressed);
                Bevel.Sunken (canvas, area);
            } else {
                Bevel.Raised (canvas, area);
            }

            var side = Math.Min (cell.Width, cell.Height) - 6;
            canvas.Save ();
            canvas.Translate (area.MidX - side / 2f + (selected ? 1 : 0), area.MidY - side / 2f + (selected ? 1 : 0));
            canvas.Scale (side / 16f);
            ToolIcons.Draw (canvas, kind);
            canvas.Restore ();
        }

        var box = OptionsBounds;
        Bevel.Sunken (canvas, SKRect.Create (box.X, box.Y, box.Width, box.Height));

        foreach (var option in Options ()) {
            var area = SKRect.Create (option.Bounds.X, option.Bounds.Y, option.Bounds.Width, option.Bounds.Height);

            if (option.Selected) {
                using var back = new SKPaint { Color = Highlight };
                canvas.DrawRect (area, back);
            }

            option.Draw (canvas, area, option.Selected ? SKColors.White : SKColors.Black);
        }
    }

    private List<Option> Options ()
    {
        var settings = editor.Settings;
        var box = OptionsBounds;
        box.Inflate (-2, -2);

        return editor.ToolKind switch {
            ToolKind.Select or ToolKind.FreeSelect or ToolKind.Text => Grid (box, 1, new[] { true, false }, opaque => opaque == settings.OpaqueSelection,
                opaque => settings.OpaqueSelection = opaque, DrawOpacity),
            ToolKind.Eraser => Grid (box, 1, new[] { 4, 6, 8, 10 }, size => size == settings.EraserSize, size => settings.EraserSize = size,
                (canvas, area, color, size) => Square (canvas, area.MidX, area.MidY, size, color)),
            ToolKind.Magnifier => Grid (box, 1, new[] { 1, 2, 6, 8 }, zoom => zoom == settings.Magnification, zoom => settings.Magnification = zoom,
                (canvas, area, color, zoom) => Label (canvas, area, color, zoom + "x")),
            ToolKind.Brush => Grid (box, 3, Enum.GetValues<BrushShape> (), shape => shape == settings.Brush, shape => settings.Brush = shape, DrawBrush),
            ToolKind.Airbrush => Grid (box, 1, new[] { 4, 8, 12 }, radius => radius == settings.SprayRadius, radius => settings.SprayRadius = radius, DrawSpray),
            ToolKind.Line or ToolKind.Curve => Grid (box, 1, new[] { 1, 2, 3, 4, 5 }, width => width == settings.LineWidth, width => settings.LineWidth = width,
                (canvas, area, color, width) => {
                    using var paint = new SKPaint { Color = color };
                    canvas.DrawRect (SKRect.Create (area.Left + 6, area.MidY - width / 2, area.Width - 12, width), paint);
                }),
            ToolKind.Rectangle or ToolKind.Polygon or ToolKind.Ellipse or ToolKind.RoundedRectangle => Grid (box, 1, Enum.GetValues<FillStyle> (),
                style => style == settings.FillStyle, style => settings.FillStyle = style, DrawFillStyle),
            _ => new List<Option> (),
        };
    }

    private static List<Option> Grid<T> (Rectangle box, int columns, T[] values, Func<T, bool> selected, Action<T> choose, Action<SKCanvas, SKRect, SKColor, T> draw)
    {
        // The twelve brushes read as four families across three sizes: three to a row.
        var rows = (values.Length + columns - 1) / columns;
        int width = box.Width / columns, height = box.Height / rows;

        return values.Select ((value, i) => new Option (
            new Rectangle (box.X + i % columns * width, box.Y + i / columns * height, width, height),
            selected (value), () => choose (value), (canvas, area, color) => draw (canvas, area, color, value))).ToList ();
    }

    private static void Square (SKCanvas canvas, float x, float y, int size, SKColor color)
    {
        using var paint = new SKPaint { Color = color };
        canvas.DrawRect (SKRect.Create ((int) x - size / 2, (int) y - size / 2, size, size), paint);
    }

    private static void Label (SKCanvas canvas, SKRect area, SKColor color, string text)
    {
        using var paint = new SKPaint { Color = color, IsAntialias = true };
        using var font = new SKFont (ThemeSkia.UIFont, 11);
        canvas.DrawText (text, area.MidX, area.MidY + 4, SKTextAlign.Center, font, paint);
    }

    private static void DrawBrush (SKCanvas canvas, SKRect area, SKColor color, BrushShape shape)
    {
        using var paint = new SKPaint { Color = color };

        foreach (var part in Drawing.BrushStamp (shape))
            canvas.DrawRect (SKRect.Create ((int) area.MidX + part.Left, (int) area.MidY + part.Top, part.Width, part.Height), paint);
    }

    private static void DrawSpray (SKCanvas canvas, SKRect area, SKColor color, int radius)
    {
        using var paint = new SKPaint { Color = color };

        // A fixed scatter, so the icon does not shimmer when repainted.
        var random = new Random (radius);

        for (var i = 0; i < radius * 3; i++)
            canvas.DrawRect (SKRect.Create (area.MidX + random.Next (-radius, radius), area.MidY + random.Next (-radius, radius), 1, 1), paint);
    }

    private static void DrawFillStyle (SKCanvas canvas, SKRect area, SKColor color, FillStyle style)
    {
        var shape = SKRect.Create (area.Left + 7, area.Top + 4, area.Width - 14, area.Height - 8);
        using var interior = new SKPaint { Color = style == FillStyle.Solid ? color : new SKColor (0xFF909090) };
        using var outline = new SKPaint { Color = color, Style = SKPaintStyle.Stroke };

        if (style != FillStyle.Outline)
            canvas.DrawRect (shape, interior);

        if (style != FillStyle.Solid)
            canvas.DrawRect (shape, outline);
    }

    private static void DrawOpacity (SKCanvas canvas, SKRect area, SKColor color, bool opaque)
    {
        if (opaque) {
            using var back = new SKPaint { Color = new SKColor (0xFF909090) };
            canvas.DrawRect (SKRect.Create (area.Left + 8, area.Top + 4, area.Width - 16, area.Height - 8), back);
        }

        using var ball = new SKPaint { Color = new SKColor (0xFFD03030), IsAntialias = true };
        using var cube = new SKPaint { Color = new SKColor (0xFF3070D0) };
        canvas.DrawRect (SKRect.Create (area.MidX - 11, area.MidY - 5, 10, 10), cube);
        canvas.DrawCircle (area.MidX + 6, area.MidY, 6, ball);
    }
}
