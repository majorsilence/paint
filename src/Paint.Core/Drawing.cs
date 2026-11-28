// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using SkiaSharp;

namespace PaintApp.Core;

public enum BrushShape
{
    CircleLarge, CircleMedium, CircleSmall,
    SquareLarge, SquareMedium, SquareSmall,
    ForwardLarge, ForwardMedium, ForwardSmall,
    BackwardLarge, BackwardMedium, BackwardSmall,
}

public enum FillStyle { Outline, OutlineAndFill, Solid }

/// <summary>Hard-edged drawing: Paint never anti-aliases.</summary>
public static class Drawing
{
    /// <summary>The pixels a brush covers, as rectangles relative to the pointer.</summary>
    public static IReadOnlyList<SKRectI> BrushStamp (BrushShape shape)
    {
        var size = ((int) shape % 3) switch {
            0 => (int) shape < 3 ? 7 : 8,
            1 => (int) shape < 3 ? 4 : 5,
            _ => (int) shape < 3 ? 1 : 2,
        };

        var half = size / 2;
        var rows = new List<SKRectI> ();

        switch ((int) shape / 3) {
            case 0:
                var radius = size / 2.0;

                for (var y = 0; y < size; y++) {
                    var dy = y + 0.5 - radius;
                    var dx = Math.Sqrt (Math.Max (0, radius * radius - dy * dy));
                    var left = (int) Math.Round (radius - dx);
                    var right = Math.Max (left + 1, (int) Math.Round (radius + dx));
                    rows.Add (SKRectI.Create (left - half, y - half, right - left, 1));
                }
                break;
            case 1:
                rows.Add (SKRectI.Create (-half, -half, size, size));
                break;
            default:
                // Two pixels wide, so that a slanted brush leaves no gaps when it moves diagonally.
                var forward = (int) shape / 3 == 2;

                for (var y = 0; y < size; y++)
                    rows.Add (SKRectI.Create ((forward ? size - 1 - y : y) - half, y - half, 2, 1));
                break;
        }

        return rows;
    }

    public static IReadOnlyList<SKRectI> SquareStamp (int size)
        => new[] { SKRectI.Create (-(size / 2), -(size / 2), size, size) };

    /// <summary>Every pixel on the straight line between two points, ends included.</summary>
    public static IEnumerable<SKPointI> Line (SKPointI from, SKPointI to)
    {
        int x = from.X, y = from.Y;
        int dx = Math.Abs (to.X - x), dy = -Math.Abs (to.Y - y);
        int sx = x < to.X ? 1 : -1, sy = y < to.Y ? 1 : -1;
        var error = dx + dy;

        while (true) {
            yield return new SKPointI (x, y);

            if (x == to.X && y == to.Y)
                yield break;

            var twice = 2 * error;

            if (twice >= dy) {
                error += dy;
                x += sx;
            }

            if (twice <= dx) {
                error += dx;
                y += sy;
            }
        }
    }

    public static void StampLine (SKCanvas canvas, SKPointI from, SKPointI to, IReadOnlyList<SKRectI> stamp, SKColor color)
    {
        using var paint = new SKPaint { Color = color, IsAntialias = false };

        foreach (var point in Line (from, to)) {
            foreach (var part in stamp)
                canvas.DrawRect (SKRect.Create (point.X + part.Left, point.Y + part.Top, part.Width, part.Height), paint);
        }
    }

    public static SKPaint Stroke (SKColor color, int width) => new () {
        Color = color,
        IsAntialias = false,
        Style = SKPaintStyle.Stroke,
        StrokeWidth = width,
        StrokeCap = width == 1 ? SKStrokeCap.Square : SKStrokeCap.Round,
    };

    public static SKPaint Fill (SKColor color) => new () { Color = color, IsAntialias = false, Style = SKPaintStyle.Fill };

    /// <summary>The centre of a pixel, where a stroke has to run to cover that pixel.</summary>
    public static SKPoint Center (SKPointI point) => new (point.X + 0.5f, point.Y + 0.5f);

    /// <summary>The rectangle between two pixels, in stroke coordinates.</summary>
    public static SKRect Between (SKPointI a, SKPointI b)
        => new (Math.Min (a.X, b.X) + 0.5f, Math.Min (a.Y, b.Y) + 0.5f, Math.Max (a.X, b.X) + 0.5f, Math.Max (a.Y, b.Y) + 0.5f);

    /// <summary>Draws a closed shape in one of the three fill styles.</summary>
    public static void Shape (SKCanvas canvas, SKPath path, FillStyle style, SKColor line, SKColor fill, int width)
    {
        if (style != FillStyle.Outline) {
            using var interior = Fill (style == FillStyle.Solid ? line : fill);
            canvas.DrawPath (path, interior);
        }

        // A solid shape is stroked too, one pixel wide, so it covers the same pixels as its outline.
        using var stroke = Stroke (line, style == FillStyle.Solid ? 1 : width);
        stroke.StrokeJoin = SKStrokeJoin.Miter;
        canvas.DrawPath (path, stroke);
    }

    /// <summary>Constrains <paramref name="end"/> to a multiple of 45 degrees from <paramref name="start"/>.</summary>
    public static SKPointI Snap45 (SKPointI start, SKPointI end)
    {
        int dx = end.X - start.X, dy = end.Y - start.Y;
        int ax = Math.Abs (dx), ay = Math.Abs (dy);

        if (ax > 2 * ay)
            return new SKPointI (end.X, start.Y);

        if (ay > 2 * ax)
            return new SKPointI (start.X, end.Y);

        var side = Math.Max (ax, ay);
        return new SKPointI (start.X + Math.Sign (dx) * side, start.Y + Math.Sign (dy) * side);
    }

    /// <summary>Constrains <paramref name="end"/> so the box from <paramref name="start"/> is square.</summary>
    public static SKPointI SnapSquare (SKPointI start, SKPointI end)
    {
        int dx = end.X - start.X, dy = end.Y - start.Y;
        var side = Math.Max (Math.Abs (dx), Math.Abs (dy));
        return new SKPointI (start.X + (dx < 0 ? -side : side), start.Y + (dy < 0 ? -side : side));
    }
}
