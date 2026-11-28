// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using SkiaSharp;

namespace PaintApp.Core;

internal static class TextRenderer
{
    public static void Draw (SKBitmap bitmap, SKRectI area, string text, SKFont font, SKColor color, SKColor? background, bool underline)
    {
        using var canvas = new SKCanvas (bitmap);
        canvas.ClipRect (area);

        if (background is { } fill) {
            using var back = Drawing.Fill (fill);
            canvas.DrawRect (area, back);
        }

        // Hard edges, like the rest of the picture.
        font.Edging = SKFontEdging.Alias;
        using var paint = new SKPaint { Color = color, IsAntialias = false };

        var metrics = font.Metrics;
        var lineHeight = metrics.Descent - metrics.Ascent + metrics.Leading;
        var baseline = area.Top - metrics.Ascent;

        foreach (var line in Wrap (text, font, area.Width)) {
            canvas.DrawText (line, area.Left, (float) Math.Round (baseline), SKTextAlign.Left, font, paint);

            if (underline)
                canvas.DrawRect (area.Left, (float) Math.Round (baseline) + 1, font.MeasureText (line), 1, paint);

            baseline += lineHeight;
        }
    }

    private static IEnumerable<string> Wrap (string text, SKFont font, int width)
    {
        foreach (var paragraph in text.ReplaceLineEndings ("\n").Split ('\n')) {
            var line = "";

            foreach (var word in paragraph.Split (' ')) {
                var candidate = line.Length == 0 ? word : line + " " + word;

                if (line.Length > 0 && font.MeasureText (candidate) > width) {
                    yield return line;
                    line = word;
                } else {
                    line = candidate;
                }
            }

            yield return line;
        }
    }
}
