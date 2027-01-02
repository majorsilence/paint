// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.Forms.Headless;
using PaintApp.Core.Tools;
using PaintApp.Dialogs;
using Xunit;

namespace PaintApp.Tests;

/// <summary>The arrangement of the window at phone, tablet and desktop sizes.</summary>
public sealed class LayoutTests
{
    public LayoutTests () => HeadlessRenderer.Use ();

    private static MainForm Show (int width, int height, bool adaptive = true, bool touch = true)
    {
        var form = new MainForm (adaptive, touch) { FormBorderStyle = FormBorderStyle.None };
        form.Show ();
        Resize (form, width, height);
        return form;
    }

    private static void Resize (MainForm form, int width, int height)
    {
        HeadlessRenderer.CapturePng (form, width, height);
        var png = HeadlessRenderer.CapturePng (form, width, height);

        // Set PAINT_LAYOUT_SHOTS to a folder to look at the layouts.
        if (Environment.GetEnvironmentVariable ("PAINT_LAYOUT_SHOTS") is { Length: > 0 } folder)
            File.WriteAllBytes (Path.Combine (folder, $"layout-{width}x{height}-{form.ScreenLayout}.png"), png);
    }

    [Theory]
    [InlineData (320, 568, ScreenLayout.Narrow)]
    [InlineData (411, 914, ScreenLayout.Narrow)]
    [InlineData (568, 320, ScreenLayout.Short)]
    [InlineData (914, 411, ScreenLayout.Short)]
    [InlineData (800, 1280, ScreenLayout.Classic)]
    [InlineData (1280, 800, ScreenLayout.Classic)]
    public void Every_tool_and_colour_is_within_reach_at_any_screen_size (int width, int height, ScreenLayout expected)
    {
        using var form = Show (width, height);

        Assert.Equal (expected, form.ScreenLayout);
        Assert.Equal (new Size (width, height), form.ClientSize);

        var tools = new Rectangle (Point.Empty, form.ToolBox.Size);
        var cells = Enum.GetValues<ToolKind> ().Select (form.ToolBox.ToolBounds).Append (form.ToolBox.OptionsBounds).ToList ();
        Assert.All (cells, cell => Assert.True (tools.Contains (cell), $"{cell} is outside {tools}"));
        Assert.All (cells.Take (16), cell => Assert.True (cell.Width >= 24 && cell.Height >= 18, $"{cell} is too small"));
        Assert.DoesNotContain (cells, a => cells.Any (b => a != b && a.IntersectsWith (b)));

        var swatches = new Rectangle (Point.Empty, form.ColorBox.Size);
        Assert.All (Enumerable.Range (0, form.ColorBox.Colors.Length), i => Assert.True (swatches.Contains (form.ColorBox.SwatchBounds (i))));

        Assert.True (form.CanvasArea.Width >= width / 2 && form.CanvasArea.Height >= height / 3, $"canvas {form.CanvasArea.Size}");
    }

    [Fact]
    public void Rotating_changes_the_layout_and_back_and_keeps_the_status_bar_choice ()
    {
        using var form = Show (411, 914);
        Assert.Equal (411, form.CanvasArea.Width);
        Assert.True (form.StatusStrip.Visible);

        Resize (form, 914, 411);
        Assert.Equal (DockStyle.Left, form.ToolBox.Dock);
        Assert.False (form.StatusStrip.Visible);

        Resize (form, 411, 914);
        Assert.Equal (DockStyle.Bottom, form.ToolBox.Dock);
        Assert.True (form.StatusStrip.Visible);
    }

    [Fact]
    public void A_dialog_stays_on_screen_when_rotated_and_Back_cancels_it ()
    {
        using var pump = HeadlessRenderer.UseSynchronizationContext ();
        using var form = Show (914, 411);
        Assert.False (form.RaiseBackRequested ());

        using var dialog = new StretchSkewDialog ();
        var result = dialog.ShowDialogAsync (form);
        HeadlessRenderer.CapturePng (dialog);
        dialog.Location = new Point (600, 60);

        Resize (form, 411, 914);
        Assert.True (new Rectangle (0, 0, 411, 914).Contains (dialog.Bounds), $"dialog at {dialog.Bounds}");

        Assert.True (form.RaiseBackRequested ());
        HeadlessRenderer.PumpUntil (() => result.IsCompleted, TimeSpan.FromSeconds (5));
        Assert.Equal (DialogResult.Cancel, dialog.DialogResult);
    }

    [Fact]
    public void A_small_desktop_window_keeps_the_classic_layout ()
    {
        using var form = Show (411, 914, adaptive: false, touch: false);

        Assert.Equal (ScreenLayout.Classic, form.ScreenLayout);
        Assert.Equal (DockStyle.Left, form.ToolBox.Dock);
    }
}
