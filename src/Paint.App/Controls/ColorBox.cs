// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using System.Drawing;
using Majorsilence.Forms;
using PaintApp.Core;
using SkiaSharp;

namespace PaintApp.Controls;

/// <summary>
/// The current colours and the palette. Click sets the foreground, right-click or long-press the
/// background, double-click edits; clicking the current colours swaps them.
/// </summary>
public sealed class ColorBox : Control
{
    private const int Columns = Palette.Count / 2;
    private const int Pad = 4;

    private readonly PaintEditor editor;
    private readonly int usualCell;
    private int cell;
    private SKColor? beforePress;

    public ColorBox (PaintEditor editor, bool touch)
    {
        this.editor = editor;
        cell = usualCell = touch ? 22 : 16;
        Height = cell * 2 + Pad * 2;
        editor.ColorsChanged += (_, _) => Invalidate ();
        LongPress += (_, e) => {
            var slot = SlotAt (e.Location);

            if (slot < 0)
                return;

            // The press that began this already chose the foreground.
            if (beforePress is { } foreground)
                editor.Document.Foreground = foreground;

            Choose (slot, background: true);
        };
    }

    /// <summary>Sizes the swatches so that they all fit in a width, and fill it if asked to.</summary>
    public void FitTo (int width, bool fill)
    {
        // The current colours are as wide as two more columns.
        cell = Math.Clamp ((width - Pad * 3) / (Columns + 2), 12, fill ? 34 : usualCell);
        Height = cell * 2 + Pad * 2;
        Invalidate ();
    }

    public SKColor[] Colors { get; private set; } = Palette.Default ();

    /// <summary>The palette entry last clicked, which Edit Colors changes.</summary>
    public int Slot { get; private set; }

    /// <summary>Raised on a double-click on a palette entry.</summary>
    public event EventHandler? EditRequested;

    public void SetColors (SKColor[] colors)
    {
        Colors = colors;
        Invalidate ();
    }

    public void SetSlotColor (SKColor color)
    {
        Colors[Slot] = color;
        editor.Document.Foreground = color;
        Invalidate ();
    }

    private Rectangle Current => new (Pad, Pad, cell * 2, cell * 2);

    public Rectangle SwatchBounds (int index)
        => new (Current.Right + Pad + index % Columns * cell, Pad + index / Columns * cell, cell, cell);

    private int SlotAt (Point point)
    {
        for (var i = 0; i < Colors.Length; i++)
            if (SwatchBounds (i).Contains (point))
                return i;

        return -1;
    }

    private void Choose (int slot, bool background)
    {
        Slot = slot;

        if (background)
            editor.Document.Background = Colors[slot];
        else
            editor.Document.Foreground = Colors[slot];

        Invalidate ();
    }

    protected override void OnMouseDown (MouseEventArgs e)
    {
        base.OnMouseDown (e);

        // There is no right button on a touch screen, so swapping is how it reaches the background colour.
        if (Current.Contains (e.Location)) {
            editor.SwapColors ();
            return;
        }

        var slot = SlotAt (e.Location);

        beforePress = editor.Document.Foreground;

        if (slot >= 0)
            Choose (slot, e.Button == MouseButtons.Right);
    }

    protected override void OnDoubleClick (MouseEventArgs e)
    {
        base.OnDoubleClick (e);

        if (e.Button == MouseButtons.Left && SlotAt (e.Location) >= 0)
            EditRequested?.Invoke (this, EventArgs.Empty);
    }

    protected override void OnPaintBackground (PaintEventArgs e) => e.Canvas.Clear (Bevel.Face);

    protected override void OnPaint (PaintEventArgs e)
    {
        var canvas = e.Canvas;
        var current = SKRect.Create (Current.X, Current.Y, Current.Width, Current.Height);
        Bevel.Sunken (canvas, current);

        var side = cell * 1.1f;
        Swatch (canvas, SKRect.Create (current.Right - side - 3, current.Bottom - side - 3, side, side), editor.Document.Background, raised: true);
        Swatch (canvas, SKRect.Create (current.Left + 3, current.Top + 3, side, side), editor.Document.Foreground, raised: true);

        for (var i = 0; i < Colors.Length; i++) {
            var area = SwatchBounds (i);
            Swatch (canvas, SKRect.Create (area.X, area.Y, area.Width - 1, area.Height - 1), Colors[i], raised: false);
        }
    }

    private static void Swatch (SKCanvas canvas, SKRect area, SKColor color, bool raised)
    {
        using var paint = new SKPaint { Color = color };
        canvas.DrawRect (area, paint);

        if (raised) {
            using var edge = new SKPaint { Color = new SKColor (0xFF808080), Style = SKPaintStyle.Stroke };
            canvas.DrawRect (area, edge);
        } else {
            Bevel.Sunken (canvas, area);
        }
    }
}
