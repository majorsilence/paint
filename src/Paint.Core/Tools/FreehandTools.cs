// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using SkiaSharp;

namespace PaintApp.Core.Tools;

/// <summary>A tool that marks the picture continuously while the button is held.</summary>
public abstract class FreehandTool : Tool
{
    private bool drawing;
    private SKPointI last;

    protected FreehandTool (PaintEditor editor) : base (editor) { }

    protected PointerButton Button { get; private set; }

    protected bool IsDrawing => drawing;

    protected SKPointI Position => last;

    public override void PointerDown (SKPointI point, PointerButton button, ToolModifiers modifiers)
    {
        // The other button, pressed mid-stroke, takes the stroke back.
        if (drawing) {
            Cancel ();
            return;
        }

        drawing = true;
        Button = button;
        last = point;
        Document.BeginChange ();
        Apply (point, point);
    }

    public override void PointerMove (SKPointI point, ToolModifiers modifiers)
    {
        if (!drawing)
            return;

        var from = last;
        last = point;
        Apply (from, point);
    }

    public override void PointerUp (SKPointI point, ToolModifiers modifiers)
    {
        // Moves are coalesced on a busy device, so the release may be well past the last one.
        if (point != last)
            PointerMove (point, modifiers);

        drawing = false;
    }

    public override void Finish () => drawing = false;

    public override bool Cancel ()
    {
        if (!drawing)
            return false;

        drawing = false;
        Document.Undo ();
        Editor.Invalidate ();
        return true;
    }

    protected void Apply (SKPointI from, SKPointI to)
    {
        using (var canvas = new SKCanvas (Document.Image))
            Mark (canvas, from, to);

        Document.NotifyChanged ();
        Editor.Invalidate ();
    }

    protected abstract void Mark (SKCanvas canvas, SKPointI from, SKPointI to);
}

public sealed class PencilTool : FreehandTool
{
    public PencilTool (PaintEditor editor) : base (editor) { }

    protected override void Mark (SKCanvas canvas, SKPointI from, SKPointI to)
        => Drawing.StampLine (canvas, from, to, Drawing.SquareStamp (1), Editor.ColorFor (Button));
}

public sealed class BrushTool : FreehandTool
{
    public BrushTool (PaintEditor editor) : base (editor) { }

    protected override void Mark (SKCanvas canvas, SKPointI from, SKPointI to)
        => Drawing.StampLine (canvas, from, to, Drawing.BrushStamp (Settings.Brush), Editor.ColorFor (Button));
}

/// <summary>Erases to the background colour; with the other button, recolours only the foreground colour.</summary>
public sealed class EraserTool : FreehandTool
{
    public EraserTool (PaintEditor editor) : base (editor) { }

    protected override void Mark (SKCanvas canvas, SKPointI from, SKPointI to)
    {
        if (Button == PointerButton.Primary) {
            Drawing.StampLine (canvas, from, to, Drawing.SquareStamp (Settings.EraserSize), Document.Background);
            return;
        }

        var pixels = Bitmaps.Pixels (Document.Image);
        var stride = Document.Image.RowBytes / 4;
        var target = (uint) Document.Foreground.WithAlpha (255);
        var replacement = (uint) Document.Background.WithAlpha (255);
        var size = Settings.EraserSize;

        foreach (var point in Drawing.Line (from, to)) {
            var area = SKRectI.Create (point.X - size / 2, point.Y - size / 2, size, size);

            for (var y = Math.Max (0, area.Top); y < Math.Min (Document.Height, area.Bottom); y++) {
                for (var x = Math.Max (0, area.Left); x < Math.Min (Document.Width, area.Right); x++) {
                    if (pixels[y * stride + x] == target)
                        pixels[y * stride + x] = replacement;
                }
            }
        }
    }
}

public sealed class AirbrushTool : FreehandTool
{
    private readonly Random random = new ();

    public AirbrushTool (PaintEditor editor) : base (editor) { }

    public override void Tick ()
    {
        if (IsDrawing)
            Apply (Position, Position);
    }

    protected override void Mark (SKCanvas canvas, SKPointI from, SKPointI to)
    {
        var radius = Settings.SprayRadius;
        using var paint = Drawing.Fill (Editor.ColorFor (Button));

        for (var i = 0; i < radius * 2; i++) {
            // Uniform over the disc: the square root keeps dots from bunching in the middle.
            var distance = radius * Math.Sqrt (random.NextDouble ());
            var angle = random.NextDouble () * Math.PI * 2;
            var x = to.X + (int) Math.Round (distance * Math.Cos (angle));
            var y = to.Y + (int) Math.Round (distance * Math.Sin (angle));
            canvas.DrawRect (x, y, 1, 1, paint);
        }
    }
}
