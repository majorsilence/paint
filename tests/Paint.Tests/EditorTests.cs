// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using PaintApp.Core;
using PaintApp.Core.Tools;
using SkiaSharp;
using Xunit;

namespace PaintApp.Tests;

public class EditorTests
{
    private static readonly SKColor Black = SKColors.Black;
    private static readonly SKColor White = SKColors.White;
    private static readonly SKColor Red = SKColors.Red;

    private static PaintEditor Editor (int width = 40, int height = 40) => new (new PaintDocument (width, height));

    private static SKColor At (PaintEditor editor, int x, int y) => editor.Document.Image.GetPixel (x, y);

    private static void Drag (PaintEditor editor, int x1, int y1, int x2, int y2,
        PointerButton button = PointerButton.Primary, ToolModifiers modifiers = ToolModifiers.None)
    {
        editor.Tool.PointerDown (new SKPointI (x1, y1), button, modifiers);
        editor.Tool.PointerMove (new SKPointI (x2, y2), modifiers);
        editor.Tool.PointerUp (new SKPointI (x2, y2), modifiers);
    }

    private static int Count (PaintEditor editor, SKColor color)
    {
        var count = 0;

        for (var y = 0; y < editor.Document.Height; y++)
            for (var x = 0; x < editor.Document.Width; x++)
                if (At (editor, x, y) == color)
                    count++;

        return count;
    }

    [Fact]
    public void Pencil_joins_the_points_without_gaps ()
    {
        var editor = Editor ();
        Drag (editor, 2, 2, 12, 12);

        for (var i = 2; i <= 12; i++)
            Assert.Equal (Black, At (editor, i, i));

        Assert.Equal (11, Count (editor, Black));
    }

    // A busy phone delivers few moves, so the release can be far from the last one.
    [Fact]
    public void Freehand_stroke_reaches_the_point_of_release ()
    {
        var editor = Editor ();
        editor.Tool.PointerDown (new SKPointI (2, 2), PointerButton.Primary, ToolModifiers.None);
        editor.Tool.PointerUp (new SKPointI (12, 2), ToolModifiers.None);

        Assert.Equal (11, Count (editor, Black));
    }

    [Theory]
    [InlineData (ToolKind.Line)]
    [InlineData (ToolKind.Rectangle)]
    [InlineData (ToolKind.Ellipse)]
    [InlineData (ToolKind.RoundedRectangle)]
    public void Shapes_preview_before_changing_the_picture (ToolKind kind)
    {
        var editor = Editor ();
        editor.ToolKind = kind;
        editor.Tool.PointerDown (new SKPointI (5, 5), PointerButton.Primary, ToolModifiers.None);
        editor.Tool.PointerMove (new SKPointI (25, 20), ToolModifiers.None);

        Assert.Equal (0, Count (editor, Black));
        using var preview = editor.Render ();
        editor.Tool.PointerUp (new SKPointI (25, 20), ToolModifiers.None);

        Assert.True (Count (editor, Black) > 10);
        Assert.Equal (preview.Bytes, editor.Document.Image.Bytes);
    }

    [Fact]
    public void Line_covers_both_end_pixels ()
    {
        var editor = Editor ();
        editor.ToolKind = ToolKind.Line;
        Drag (editor, 3, 8, 20, 8);

        Assert.Equal (Black, At (editor, 3, 8));
        Assert.Equal (Black, At (editor, 20, 8));
        Assert.Equal (18, Count (editor, Black));
    }

    [Fact]
    public void Solid_and_outlined_rectangles_use_the_two_colours ()
    {
        var editor = Editor ();
        editor.Document.Background = Red;
        editor.ToolKind = ToolKind.Rectangle;
        editor.Settings.FillStyle = FillStyle.OutlineAndFill;
        Drag (editor, 5, 5, 15, 15);

        Assert.Equal (Black, At (editor, 5, 5));
        Assert.Equal (Red, At (editor, 10, 10));
        Assert.Equal (White, At (editor, 17, 17));
    }

    [Fact]
    public void Secondary_button_draws_in_the_background_colour ()
    {
        var editor = Editor ();
        editor.Document.Background = Red;
        Drag (editor, 1, 1, 5, 1, PointerButton.Secondary);

        Assert.Equal (Red, At (editor, 3, 1));
    }

    [Fact]
    public void Fill_stops_at_a_boundary ()
    {
        var editor = Editor ();
        editor.ToolKind = ToolKind.Line;
        Drag (editor, 20, 0, 20, 39);

        editor.ToolKind = ToolKind.Fill;
        editor.Document.Foreground = Red;
        Drag (editor, 5, 5, 5, 5);

        Assert.Equal (Red, At (editor, 0, 39));
        Assert.Equal (Red, At (editor, 19, 0));
        Assert.Equal (Black, At (editor, 20, 10));
        Assert.Equal (White, At (editor, 21, 10));
        Assert.Equal (20 * 40, Count (editor, Red));
    }

    [Fact]
    public void Fill_handles_a_large_picture ()
    {
        using var bitmap = Bitmaps.Create (2000, 2000, White);

        Assert.True (FloodFill.Apply (bitmap, new SKPointI (1000, 1000), Red));
        Assert.Equal (Red, bitmap.GetPixel (1999, 1999));
        Assert.False (FloodFill.Apply (bitmap, new SKPointI (-1, 0), Black));
    }

    [Fact]
    public void Color_eraser_replaces_only_the_foreground_colour ()
    {
        var editor = Editor ();
        Drag (editor, 0, 10, 20, 10);
        editor.Document.Foreground = Red;
        Drag (editor, 0, 11, 20, 11);

        editor.Document.Foreground = Black;
        editor.ToolKind = ToolKind.Eraser;
        Drag (editor, 0, 10, 20, 10, PointerButton.Secondary);

        Assert.Equal (White, At (editor, 10, 10));
        Assert.Equal (Red, At (editor, 10, 11));
    }

    [Fact]
    public void Undo_goes_back_three_changes_and_repeat_comes_forward ()
    {
        var editor = Editor ();

        for (var y = 0; y < 5; y++)
            Drag (editor, 0, y, 9, y);

        for (var i = 0; i < 5; i++)
            editor.Undo ();

        Assert.Equal (20, Count (editor, Black));

        editor.Redo ();
        Assert.Equal (30, Count (editor, Black));
    }

    [Fact]
    public void Pick_takes_the_colour_and_returns_to_the_previous_tool ()
    {
        var editor = Editor ();
        editor.Document.Image.SetPixel (4, 4, Red);
        editor.ToolKind = ToolKind.Brush;
        editor.ToolKind = ToolKind.Pick;
        Drag (editor, 4, 4, 4, 4);

        Assert.Equal (Red, editor.Document.Foreground);
        Assert.Equal (ToolKind.Brush, editor.ToolKind);
    }

    [Fact]
    public void Moving_a_selection_leaves_background_behind_and_undoes ()
    {
        var editor = Editor ();
        editor.Document.Image.SetPixel (6, 6, Red);
        editor.Document.Background = SKColors.Blue;
        editor.ToolKind = ToolKind.Select;
        Drag (editor, 5, 5, 8, 8);
        Drag (editor, 6, 6, 26, 26);
        editor.Deselect ();

        Assert.Equal (Red, At (editor, 26, 26));
        Assert.Equal (SKColors.Blue, At (editor, 6, 6));

        editor.Undo ();
        Assert.Equal (Red, At (editor, 6, 6));
        Assert.Equal (White, At (editor, 26, 26));
    }

    [Fact]
    public void Control_drag_moves_a_copy ()
    {
        var editor = Editor ();
        editor.Document.Image.SetPixel (6, 6, Red);
        editor.ToolKind = ToolKind.Select;
        Drag (editor, 5, 5, 8, 8);
        Drag (editor, 6, 6, 26, 26, modifiers: ToolModifiers.Control);
        editor.Deselect ();

        Assert.Equal (Red, At (editor, 6, 6));
        Assert.Equal (Red, At (editor, 26, 26));
    }

    [Fact]
    public void Free_form_selection_takes_only_what_is_inside_the_outline ()
    {
        var editor = Editor ();
        editor.Document.Image.Erase (Red);
        editor.ToolKind = ToolKind.FreeSelect;
        editor.Tool.PointerDown (new SKPointI (5, 5), PointerButton.Primary, ToolModifiers.None);
        editor.Tool.PointerMove (new SKPointI (25, 5), ToolModifiers.None);
        editor.Tool.PointerUp (new SKPointI (5, 25), ToolModifiers.None);

        using var copy = editor.Copy ()!;

        Assert.Equal (Red, copy.GetPixel (2, 2));
        Assert.Equal (0, copy.GetPixel (19, 19).Alpha);
    }

    [Fact]
    public void Transparent_paste_lets_the_background_colour_show_through ()
    {
        var editor = Editor ();
        editor.Document.Image.Erase (Red);
        using var pasted = Bitmaps.Create (4, 4, White);
        pasted.SetPixel (0, 0, Black);

        editor.Settings.OpaqueSelection = false;
        editor.Paste (pasted);
        editor.Deselect ();

        Assert.Equal (Black, At (editor, 0, 0));
        Assert.Equal (Red, At (editor, 1, 1));
    }

    [Fact]
    public void Pasting_something_larger_grows_the_picture ()
    {
        var editor = Editor (10, 10);
        using var pasted = Bitmaps.Create (30, 20, Red);
        editor.Paste (pasted);
        editor.Deselect ();

        Assert.Equal ((30, 20), (editor.Document.Width, editor.Document.Height));
        Assert.Equal (Red, At (editor, 29, 19));
    }

    [Fact]
    public void Polygon_closes_on_double_click_and_fills ()
    {
        var editor = Editor ();
        editor.ToolKind = ToolKind.Polygon;
        editor.Settings.FillStyle = FillStyle.Solid;
        Drag (editor, 5, 5, 30, 5);
        Drag (editor, 30, 30, 30, 30);
        editor.Tool.DoubleClick (new SKPointI (30, 30));

        Assert.Equal (Black, At (editor, 25, 12));
        Assert.Equal (White, At (editor, 8, 25));
    }

    [Fact]
    public void Curve_is_committed_after_two_bends ()
    {
        var editor = Editor ();
        editor.ToolKind = ToolKind.Curve;
        Drag (editor, 2, 20, 37, 20);
        Drag (editor, 20, 2, 20, 2);
        Assert.Equal (0, Count (editor, Black));

        Drag (editor, 20, 2, 20, 2);
        Assert.Equal (Black, At (editor, 2, 20));
        Assert.Equal (White, At (editor, 20, 20));
    }

    [Fact]
    public void Text_is_drawn_inside_its_rectangle_only ()
    {
        var editor = Editor (100, 60);
        using var font = new SKFont (SKTypeface.Default, 24);
        editor.CommitText (new SKRectI (10, 10, 60, 40), "WWWWWWWW", font, underline: false, opaque: false);

        Assert.True (Count (editor, Black) > 20);

        for (var y = 0; y < 60; y++)
            Assert.Equal (White, At (editor, 70, y));
    }
}
