// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using PaintApp.Core;
using SkiaSharp;
using Xunit;

namespace PaintApp.Tests;

public class ImagingTests
{
    // 5 x 3 with a different colour in three corners, so that a wrong mapping cannot pass.
    private static SKBitmap Marked ()
    {
        var bitmap = Bitmaps.Create (5, 3, SKColors.White);
        bitmap.SetPixel (0, 0, SKColors.Red);
        bitmap.SetPixel (4, 0, SKColors.Lime);
        bitmap.SetPixel (0, 2, SKColors.Blue);
        return bitmap;
    }

    [Fact]
    public void Rotating_90_degrees_is_clockwise ()
    {
        using var rotated = ImageOps.Rotate (Marked (), 90);

        Assert.Equal ((3, 5), (rotated.Width, rotated.Height));
        Assert.Equal (SKColors.Red, rotated.GetPixel (2, 0));
        Assert.Equal (SKColors.Lime, rotated.GetPixel (2, 4));
        Assert.Equal (SKColors.Blue, rotated.GetPixel (0, 0));
    }

    [Fact]
    public void Rotating_270_undoes_rotating_90 ()
    {
        using var original = Marked ();
        using var turned = ImageOps.Rotate (original, 90);
        using var back = ImageOps.Rotate (turned, 270);

        Assert.Equal (original.Bytes, back.Bytes);
    }

    [Fact]
    public void Flips_and_inverts ()
    {
        using var original = Marked ();
        using var horizontal = ImageOps.FlipHorizontal (original);
        using var vertical = ImageOps.FlipVertical (original);
        using var inverted = ImageOps.Invert (original);

        Assert.Equal (SKColors.Red, horizontal.GetPixel (4, 0));
        Assert.Equal (SKColors.Red, vertical.GetPixel (0, 2));
        Assert.Equal (SKColors.Cyan, inverted.GetPixel (0, 0));
    }

    [Fact]
    public void Stretch_and_skew_change_the_size ()
    {
        using var original = Marked ();
        using var stretched = ImageOps.Stretch (original, 200, 100);
        using var skewed = ImageOps.Skew (original, 45, 0, SKColors.White);

        Assert.Equal ((10, 3), (stretched.Width, stretched.Height));
        Assert.Equal ((8, 3), (skewed.Width, skewed.Height));
    }

    [Theory]
    [InlineData ("a.bmp")]
    [InlineData ("a.png")]
    public void Lossless_formats_round_trip (string name)
    {
        using var original = Marked ();
        var stream = new MemoryStream ();
        ImageCodec.Save (original, stream, ImageCodec.FormatFor (name, monochrome: false));
        stream.Position = 0;
        using var loaded = ImageCodec.Load (stream);

        Assert.Equal (original.Bytes, loaded.Bytes);
    }

    [Fact]
    public void Monochrome_bmp_is_one_bit_and_round_trips ()
    {
        using var original = Bitmaps.Create (33, 5, SKColors.White);
        original.SetPixel (32, 4, SKColors.Black);
        var stream = new MemoryStream ();
        ImageCodec.Save (original, stream, ImageFileFormat.MonochromeBmp);

        Assert.Equal (1, stream.ToArray ()[28]);
        Assert.Equal (62 + 8 * 5, stream.Length);

        stream.Position = 0;
        using var loaded = ImageCodec.Load (stream);
        Assert.Equal (original.Bytes, loaded.Bytes);
    }

    [Fact]
    public void Loading_something_else_is_reported ()
        => Assert.Throws<InvalidDataException> (() => ImageCodec.Load (new MemoryStream (new byte[] { 1, 2, 3, 4 })));

    [Fact]
    public void Palette_round_trips_and_rejects_other_files ()
    {
        var colors = Palette.Default ();
        colors[27] = new SKColor (1, 2, 3);
        var stream = new MemoryStream ();
        Palette.Save (stream, colors);
        stream.Position = 0;

        Assert.Equal (colors, Palette.Load (stream));
        Assert.Throws<InvalidDataException> (() => Palette.Load (new MemoryStream (new byte[64])));
    }
}
