// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using SkiaSharp;

namespace PaintApp.Core;

public static class FloodFill
{
    /// <summary>Recolours the four-connected area of one colour containing <paramref name="start"/>.</summary>
    /// <remarks>Works a horizontal run at a time from an explicit stack, so no area is too large.</remarks>
    public static bool Apply (SKBitmap bitmap, SKPointI start, SKColor color)
    {
        int width = bitmap.Width, height = bitmap.Height;

        if (start.X < 0 || start.Y < 0 || start.X >= width || start.Y >= height)
            return false;

        var pixels = Bitmaps.Pixels (bitmap);
        var stride = bitmap.RowBytes / 4;
        var target = pixels[start.Y * stride + start.X];
        var replacement = (uint) color.WithAlpha (255);

        if (target == replacement)
            return false;

        var pending = new Stack<(int X, int Y)> ();
        pending.Push ((start.X, start.Y));

        while (pending.Count > 0) {
            var (x, y) = pending.Pop ();
            var row = pixels.Slice (y * stride, width);

            if (row[x] != target)
                continue;

            int left = x, right = x;

            while (left > 0 && row[left - 1] == target)
                left--;

            while (right < width - 1 && row[right + 1] == target)
                right++;

            row.Slice (left, right - left + 1).Fill (replacement);

            for (var next = y - 1; next <= y + 1; next += 2) {
                if (next < 0 || next >= height)
                    continue;

                var other = pixels.Slice (next * stride, width);
                var inRun = false;

                for (var i = left; i <= right; i++) {
                    if (other[i] != target) {
                        inRun = false;
                    } else if (!inRun) {
                        pending.Push ((i, next));
                        inRun = true;
                    }
                }
            }
        }

        bitmap.NotifyPixelsChanged ();
        return true;
    }
}
