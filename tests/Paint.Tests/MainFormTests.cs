// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.Forms.Headless;
using PaintApp.Core;
using PaintApp.Core.Tools;
using PaintApp.Dialogs;
using SkiaSharp;
using Xunit;

namespace PaintApp.Tests;

/// <summary>The window driven by simulated input, the way a user would.</summary>
public sealed class MainFormTests : IDisposable
{
    private readonly MainForm form;

    public MainFormTests ()
    {
        HeadlessRenderer.Use ();

        // Without chrome, window coordinates are client coordinates.
        form = new MainForm { FormBorderStyle = FormBorderStyle.None };
        form.Show ();
        Render ();
    }

    public void Dispose ()
    {
        form.Editor.Document.IsDirty = false;
        form.Close ();
        form.Dispose ();
    }

    private void Render () => HeadlessRenderer.CapturePng (form, 800, 600);

    private static Point WindowPoint (Control control, int x, int y)
    {
        for (var c = control; c.Parent is not null; c = c.Parent)
            (x, y) = (x + c.Left, y + c.Top);

        return new Point (x, y);
    }

    private void Click (Control control, int x, int y, MouseButtons button = MouseButtons.Left)
    {
        var at = WindowPoint (control, x, y);
        HeadlessRenderer.Click (form, at.X, at.Y, button);
    }

    /// <summary>Drags across the picture, in picture pixels at 100%.</summary>
    private void Drag (int x1, int y1, int x2, int y2, MouseButtons button = MouseButtons.Left)
    {
        var origin = form.Canvas.Origin;
        var from = WindowPoint (form.Canvas, origin.X + x1, origin.Y + y1);
        var to = WindowPoint (form.Canvas, origin.X + x2, origin.Y + y2);

        HeadlessRenderer.MouseDown (form, from.X, from.Y, button);
        HeadlessRenderer.MouseMove (form, to.X, to.Y, button);
        HeadlessRenderer.MouseUp (form, to.X, to.Y, button);
        Render ();
    }

    private void Choose (ToolKind kind)
    {
        var cell = form.ToolBox.ToolBounds (kind);
        Click (form.ToolBox, cell.X + cell.Width / 2, cell.Y + cell.Height / 2);
    }

    private SKColor Pixel (int x, int y) => form.Editor.Document.Image.GetPixel (x, y);

    [Fact]
    public void Dragging_on_the_canvas_draws_with_the_pencil ()
    {
        Drag (10, 10, 60, 10);

        Assert.Equal (SKColors.Black, Pixel (35, 10));
        Assert.Equal (SKColors.White, Pixel (35, 12));
    }

    [Fact]
    public void Tool_box_click_changes_the_tool ()
    {
        Choose (ToolKind.Rectangle);
        Assert.Equal (ToolKind.Rectangle, form.Editor.ToolKind);

        Drag (10, 10, 60, 40);
        Assert.Equal (SKColors.Black, Pixel (10, 25));
        Assert.Equal (SKColors.White, Pixel (30, 25));
    }

    [Fact]
    public void Colour_box_buttons_set_foreground_and_background ()
    {
        var red = form.ColorBox.SwatchBounds (16);
        var lime = form.ColorBox.SwatchBounds (18);
        Click (form.ColorBox, red.X + 3, red.Y + 3);
        Click (form.ColorBox, lime.X + 3, lime.Y + 3, MouseButtons.Right);

        Assert.Equal (SKColors.Red, form.Editor.Document.Foreground);
        Assert.Equal (SKColors.Lime, form.Editor.Document.Background);

        Drag (10, 10, 20, 10, MouseButtons.Right);
        Assert.Equal (SKColors.Lime, Pixel (15, 10));
    }

    [Fact]
    public void Clicking_the_current_colours_swaps_them ()
    {
        Click (form.ColorBox, 8, 8);

        Assert.Equal (SKColors.White, form.Editor.Document.Foreground);
    }

    [Fact]
    public void Zoomed_drawing_lands_on_the_picture_pixel_under_the_pointer ()
    {
        form.CanvasArea.SetZoom (4);
        Render ();
        var origin = form.Canvas.Origin;
        var at = WindowPoint (form.Canvas, origin.X + 7 * 4 + 2, origin.Y + 9 * 4 + 2);
        HeadlessRenderer.Click (form, at.X, at.Y);

        Assert.Equal (SKColors.Black, Pixel (7, 9));
        Assert.Equal (SKColors.White, Pixel (8, 9));
    }

    [Fact]
    public void Dragging_the_corner_handle_resizes_the_picture ()
    {
        form.Editor.Load (Bitmaps.Create (100, 80, SKColors.White));
        Render ();

        Drag (101, 81, 150, 120);

        Assert.Equal ((150, 120), (form.Editor.Document.Width, form.Editor.Document.Height));
    }

    // Android reports a one-finger drag both as pointer moves and as a scroll gesture, and goes on
    // sending gestures (inertia) after the finger lifts.
    [Fact]
    public void A_scroll_gesture_never_moves_the_picture_under_a_finger ()
    {
        form.CanvasArea.SetZoom (4);
        Render ();
        var at = WindowPoint (form.Canvas, 100, 100);

        HeadlessRenderer.MouseDown (form, at.X, at.Y);
        HeadlessRenderer.ScrollGesture (form, at.X, at.Y, -40, -40);
        HeadlessRenderer.MouseUp (form, at.X, at.Y);
        HeadlessRenderer.ScrollGesture (form, at.X, at.Y, -40, -40);

        Assert.Equal (Point.Empty, form.Canvas.ScrollOffset);
    }

    [Fact]
    public void Control_S_saves_through_the_save_dialog ()
    {
        var path = Path.Combine (Path.GetTempPath (), $"paint-test-{Guid.NewGuid ():N}.png");
        HeadlessRenderer.SaveFileResponse = _ => path;

        try {
            using var pump = HeadlessRenderer.UseSynchronizationContext ();
            Drag (10, 10, 60, 10);
            Assert.True (form.Editor.Document.IsDirty);

            HeadlessRenderer.KeyDown (form, Keys.Control | Keys.S);
            HeadlessRenderer.PumpUntil (() => !form.Editor.Document.IsDirty, TimeSpan.FromSeconds (5));

            using var saved = SKBitmap.Decode (path);
            Assert.Equal (SKColors.Black, saved.GetPixel (35, 10));
            Assert.Equal ($"{Path.GetFileName (path)} - Paint", form.Text);
        } finally {
            HeadlessRenderer.SaveFileResponse = null;
            File.Delete (path);
        }
    }

    [Theory]
    [InlineData ("200", 200, true)]
    [InlineData ("200", 200, false)]
    [InlineData ("99999", Bitmaps.MaxSide, false)]
    [InlineData ("-", 640, false)]
    public void A_size_typed_in_Attributes_is_used_and_held_to_its_limits (string typed, int expected, bool pressEnter)
    {
        using var dialog = new AttributesDialog (form.Editor.Document) { FormBorderStyle = FormBorderStyle.None };
        dialog.Show ();
        HeadlessRenderer.CapturePng (dialog, 300, 200);

        var width = dialog.Controls.OfType<NumericUpDown> ().First ();
        ClickIn (dialog, width, 10);

        foreach (var character in typed)
            HeadlessRenderer.TextInput (dialog, character.ToString ());

        if (pressEnter)
            HeadlessRenderer.KeyDown (dialog, Keys.Enter);
        else
            ClickIn (dialog, dialog.Controls.OfType<Button> ().Single (b => b.Text == "OK"), 10);

        Assert.Equal (DialogResult.OK, dialog.DialogResult);
        Assert.Equal (expected, dialog.ImageWidth);
    }

    private static void ClickIn (Form window, Control control, int inset)
    {
        var at = WindowPoint (control, inset, inset);
        HeadlessRenderer.Click (window, at.X, at.Y);
    }

    private int BlackPixels ()
    {
        var pixels = Bitmaps.Pixels (form.Editor.Document.Image);
        return pixels.Length - pixels.ToArray ().Count (p => p != 0xFF000000);
    }

    [Fact]
    public void Airbrush_keeps_spraying_while_held_still ()
    {
        using var pump = HeadlessRenderer.UseSynchronizationContext ();
        Choose (ToolKind.Airbrush);
        form.Editor.Settings.SprayRadius = 12;
        var at = WindowPoint (form.Canvas, 100, 100);

        HeadlessRenderer.MouseDown (form, at.X, at.Y);
        var first = BlackPixels ();
        HeadlessRenderer.PumpUntil (() => BlackPixels () > first * 3, TimeSpan.FromSeconds (5));
        HeadlessRenderer.MouseUp (form, at.X, at.Y);

        Assert.True (BlackPixels () > first * 3, $"{first} pixels at first, {BlackPixels ()} after holding");
    }

    [Fact]
    public void Shortcuts_work_after_the_menu_showed_them_greyed ()
    {
        var edit = form.MenuStrip.Items.Cast<ToolStripMenuItem> ().Single (i => i.Text == "&Edit");
        edit.ShowDropDown ();
        edit.HideDropDown ();
        Majorsilence.Forms.Clipboard.Clear ();

        Choose (ToolKind.Select);
        Drag (10, 10, 40, 40);
        HeadlessRenderer.KeyDown (form, Keys.Control | Keys.C);

        Assert.True (Majorsilence.Forms.Clipboard.ContainsImage ());
    }

    [Fact]
    public void Moving_a_selection_again_after_saving_counts_as_a_change ()
    {
        Choose (ToolKind.Select);
        Drag (10, 10, 40, 40);
        Drag (20, 20, 60, 60);
        form.Editor.Document.IsDirty = false;   // as saving does

        Drag (60, 60, 80, 80);

        Assert.True (form.Editor.Document.IsDirty);
    }

    [Fact]
    public void Mouse_wheel_scrolls_the_zoomed_picture ()
    {
        form.CanvasArea.SetZoom (4);
        Render ();
        var at = WindowPoint (form.Canvas, 100, 100);

        HeadlessRenderer.MouseWheel (form, at.X, at.Y, -120);

        Assert.True (form.Canvas.ScrollOffset.Y > 0);
    }

    [Fact]
    public void Pinch_zooms_to_the_nearest_level_without_leaving_a_mark ()
    {
        var at = WindowPoint (form.Canvas, 100, 100);
        HeadlessRenderer.MouseDown (form, at.X, at.Y);   // the first finger of the pinch

        HeadlessRenderer.Pinch (form, at.X, at.Y, 1.0);
        HeadlessRenderer.Pinch (form, at.X, at.Y, 3.8);
        HeadlessRenderer.MouseUp (form, at.X, at.Y);

        Assert.Equal (4, form.Editor.Zoom);
        Assert.Equal (0, BlackPixels ());
    }

    [Fact]
    public void Long_press_on_a_palette_colour_sets_only_the_background ()
    {
        var red = form.ColorBox.SwatchBounds (16);
        var at = WindowPoint (form.ColorBox, red.X + 3, red.Y + 3);

        HeadlessRenderer.MouseDown (form, at.X, at.Y);
        HeadlessRenderer.LongPress (form, at.X, at.Y);
        HeadlessRenderer.MouseUp (form, at.X, at.Y);

        Assert.Equal (SKColors.Red, form.Editor.Document.Background);
        Assert.Equal (SKColors.Black, form.Editor.Document.Foreground);
    }

    [Fact]
    public void Typed_text_goes_into_the_picture_when_the_tool_changes ()
    {
        Choose (ToolKind.Text);
        Drag (20, 20, 200, 60);
        var entry = Assert.IsType<TextBox> (Assert.Single (form.Canvas.Controls.Cast<Control> ()));
        entry.Text = "Hello";

        Choose (ToolKind.Pencil);

        Assert.Empty (form.Canvas.Controls.Cast<Control> ());
        var ink = 0;

        for (var y = 20; y < 60; y++)
            for (var x = 20; x < 200; x++)
                if (Pixel (x, y) == SKColors.Black)
                    ink++;

        Assert.True (ink > 20);
    }
}
