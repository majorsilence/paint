// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using PaintApp.Core.Tools;
using SkiaSharp;

namespace PaintApp.Core;

/// <summary>The settings of the tool options box.</summary>
public sealed class ToolSettings
{
    public BrushShape Brush { get; set; } = BrushShape.CircleMedium;
    public int LineWidth { get; set; } = 1;
    public FillStyle FillStyle { get; set; } = FillStyle.Outline;
    public int EraserSize { get; set; } = 8;
    public int SprayRadius { get; set; } = 4;
    public int Magnification { get; set; } = 4;

    /// <summary>Whether a moved or pasted selection covers what is behind its background-coloured pixels.</summary>
    public bool OpaqueSelection { get; set; } = true;
}

/// <summary>
/// Everything the user can do to a document, with no UI: the view forwards pointer input here and
/// draws what <see cref="DrawPreview"/> adds on top of the picture.
/// </summary>
public sealed class PaintEditor
{
    private readonly Dictionary<ToolKind, Tool> tools = new ();
    private ToolKind kind = ToolKind.Pencil;
    private ToolKind previous = ToolKind.Pencil;

    public PaintEditor (PaintDocument? document = null)
    {
        Document = document ?? new PaintDocument ();
    }

    public PaintDocument Document { get; }

    public ToolSettings Settings { get; } = new ();

    public Selection? Selection { get; private set; }

    public ToolKind ToolKind {
        get => kind;
        set {
            if (kind == value)
                return;

            Tool.Finish ();

            if (value is not (ToolKind.Select or ToolKind.FreeSelect))
                Deselect ();

            if (kind is not (ToolKind.Pick or ToolKind.Magnifier))
                previous = kind;

            kind = value;
            ToolChanged?.Invoke (this, EventArgs.Empty);
            Invalidate ();
        }
    }

    public Tool Tool {
        get {
            if (!tools.TryGetValue (kind, out var tool))
                tools[kind] = tool = Tool.Create (kind, this);

            return tool;
        }
    }

    /// <summary>The picture needs redrawing: pixels, preview or selection changed.</summary>
    public event EventHandler? Invalidated;

    public event EventHandler? ToolChanged;

    /// <summary>A colour was picked up from the picture.</summary>
    public event EventHandler? ColorsChanged;

    /// <summary>The magnifier asks the view to zoom to this factor around this pixel.</summary>
    public event Action<int, SKPointI>? ZoomRequested;

    /// <summary>The text tool asks the view to take text for this rectangle.</summary>
    public event Action<SKRectI>? TextRequested;

    /// <summary>The view's current zoom, which the magnifier toggles.</summary>
    public int Zoom { get; set; } = 1;

    public void Invalidate () => Invalidated?.Invoke (this, EventArgs.Empty);

    internal void NotifyColorsChanged () => ColorsChanged?.Invoke (this, EventArgs.Empty);

    internal void RequestZoom (int zoom, SKPointI around) => ZoomRequested?.Invoke (zoom, around);

    internal void RequestText (SKRectI area) => TextRequested?.Invoke (area);

    /// <summary>Goes back to the drawing tool used before the picker or magnifier.</summary>
    internal void RestorePreviousTool () => ToolKind = previous;

    public SKColor ColorFor (PointerButton button) => button == PointerButton.Primary ? Document.Foreground : Document.Background;

    public SKColor OtherColor (PointerButton button) => button == PointerButton.Primary ? Document.Background : Document.Foreground;

    public void SwapColors ()
    {
        (Document.Foreground, Document.Background) = (Document.Background, Document.Foreground);
        NotifyColorsChanged ();
    }

    /// <summary>Draws what is not yet part of the picture: a shape being dragged, a floating selection.</summary>
    public void DrawPreview (SKCanvas canvas)
    {
        Selection?.Draw (canvas, ClearColor);
        Tool.DrawPreview (canvas);
    }

    /// <summary>The picture exactly as the user sees it, for saving without ending anything.</summary>
    public SKBitmap Render ()
    {
        var result = Bitmaps.Clone (Document.Image);
        using var canvas = new SKCanvas (result);
        DrawPreview (canvas);
        return result;
    }

    private SKColor? ClearColor => Settings.OpaqueSelection ? null : Document.Background;

    // ── Selection ────────────────────────────────────────────────────────────────────────────────

    internal void SetSelection (Selection? selection)
    {
        Selection?.Dispose ();
        Selection = selection;
        Invalidate ();
    }

    /// <summary>Ends the selection, putting floating pixels down where they are.</summary>
    public void Deselect ()
    {
        if (Selection is null)
            return;

        if (Selection.Floating is not null) {
            using (var canvas = new SKCanvas (Document.Image))
                Selection.Draw (canvas, ClearColor);

            Document.NotifyChanged ();
        }

        SetSelection (null);
    }

    /// <summary>Makes the selection float, remembering the picture first so the move can be undone.</summary>
    internal void LiftSelection (bool leaveCopy)
    {
        if (Selection is null || Selection.Floating is not null)
            return;

        Document.BeginChange ();
        Selection.Lift (Document.Image, leaveCopy ? null : Document.Background);
        Document.NotifyChanged ();
    }

    /// <summary>Puts down a copy of a floating selection without ending it.</summary>
    internal void StampSelection ()
    {
        if (Selection?.Floating is null)
            return;

        using (var canvas = new SKCanvas (Document.Image))
            Selection.Draw (canvas, ClearColor);

        Document.NotifyChanged ();
    }

    public void SelectAll ()
    {
        Tool.Finish ();
        Deselect ();
        ToolKind = ToolKind.Select;
        SetSelection (new Selection (Document.Bounds));
    }

    /// <summary>The selected pixels, or null with no selection. The caller owns the bitmap.</summary>
    public SKBitmap? Copy () => Selection?.Extract (Document.Image);

    public SKBitmap? Cut ()
    {
        var copy = Copy ();
        DeleteSelection ();
        return copy;
    }

    public void DeleteSelection ()
    {
        if (Selection is null)
            return;

        // A floating selection has already left the picture; dropping it is the whole job.
        LiftSelection (leaveCopy: false);
        SetSelection (null);
    }

    /// <summary>Adds <paramref name="pixels"/> (copied) as a floating selection at <paramref name="location"/>.</summary>
    public void Paste (SKBitmap pixels, SKPointI location = default)
    {
        Tool.Finish ();
        Deselect ();
        ToolKind = ToolKind.Select;
        Document.BeginChange ();

        // The picture grows to hold what is pasted into it.
        if (pixels.Width > Document.Width || pixels.Height > Document.Height) {
            Document.Replace (ImageOps.Resize (Document.Image,
                Math.Max (pixels.Width, Document.Width), Math.Max (pixels.Height, Document.Height), Document.Background));
        }

        SetSelection (new Selection (Bitmaps.Clone (pixels), location));
    }

    // ── Commands ─────────────────────────────────────────────────────────────────────────────────

    public void Undo ()
    {
        // Something half drawn, or a selection that has not moved, is what "undo" means first.
        if (Tool.Cancel ())
            return;

        SetSelection (null);
        Document.Undo ();
        Invalidate ();
    }

    public void Redo ()
    {
        Tool.Finish ();
        Deselect ();
        Document.Redo ();
        Invalidate ();
    }

    /// <summary>Applies a transform to the selection if there is one, otherwise to the whole picture.</summary>
    public void Transform (Func<SKBitmap, SKBitmap> transform)
    {
        Tool.Finish ();

        if (Selection is not null) {
            LiftSelection (leaveCopy: false);
            Selection.Replace (transform (Selection.Floating!));
            Document.IsDirty = true;
        } else {
            Document.BeginChange ();
            Document.Replace (transform (Document.Image));
        }

        Invalidate ();
    }

    public void ClearImage ()
    {
        Tool.Cancel ();
        SetSelection (null);
        Document.BeginChange ();
        Document.Image.Erase (Document.Background);
        Document.NotifyChanged ();
        Invalidate ();
    }

    public void ResizeImage (int width, int height)
    {
        Tool.Finish ();
        Deselect ();

        if (width == Document.Width && height == Document.Height)
            return;

        Document.BeginChange ();
        Document.Replace (ImageOps.Resize (Document.Image, width, height, Document.Background));
        Invalidate ();
    }

    public void SetMonochrome (bool monochrome)
    {
        Tool.Finish ();
        Deselect ();

        if (monochrome == Document.IsMonochrome)
            return;

        Document.IsMonochrome = monochrome;

        if (monochrome) {
            Document.BeginChange ();
            Document.Replace (ImageOps.ToMonochrome (Document.Image));
            Document.Foreground = SKColors.Black;
            Document.Background = SKColors.White;
            NotifyColorsChanged ();
        }

        Invalidate ();
    }

    /// <summary>Starts a new, or newly opened, picture. Takes ownership of <paramref name="image"/>.</summary>
    public void Load (SKBitmap image)
    {
        Tool.Cancel ();
        SetSelection (null);
        Document.Reset (image);
        Invalidate ();
    }

    /// <summary>Writes text into the rectangle the text tool selected, wrapping at its width.</summary>
    public void CommitText (SKRectI area, string text, SKFont font, bool underline, bool opaque)
    {
        if (string.IsNullOrEmpty (text))
            return;

        Document.BeginChange ();
        TextRenderer.Draw (Document.Image, area, text, font, Document.Foreground, opaque ? Document.Background : null, underline);
        Document.NotifyChanged ();
        Invalidate ();
    }
}
