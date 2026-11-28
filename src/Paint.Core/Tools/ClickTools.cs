// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using SkiaSharp;

namespace PaintApp.Core.Tools;

public sealed class FillTool : Tool
{
    public FillTool (PaintEditor editor) : base (editor) { }

    public override void PointerDown (SKPointI point, PointerButton button, ToolModifiers modifiers)
    {
        var color = Editor.ColorFor (button);

        if (!Document.Bounds.Contains (point.X, point.Y) || Document.Image.GetPixel (point.X, point.Y) == color)
            return;

        Document.BeginChange ();
        FloodFill.Apply (Document.Image, point, color);
        Document.NotifyChanged ();
        Editor.Invalidate ();
    }
}

public sealed class PickTool : Tool
{
    private PointerButton? held;

    public PickTool (PaintEditor editor) : base (editor) { }

    public override void PointerDown (SKPointI point, PointerButton button, ToolModifiers modifiers)
    {
        held = button;
        Pick (point);
    }

    public override void PointerMove (SKPointI point, ToolModifiers modifiers)
    {
        if (held is not null)
            Pick (point);
    }

    public override void PointerUp (SKPointI point, ToolModifiers modifiers)
    {
        if (held is null)
            return;

        held = null;
        Editor.RestorePreviousTool ();
    }

    private void Pick (SKPointI point)
    {
        if (!Document.Bounds.Contains (point.X, point.Y))
            return;

        var color = Document.Image.GetPixel (point.X, point.Y);

        if (held == PointerButton.Primary)
            Document.Foreground = color;
        else
            Document.Background = color;

        Editor.NotifyColorsChanged ();
    }
}

/// <summary>Toggles between normal size and the magnification chosen in the options box.</summary>
public sealed class MagnifierTool : Tool
{
    public MagnifierTool (PaintEditor editor) : base (editor) { }

    public override void PointerDown (SKPointI point, PointerButton button, ToolModifiers modifiers)
    {
        Editor.RequestZoom (Editor.Zoom > 1 ? 1 : Settings.Magnification, point);
        Editor.RestorePreviousTool ();
    }
}

/// <summary>Drags out the rectangle for text; the view takes the typing.</summary>
public sealed class TextTool : Tool
{
    private SKPointI start, end;
    private bool dragging;

    public TextTool (PaintEditor editor) : base (editor) { }

    public override void PointerDown (SKPointI point, PointerButton button, ToolModifiers modifiers)
    {
        start = end = point;
        dragging = true;
    }

    public override void PointerMove (SKPointI point, ToolModifiers modifiers)
    {
        if (!dragging)
            return;

        end = point;
        Editor.Invalidate ();
    }

    public override void PointerUp (SKPointI point, ToolModifiers modifiers)
    {
        if (!dragging)
            return;

        dragging = false;
        end = point;

        // A click, or a very small drag, gets a box big enough to type in.
        var area = SKRectI.Create (Math.Min (start.X, end.X), Math.Min (start.Y, end.Y),
            Math.Max (120, Math.Abs (end.X - start.X)), Math.Max (24, Math.Abs (end.Y - start.Y)));

        Editor.Invalidate ();
        Editor.RequestText (area);
    }

    public override void DrawPreview (SKCanvas canvas)
    {
        if (!dragging)
            return;

        using var paint = Drawing.Stroke (SKColors.Gray, 1);
        canvas.DrawRect (Drawing.Between (start, end), paint);
    }

    public override bool Cancel ()
    {
        var was = dragging;
        dragging = false;
        Editor.Invalidate ();
        return was;
    }
}
