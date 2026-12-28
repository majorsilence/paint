// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using SkiaSharp;

namespace PaintApp.Core.Tools;

/// <summary>
/// A shape shown as a preview while it is being made and drawn into the picture when finished, using
/// the same drawing code for both.
/// </summary>
public abstract class ShapeTool : Tool
{
    protected ShapeTool (PaintEditor editor) : base (editor) { }

    protected bool Active { get; set; }

    protected bool Dragging { get; set; }

    protected PointerButton Button { get; set; }

    public override void DrawPreview (SKCanvas canvas)
    {
        if (Active)
            DrawShape (canvas);
    }

    public override void Finish ()
    {
        if (Active)
            Commit ();
    }

    public override bool Cancel ()
    {
        if (!Active)
            return false;

        Reset ();
        Editor.Invalidate ();
        return true;
    }

    protected virtual void Reset () => Active = Dragging = false;

    protected void Commit ()
    {
        Document.BeginChange ();

        using (var canvas = new SKCanvas (Document.Image))
            DrawShape (canvas);

        Reset ();
        Document.NotifyChanged ();
        Editor.Invalidate ();
    }

    protected abstract void DrawShape (SKCanvas canvas);
}

public sealed class LineTool : ShapeTool
{
    private SKPointI start, end;

    public LineTool (PaintEditor editor) : base (editor) { }

    public override void PointerDown (SKPointI point, PointerButton button, ToolModifiers modifiers)
    {
        if (Active) {
            Cancel ();
            return;
        }

        Active = Dragging = true;
        Button = button;
        start = end = point;
        Editor.Invalidate ();
    }

    public override void PointerMove (SKPointI point, ToolModifiers modifiers)
    {
        if (!Dragging)
            return;

        end = modifiers.HasFlag (ToolModifiers.Shift) ? Drawing.Snap45 (start, point) : point;
        Editor.Invalidate ();
    }

    public override void PointerUp (SKPointI point, ToolModifiers modifiers)
    {
        if (!Dragging)
            return;

        PointerMove (point, modifiers);
        Commit ();
    }

    protected override void DrawShape (SKCanvas canvas)
    {
        using var paint = Drawing.Stroke (Editor.ColorFor (Button), Settings.LineWidth);
        canvas.DrawLine (Drawing.Center (start), Drawing.Center (end), paint);
    }
}

public enum BoxShape { Rectangle, Ellipse, Rounded }

/// <summary>Rectangle, ellipse and rounded rectangle: dragged corner to corner.</summary>
public sealed class BoxTool : ShapeTool
{
    private readonly BoxShape shape;
    private SKPointI start, end;

    public BoxTool (PaintEditor editor, BoxShape shape) : base (editor)
    {
        this.shape = shape;
    }

    public override void PointerDown (SKPointI point, PointerButton button, ToolModifiers modifiers)
    {
        if (Active) {
            Cancel ();
            return;
        }

        Active = Dragging = true;
        Button = button;
        start = end = point;
    }

    public override void PointerMove (SKPointI point, ToolModifiers modifiers)
    {
        if (!Dragging)
            return;

        end = modifiers.HasFlag (ToolModifiers.Shift) ? Drawing.SnapSquare (start, point) : point;
        Editor.Invalidate ();
    }

    public override void PointerUp (SKPointI point, ToolModifiers modifiers)
    {
        if (!Dragging)
            return;

        PointerMove (point, modifiers);

        // A click without a drag draws nothing.
        if (start == end)
            Cancel ();
        else
            Commit ();
    }

    protected override void DrawShape (SKCanvas canvas)
    {
        var bounds = Drawing.Between (start, end);
        using var builder = new SKPathBuilder ();

        switch (shape) {
            case BoxShape.Rectangle:
                builder.AddRect (bounds);
                break;
            case BoxShape.Ellipse:
                builder.AddOval (bounds);
                break;
            default:
                var radius = Math.Min (8, Math.Min (bounds.Width, bounds.Height) / 2);
                builder.AddRoundRect (bounds, radius, radius);
                break;
        }

        using var path = builder.Detach ();
        Drawing.Shape (canvas, path, Settings.FillStyle, Editor.ColorFor (Button), Editor.OtherColor (Button), Settings.LineWidth);
    }
}

/// <summary>Drag a line, then drag twice more to bend it.</summary>
public sealed class CurveTool : ShapeTool
{
    private SKPointI start, end, control1, control2;
    private int stage;

    public CurveTool (PaintEditor editor) : base (editor) { }

    public override void PointerDown (SKPointI point, PointerButton button, ToolModifiers modifiers)
    {
        if (!Active) {
            Active = true;
            Button = button;
            stage = 0;
            start = end = control1 = control2 = point;
        }

        Dragging = true;
        Bend (point, modifiers);
    }

    public override void PointerMove (SKPointI point, ToolModifiers modifiers)
    {
        if (Dragging)
            Bend (point, modifiers);
    }

    public override void PointerUp (SKPointI point, ToolModifiers modifiers)
    {
        if (!Dragging)
            return;

        Bend (point, modifiers);
        Dragging = false;

        if (++stage == 3)
            Commit ();
    }

    private void Bend (SKPointI point, ToolModifiers modifiers)
    {
        switch (stage) {
            case 0:
                end = modifiers.HasFlag (ToolModifiers.Shift) ? Drawing.Snap45 (start, point) : point;
                control1 = start;
                control2 = end;
                break;
            case 1:
                control1 = control2 = point;
                break;
            default:
                control2 = point;
                break;
        }

        Editor.Invalidate ();
    }

    protected override void DrawShape (SKCanvas canvas)
    {
        using var paint = Drawing.Stroke (Editor.ColorFor (Button), Settings.LineWidth);
        using var builder = new SKPathBuilder ();
        builder.MoveTo (Drawing.Center (start));
        builder.CubicTo (Drawing.Center (control1), Drawing.Center (control2), Drawing.Center (end));
        using var path = builder.Detach ();
        canvas.DrawPath (path, paint);
    }
}

/// <summary>
/// Drag the first side, then click each further corner. Double-click, or click on the first corner,
/// to close the shape.
/// </summary>
public sealed class PolygonTool : ShapeTool
{
    private const int CloseDistance = 4;
    private readonly List<SKPointI> points = new ();
    private bool closed;

    public PolygonTool (PaintEditor editor) : base (editor) { }

    public override void PointerDown (SKPointI point, PointerButton button, ToolModifiers modifiers)
    {
        if (!Active) {
            Active = true;
            Button = button;
            points.Add (point);
        }

        points.Add (point);
        Dragging = true;
        Editor.Invalidate ();
    }

    public override void PointerMove (SKPointI point, ToolModifiers modifiers)
    {
        if (!Dragging)
            return;

        points[^1] = modifiers.HasFlag (ToolModifiers.Shift) ? Drawing.Snap45 (points[^2], point) : point;
        Editor.Invalidate ();
    }

    public override void PointerUp (SKPointI point, ToolModifiers modifiers)
    {
        if (!Dragging)
            return;

        PointerMove (point, modifiers);
        Dragging = false;

        if (points.Count > 2 && Near (points[^1], points[0])) {
            points.RemoveAt (points.Count - 1);
            Close ();
        }
    }

    public override void DoubleClick (SKPointI point)
    {
        if (Active)
            Close ();
    }

    public override void Finish ()
    {
        if (Active)
            Close ();
    }

    protected override void Reset ()
    {
        base.Reset ();
        points.Clear ();
        closed = false;
    }

    private void Close ()
    {
        closed = true;
        Commit ();
    }

    private static bool Near (SKPointI a, SKPointI b)
        => Math.Abs (a.X - b.X) <= CloseDistance && Math.Abs (a.Y - b.Y) <= CloseDistance;

    protected override void DrawShape (SKCanvas canvas)
    {
        using var builder = new SKPathBuilder ();
        builder.MoveTo (Drawing.Center (points[0]));

        foreach (var point in points.Skip (1))
            builder.LineTo (Drawing.Center (point));

        if (closed)
            builder.Close ();

        using var path = builder.Detach ();

        if (closed) {
            Drawing.Shape (canvas, path, Settings.FillStyle, Editor.ColorFor (Button), Editor.OtherColor (Button), Settings.LineWidth);
        } else {
            using var paint = Drawing.Stroke (Editor.ColorFor (Button), Settings.LineWidth);
            canvas.DrawPath (path, paint);
        }
    }
}
