// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using System.Drawing;
using Majorsilence.Forms;
using PaintApp.Core;
using SkiaSharp;

namespace PaintApp.Controls;

/// <summary>The canvas and its scroll bars.</summary>
public sealed class CanvasArea : Panel
{
    private readonly PaintEditor editor;
    private readonly VerticalScrollBar vertical = new () { Visible = false };
    private readonly HorizontalScrollBar horizontal = new () { Visible = false };
    private double pinchBase = 1;
    private double lastPinchScale = 1;

    public CanvasArea (PaintEditor editor)
    {
        this.editor = editor;
        View = new CanvasView (editor);

        Controls.Add (View);
        Controls.Add (vertical);
        Controls.Add (horizontal);

        vertical.ValueChanged += (_, _) => View.ScrollOffset = new Point (View.ScrollOffset.X, vertical.Value);
        horizontal.ValueChanged += (_, _) => View.ScrollOffset = new Point (horizontal.Value, View.ScrollOffset.Y);
        View.MouseWheel += (_, e) => ScrollBy (0, e.Delta > 0 ? -48 : 48);
        View.Pinch += OnPinch;
        // A one-finger drag draws. Android also reports it as a scroll gesture, with inertia afterwards,
        // so the gesture is swallowed: panning is done with the scroll bars.
        View.ScrollGesture += (_, e) => e.Handled = true;

        Resize += (_, _) => UpdateScrollBars ();
        editor.Document.Changed += (_, _) => UpdateScrollBars ();
    }

    public CanvasView View { get; }

    /// <summary>Raised before the zoom changes, so text being typed can be put down first.</summary>
    public event EventHandler? ZoomChanging;

    public static readonly int[] ZoomLevels = { 1, 2, 4, 6, 8 };

    /// <summary>Changes the zoom, keeping <paramref name="around"/> (a picture pixel) in sight.</summary>
    public void SetZoom (int zoom, SKPointI? around = null)
    {
        zoom = Math.Clamp (zoom, 1, 8);
        ZoomChanging?.Invoke (this, EventArgs.Empty);
        editor.Zoom = zoom;
        UpdateScrollBars ();

        if (zoom == 1) {
            ScrollTo (0, 0);
        } else if (around is { } point) {
            ScrollTo (point.X * zoom - View.Width / 2, point.Y * zoom - View.Height / 2);
        }

        View.Invalidate ();
        editor.Invalidate ();
    }

    public void ScrollBy (int x, int y) => ScrollTo (View.ScrollOffset.X + x, View.ScrollOffset.Y + y);

    private void ScrollTo (int x, int y)
    {
        var content = View.ContentSize;
        x = Math.Clamp (x, 0, Math.Max (0, content.Width - View.Width));
        y = Math.Clamp (y, 0, Math.Max (0, content.Height - View.Height));

        View.ScrollOffset = new Point (x, y);

        if (horizontal.Visible)
            horizontal.Value = x;

        if (vertical.Visible)
            vertical.Value = y;
    }

    public void UpdateScrollBars ()
    {
        var content = View.ContentSize;
        var thickness = vertical.Width > 0 ? vertical.Width : 16;

        var showHorizontal = content.Width > Width;
        var showVertical = content.Height > Height - (showHorizontal ? thickness : 0);
        showHorizontal = content.Width > Width - (showVertical ? thickness : 0);

        var width = Math.Max (1, Width - (showVertical ? thickness : 0));
        var height = Math.Max (1, Height - (showHorizontal ? thickness : 0));

        View.SetBounds (0, 0, width, height);
        vertical.SetBounds (width, 0, thickness, height);
        horizontal.SetBounds (0, height, width, thickness);
        vertical.Visible = showVertical;
        horizontal.Visible = showHorizontal;

        Configure (horizontal, content.Width, width);
        Configure (vertical, content.Height, height);
        ScrollTo (View.ScrollOffset.X, View.ScrollOffset.Y);
    }

    private static void Configure (ScrollBar bar, int content, int page)
    {
        bar.Minimum = 0;
        bar.LargeChange = Math.Max (1, page);
        bar.SmallChange = 16;

        // WinForms semantics: the largest value reachable is Maximum - LargeChange + 1.
        bar.Maximum = Math.Max (0, content - 1);
    }

    private void OnPinch (object? sender, PinchGestureEventArgs e)
    {
        View.CancelStroke ();

        // Scale is measured from the start of the gesture, so a value near 1 after a larger or smaller
        // one means a new gesture has begun.
        if (Math.Abs (e.Scale - 1) < 0.05 && Math.Abs (lastPinchScale - 1) > 0.15)
            pinchBase = editor.Zoom;

        lastPinchScale = e.Scale;

        var wanted = pinchBase * e.Scale;
        var zoom = ZoomLevels.MinBy (level => Math.Abs (level - wanted));

        if (zoom != editor.Zoom)
            SetZoom (zoom, View.ToImage (e.Location));
    }
}
