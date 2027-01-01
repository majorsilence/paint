// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using Majorsilence.Forms;
using PaintApp.Controls;
using PaintApp.Core;
using SkiaSharp;

namespace PaintApp.Dialogs;

public sealed class AttributesDialog : Dialog
{
    private readonly NumericUpDown width, height;
    private readonly RadioButton monochrome;

    public AttributesDialog (PaintDocument document) : base ("Attributes", 200)
    {
        Add (new Label { Text = "Width:" }, 12, 14, 60);
        width = Number (76, 12, 1, Bitmaps.MaxSide, document.Width);
        Add (new Label { Text = "Height:" }, 12, 46, 60);
        height = Number (76, 44, 1, Bitmaps.MaxSide, document.Height);
        Add (new Label { Text = "pixels" }, 174, 30, 60);

        var colors = Add (new GroupBox { Text = "Colors" }, 12, 80, DialogWidth - 24, 66);
        monochrome = Add (new RadioButton { Text = "Black and white", Checked = document.IsMonochrome }, 10, 28, 140, 24, colors);
        Add (new RadioButton { Text = "Colors", Checked = !document.IsMonochrome }, 160, 28, 90, 24, colors);
    }

    public int ImageWidth => (int) width.Value;

    public int ImageHeight => (int) height.Value;

    public bool Monochrome => monochrome.Checked;
}

public sealed class FlipRotateDialog : Dialog
{
    private readonly RadioButton horizontal, vertical, rotate;
    private readonly RadioButton rotate90, rotate180, rotate270;

    public FlipRotateDialog () : base ("Flip and Rotate", 220)
    {
        var action = Add (new GroupBox { Text = "Flip or rotate" }, 12, 8, DialogWidth - 24, 110);
        horizontal = Add (new RadioButton { Text = "Flip horizontal", Checked = true }, 10, 24, 200, 24, action);
        vertical = Add (new RadioButton { Text = "Flip vertical" }, 10, 50, 200, 24, action);
        rotate = Add (new RadioButton { Text = "Rotate by angle:" }, 10, 76, 200, 24, action);

        // Their own panel, so these three are a separate radio group.
        var angles = Add (new Panel (), 12, 126, DialogWidth - 24, 28);
        rotate90 = Add (new RadioButton { Text = "90°", Checked = true }, 20, 2, 70, 24, angles);
        rotate180 = Add (new RadioButton { Text = "180°" }, 100, 2, 70, 24, angles);
        rotate270 = Add (new RadioButton { Text = "270°" }, 180, 2, 70, 24, angles);

        foreach (var angle in new[] { rotate90, rotate180, rotate270 })
            angle.CheckedChanged += (_, _) => {
                if (angle.Checked)
                    rotate.Checked = true;
            };
    }

    public Func<SKBitmap, SKBitmap> Transform {
        get {
            if (horizontal.Checked)
                return ImageOps.FlipHorizontal;

            if (vertical.Checked)
                return ImageOps.FlipVertical;

            var degrees = rotate180.Checked ? 180 : rotate270.Checked ? 270 : 90;
            return image => ImageOps.Rotate (image, degrees);
        }
    }
}

public sealed class StretchSkewDialog : Dialog
{
    private readonly NumericUpDown stretchX, stretchY, skewX, skewY;

    public StretchSkewDialog () : base ("Stretch and Skew", 232)
    {
        var stretch = Add (new GroupBox { Text = "Stretch (percent)" }, 12, 8, DialogWidth - 24, 84);
        Add (new Label { Text = "Horizontal:" }, 10, 24, 90, 24, stretch);
        stretchX = Number (110, 22, 1, 500, 100, stretch);
        Add (new Label { Text = "Vertical:" }, 10, 54, 90, 24, stretch);
        stretchY = Number (110, 52, 1, 500, 100, stretch);

        var skew = Add (new GroupBox { Text = "Skew (degrees)" }, 12, 98, DialogWidth - 24, 84);
        Add (new Label { Text = "Horizontal:" }, 10, 24, 90, 24, skew);
        skewX = Number (110, 22, -89, 89, 0, skew);
        Add (new Label { Text = "Vertical:" }, 10, 54, 90, 24, skew);
        skewY = Number (110, 52, -89, 89, 0, skew);
    }

    public Func<SKBitmap, SKBitmap> Transform (SKColor fill)
    {
        int x = (int) stretchX.Value, y = (int) stretchY.Value, ax = (int) skewX.Value, ay = (int) skewY.Value;

        return image => {
            var stretched = ImageOps.Stretch (image, x, y);

            if (ax == 0 && ay == 0)
                return stretched;

            using (stretched)
                return ImageOps.Skew (stretched, ax, ay, fill);
        };
    }
}

public sealed class CustomZoomDialog : Dialog
{
    private readonly List<(int Zoom, RadioButton Button)> levels = new ();

    public CustomZoomDialog (int current) : base ("Custom Zoom", 110)
    {
        Add (new Label { Text = $"Current zoom: {current * 100}%" }, 12, 10, 200);

        for (var i = 0; i < CanvasArea.ZoomLevels.Length; i++) {
            var zoom = CanvasArea.ZoomLevels[i];
            levels.Add ((zoom, Add (new RadioButton { Text = $"{zoom * 100}%", Checked = zoom == current }, 10 + i * 57, 38, 56)));
        }
    }

    public int Zoom => levels.FirstOrDefault (l => l.Button.Checked) is { Zoom: > 0 } chosen ? chosen.Zoom : 1;
}

public sealed class AboutDialog : Dialog
{
    public AboutDialog () : base ("About Paint", 190, cancel: false)
    {
        Add (new Label {
            Text = "Paint\n\nA picture editor in the style of the mid-1990s, built on Majorsilence.Forms.\n\n" +
                   "Copyright © 2026 Peter Gill\nLicensed under MIT, Apache-2.0 or BSD-3-Clause, at your choice.",
            Multiline = true,
        }, 12, 10, DialogWidth - 24, 130);
    }
}
