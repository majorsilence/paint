// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using SkiaSharp;

namespace PaintApp.Core.Tools;

/// <summary>The sixteen tools, in the order of the tool box.</summary>
public enum ToolKind
{
    FreeSelect, Select,
    Eraser, Fill,
    Pick, Magnifier,
    Pencil, Brush,
    Airbrush, Text,
    Line, Curve,
    Rectangle, Polygon,
    Ellipse, RoundedRectangle,
}

public enum PointerButton { Primary, Secondary }

[Flags]
public enum ToolModifiers { None = 0, Shift = 1, Control = 2 }

/// <summary>One tool's response to the pointer. Coordinates are picture pixels and may lie outside it.</summary>
public abstract class Tool
{
    protected Tool (PaintEditor editor)
    {
        Editor = editor;
    }

    protected PaintEditor Editor { get; }

    protected PaintDocument Document => Editor.Document;

    protected ToolSettings Settings => Editor.Settings;

    public virtual void PointerDown (SKPointI point, PointerButton button, ToolModifiers modifiers) { }

    public virtual void PointerMove (SKPointI point, ToolModifiers modifiers) { }

    public virtual void PointerUp (SKPointI point, ToolModifiers modifiers) { }

    public virtual void DoubleClick (SKPointI point) { }

    /// <summary>Called many times a second while the view is open; only the airbrush cares.</summary>
    public virtual void Tick () { }

    public virtual void DrawPreview (SKCanvas canvas) { }

    /// <summary>Completes anything half done, because the tool is being left.</summary>
    public virtual void Finish () { }

    /// <summary>Abandons anything half done.</summary>
    /// <returns>Whether there was anything to abandon.</returns>
    public virtual bool Cancel () => false;

    internal static Tool Create (ToolKind kind, PaintEditor editor) => kind switch {
        ToolKind.FreeSelect => new SelectTool (editor, freeForm: true),
        ToolKind.Select => new SelectTool (editor, freeForm: false),
        ToolKind.Eraser => new EraserTool (editor),
        ToolKind.Fill => new FillTool (editor),
        ToolKind.Pick => new PickTool (editor),
        ToolKind.Magnifier => new MagnifierTool (editor),
        ToolKind.Pencil => new PencilTool (editor),
        ToolKind.Brush => new BrushTool (editor),
        ToolKind.Airbrush => new AirbrushTool (editor),
        ToolKind.Text => new TextTool (editor),
        ToolKind.Line => new LineTool (editor),
        ToolKind.Curve => new CurveTool (editor),
        ToolKind.Rectangle => new BoxTool (editor, BoxShape.Rectangle),
        ToolKind.Polygon => new PolygonTool (editor),
        ToolKind.Ellipse => new BoxTool (editor, BoxShape.Ellipse),
        ToolKind.RoundedRectangle => new BoxTool (editor, BoxShape.Rounded),
        _ => throw new ArgumentOutOfRangeException (nameof (kind)),
    };
}
