// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using System.Drawing;
using Majorsilence.Forms;
using PaintApp.Core;
using PaintApp.Core.Tools;
using SkiaSharp;

namespace PaintApp.Controls;

/// <summary>The drawing surface: shows the picture at the current zoom and turns mouse input into tool input.</summary>
/// <remarks>
/// It derives from ScrollBar only to get finger drawing. On Android, iOS and in the browser
/// Majorsilence.Forms turns any touch drag into a scroll gesture and releases the mouse press, and the
/// one control type it leaves alone is ScrollBar. See FRAMEWORK_NOTES.md.
/// </remarks>
public sealed class CanvasView : ScrollBar
{
    public const int ImageMargin = 4;
    private const int HandleSize = 5;

    private static readonly SKColor Backdrop = new (0xFF808080);
    private static readonly SKColor HandleColor = new (0xFF000080);

    private readonly PaintEditor editor;
    private Point scroll;
    private MouseButtons held;
    private Size resizing;           // the size being dragged out by a resize handle
    private int resizeHandle = -1;   // 0 right, 1 bottom, 2 corner

    public CanvasView (PaintEditor editor)
    {
        this.editor = editor;
        SetStyle (ControlStyles.Selectable, true);
        TabStop = true;
    }

    /// <summary>Raised when a press on the surface should first end something, such as text entry.</summary>
    public Func<bool>? InterceptPress { get; set; }

    /// <summary>A button went down on the picture, and came up again.</summary>
    /// <remarks>Control.MouseDown and MouseUp are not raised: they come from the ScrollBar base this
    /// control deliberately does not call.</remarks>
    public event Action<bool>? StrokeChanged;

    /// <summary>The view was zoomed or scrolled.</summary>
    public event EventHandler? ViewChanged;

    /// <summary>The pointer's pixel position, or null when it is not over the picture.</summary>
    public event Action<SKPointI?>? PointerPositionChanged;

    /// <summary>How far the view is scrolled, in view units.</summary>
    public Point ScrollOffset {
        get => scroll;
        set {
            if (scroll == value)
                return;

            scroll = value;
            ViewChanged?.Invoke (this, EventArgs.Empty);
            Invalidate ();
        }
    }

    public int Zoom => editor.Zoom;

    public bool ShowGrid { get; set; }

    /// <summary>Where picture pixel (0, 0) is drawn.</summary>
    public Point Origin => new (ImageMargin - scroll.X, ImageMargin - scroll.Y);

    /// <summary>The room the picture and its resize handles take at the current zoom.</summary>
    public Size ContentSize => new (editor.Document.Width * Zoom + ImageMargin * 2 + HandleSize, editor.Document.Height * Zoom + ImageMargin * 2 + HandleSize);

    public SKPointI ToImage (Point point)
        => new ((int) Math.Floor ((point.X - Origin.X) / (double) Zoom), (int) Math.Floor ((point.Y - Origin.Y) / (double) Zoom));

    public Rectangle ToView (SKRectI area)
        => new (Origin.X + area.Left * Zoom, Origin.Y + area.Top * Zoom, area.Width * Zoom, area.Height * Zoom);

    /// <summary>Abandons a stroke in progress, for when the touch turns out to be a pinch.</summary>
    public void CancelStroke ()
    {
        if (held == MouseButtons.None)
            return;

        held = MouseButtons.None;
        StrokeChanged?.Invoke (false);
        editor.Tool.Cancel ();
        Invalidate ();
    }

    protected override void OnMouseDown (MouseEventArgs e)
    {
        if (InterceptPress?.Invoke () == true)
            return;

        Focus ();

        if (e.Button is not (MouseButtons.Left or MouseButtons.Right))
            return;

        if (held == MouseButtons.None && e.Button == MouseButtons.Left) {
            var handle = HandleAt (e.Location);

            if (handle >= 0) {
                resizeHandle = handle;
                resizing = new Size (editor.Document.Width, editor.Document.Height);
                Capture = true;
                return;
            }
        }

        held = e.Button;
        Capture = true;
        editor.Tool.PointerDown (ToImage (e.Location), e.Button == MouseButtons.Right ? PointerButton.Secondary : PointerButton.Primary, ModifiersOf (e));
        StrokeChanged?.Invoke (true);
        Invalidate ();
    }

    protected override void OnMouseMove (MouseEventArgs e)
    {
        var point = ToImage (e.Location);
        PointerPositionChanged?.Invoke (editor.Document.Bounds.Contains (point.X, point.Y) ? point : null);

        if (resizeHandle >= 0) {
            var width = resizeHandle == 1 ? editor.Document.Width : Math.Clamp (point.X, 1, Bitmaps.MaxSide);
            var height = resizeHandle == 0 ? editor.Document.Height : Math.Clamp (point.Y, 1, Bitmaps.MaxSide);
            resizing = new Size (width, height);
            Invalidate ();
        } else if (held != MouseButtons.None) {
            editor.Tool.PointerMove (point, ModifiersOf (e));
        } else {
            var cursor = HandleAt (e.Location) switch {
                0 => Cursors.SizeWE,
                1 => Cursors.SizeNS,
                2 => Cursors.SizeNWSE,
                _ => Cursors.Cross,
            };

            if (Cursor != cursor)
                Cursor = cursor;
        }
    }

    protected override void OnMouseUp (MouseEventArgs e)
    {
        if (resizeHandle >= 0) {
            resizeHandle = -1;
            Capture = false;
            editor.ResizeImage (resizing.Width, resizing.Height);
            Invalidate ();
        } else if (held != MouseButtons.None && e.Button == held) {
            held = MouseButtons.None;
            Capture = false;
            StrokeChanged?.Invoke (false);
            editor.Tool.PointerUp (ToImage (e.Location), ModifiersOf (e));
            Invalidate ();
        } else if (held != MouseButtons.None && e.Button is MouseButtons.Left or MouseButtons.Right) {
            // The other button, pressed during a drag, takes it back.
            CancelStroke ();
        }
    }

    protected override void OnDoubleClick (MouseEventArgs e)
    {
        base.OnDoubleClick (e);
        editor.Tool.DoubleClick (ToImage (e.Location));
    }

    protected override void OnMouseLeave (EventArgs e)
    {
        base.OnMouseLeave (e);
        PointerPositionChanged?.Invoke (null);
    }

    protected override void OnKeyDown (KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape) {
            CancelStroke ();
            editor.Tool.Cancel ();
            editor.Deselect ();
            e.Handled = true;
        } else if (e.KeyCode == Keys.Delete) {
            editor.DeleteSelection ();
            e.Handled = true;
        }

        base.OnKeyDown (e);
    }

    // The ScrollBar this derives from would otherwise draw a track and thumb.
    protected override void OnPaintBackground (PaintEventArgs e) => e.Canvas.Clear (Backdrop);

    protected override void OnPaint (PaintEventArgs e)
    {
        var canvas = e.Canvas;
        var origin = Origin;
        var target = SKRect.Create (origin.X, origin.Y, editor.Document.Width * Zoom, editor.Document.Height * Zoom);

        using (var composite = editor.Render ())
        using (var image = SKImage.FromBitmap (composite))
            canvas.DrawImage (image, target, new SKSamplingOptions (SKFilterMode.Nearest));

        if (ShowGrid && Zoom >= 4)
            DrawGrid (canvas, target);

        if (editor.Selection is { } selection)
            DrawMarquee (canvas, ToView (selection.Bounds));

        if (resizeHandle >= 0) {
            DrawMarquee (canvas, new Rectangle (origin.X, origin.Y, resizing.Width * Zoom, resizing.Height * Zoom));
        } else {
            using var paint = new SKPaint { Color = HandleColor };

            foreach (var handle in Handles ())
                canvas.DrawRect (SKRect.Create (handle.X, handle.Y, handle.Width, handle.Height), paint);
        }
    }

    private static ToolModifiers ModifiersOf (MouseEventArgs e)
        => (e.Shift ? ToolModifiers.Shift : 0) | (e.Control ? ToolModifiers.Control : 0);

    // Right edge, bottom edge, corner: in that order.
    private Rectangle[] Handles ()
    {
        var area = ToView (editor.Document.Bounds);

        return new[] {
            new Rectangle (area.Right, area.Top + area.Height / 2 - HandleSize / 2, HandleSize, HandleSize),
            new Rectangle (area.Left + area.Width / 2 - HandleSize / 2, area.Bottom, HandleSize, HandleSize),
            new Rectangle (area.Right, area.Bottom, HandleSize, HandleSize),
        };
    }

    private int HandleAt (Point point)
    {
        var handles = Handles ();

        for (var i = 0; i < handles.Length; i++) {
            var area = handles[i];
            area.Inflate (3, 3);

            // A handle sits just outside the picture; its padding must not take presses from inside it.
            if (area.Contains (point) && !ToView (editor.Document.Bounds).Contains (point))
                return i;
        }

        return -1;
    }

    private void DrawGrid (SKCanvas canvas, SKRect target)
    {
        using var paint = new SKPaint { Color = new SKColor (0xFF808080), StrokeWidth = 0, Style = SKPaintStyle.Stroke };
        var clip = canvas.LocalClipBounds;

        for (var x = target.Left; x <= Math.Min (target.Right, clip.Right); x += Zoom)
            canvas.DrawLine (x, target.Top, x, target.Bottom, paint);

        for (var y = target.Top; y <= Math.Min (target.Bottom, clip.Bottom); y += Zoom)
            canvas.DrawLine (target.Left, y, target.Right, y, paint);
    }

    private static void DrawMarquee (SKCanvas canvas, Rectangle area)
    {
        var bounds = new SKRect (area.Left + 0.5f, area.Top + 0.5f, area.Right - 0.5f, area.Bottom - 0.5f);
        using var under = new SKPaint { Color = SKColors.White, Style = SKPaintStyle.Stroke };
        using var dashes = SKPathEffect.CreateDash (new[] { 4f, 4f }, 0);
        using var over = new SKPaint { Color = HandleColor, Style = SKPaintStyle.Stroke, PathEffect = dashes };
        canvas.DrawRect (bounds, under);
        canvas.DrawRect (bounds, over);
    }
}
