// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using SkiaSharp;

namespace PaintApp.Core.Tools;

/// <summary>
/// Rectangular or free-form selection. Drag inside the selection to move it; with Control, to move a
/// copy; with Shift, to leave a trail.
/// </summary>
public sealed class SelectTool : Tool
{
    private readonly bool freeForm;
    private readonly List<SKPointI> trace = new ();
    private SKPointI start, current, grab;
    private bool selecting, moving;
    private ToolModifiers moveModifiers;

    public SelectTool (PaintEditor editor, bool freeForm) : base (editor)
    {
        this.freeForm = freeForm;
    }

    public override void PointerDown (SKPointI point, PointerButton button, ToolModifiers modifiers)
    {
        if (Editor.Selection is { } selection && selection.Contains (point)) {
            var copy = modifiers.HasFlag (ToolModifiers.Control);
            var floating = selection.Floating is not null;

            if (!floating)
                Editor.LiftSelection (leaveCopy: copy);
            else if (copy) {
                Document.BeginChange ();
                Editor.StampSelection ();
            }

            moving = true;
            moveModifiers = modifiers;
            grab = new SKPointI (point.X - selection.Bounds.Left, point.Y - selection.Bounds.Top);
            Editor.Invalidate ();
            return;
        }

        Editor.Deselect ();
        selecting = true;
        start = current = Clamp (point);
        trace.Clear ();
        trace.Add (start);
    }

    public override void PointerMove (SKPointI point, ToolModifiers modifiers)
    {
        if (moving && Editor.Selection is { } selection) {
            if (moveModifiers.HasFlag (ToolModifiers.Shift))
                Editor.StampSelection ();

            var to = new SKPointI (point.X - grab.X, point.Y - grab.Y);

            // A floating selection that moves again is a change, even if the picture was just saved.
            if (to != new SKPointI (selection.Bounds.Left, selection.Bounds.Top))
                Document.IsDirty = true;

            selection.MoveTo (to);
            Editor.Invalidate ();
        } else if (selecting) {
            current = Clamp (point);

            if (freeForm)
                trace.Add (current);

            Editor.Invalidate ();
        }
    }

    public override void PointerUp (SKPointI point, ToolModifiers modifiers)
    {
        PointerMove (point, modifiers);
        moving = false;

        if (!selecting)
            return;

        selecting = false;
        var selection = freeForm ? FreeFormSelection () : RectangleSelection ();
        Editor.SetSelection (selection);
    }

    public override void DrawPreview (SKCanvas canvas)
    {
        if (!selecting)
            return;

        using var paint = Drawing.Stroke (SKColors.Gray, 1);

        if (!freeForm) {
            canvas.DrawRect (Drawing.Between (start, current), paint);
            return;
        }

        for (var i = 1; i < trace.Count; i++)
            canvas.DrawLine (Drawing.Center (trace[i - 1]), Drawing.Center (trace[i]), paint);
    }

    public override void Finish ()
    {
        selecting = moving = false;
    }

    public override bool Cancel ()
    {
        if (!selecting)
            return false;

        selecting = false;
        Editor.Invalidate ();
        return true;
    }

    private SKPointI Clamp (SKPointI point)
        => new (Math.Clamp (point.X, 0, Document.Width - 1), Math.Clamp (point.Y, 0, Document.Height - 1));

    private Selection? RectangleSelection ()
    {
        // A click with no drag only ends the previous selection.
        if (start == current)
            return null;

        return new Selection (new SKRectI (
            Math.Min (start.X, current.X), Math.Min (start.Y, current.Y),
            Math.Max (start.X, current.X) + 1, Math.Max (start.Y, current.Y) + 1));
    }

    private Selection? FreeFormSelection ()
    {
        int left = trace.Min (p => p.X), top = trace.Min (p => p.Y);
        var bounds = new SKRectI (left, top, trace.Max (p => p.X) + 1, trace.Max (p => p.Y) + 1);

        if (trace.Count < 3 || bounds.Width < 2 || bounds.Height < 2)
            return null;

        using var builder = new SKPathBuilder ();
        builder.MoveTo (trace[0].X - left, trace[0].Y - top);

        foreach (var point in trace.Skip (1))
            builder.LineTo (point.X - left, point.Y - top);

        builder.Close ();
        return new Selection (bounds, builder.Detach ());
    }
}
