// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.Forms.Skia;
using SkiaSharp;

namespace PaintApp.Controls;

/// <summary>The font choices for the text tool.</summary>
public sealed class TextToolbar : Panel
{
    private const string DefaultFamily = "(Default)";
    private static readonly int[] Sizes = { 8, 9, 10, 11, 12, 14, 16, 18, 20, 24, 28, 36, 48, 72 };

    private readonly ComboBox family = new () { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox size = new () { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly CheckBox bold = new () { Text = "B" };
    private readonly CheckBox italic = new () { Text = "I" };
    private readonly CheckBox underline = new () { Text = "U" };

    public TextToolbar ()
    {
        Height = 34;

        // The browser has no system fonts to list; the default typeface is always there.
        family.Items.Add (DefaultFamily);

        foreach (var name in SKFontManager.Default.FontFamilies.OrderBy (n => n, StringComparer.CurrentCultureIgnoreCase))
            family.Items.Add (name);

        family.SelectedIndex = 0;

        foreach (var points in Sizes)
            size.Items.Add (points);

        size.SelectedIndex = Array.IndexOf (Sizes, 12);

        // Narrow enough to fit beside the tool box on a phone held upright.
        family.SetBounds (4, 4, 124, 26);
        size.SetBounds (132, 4, 56, 26);
        bold.SetBounds (194, 4, 38, 26);
        italic.SetBounds (234, 4, 38, 26);
        underline.SetBounds (274, 4, 38, 26);

        Controls.Add (family);
        Controls.Add (size);
        Controls.Add (bold);
        Controls.Add (italic);
        Controls.Add (underline);

        family.SelectedIndexChanged += Changed;
        size.SelectedIndexChanged += Changed;
        bold.CheckedChanged += Changed;
        italic.CheckedChanged += Changed;
        underline.CheckedChanged += Changed;
    }

    public event EventHandler? FontChoiceChanged;

    public bool Underline => underline.Checked;

    /// <summary>The height of the chosen font in picture pixels (points at 96 dpi).</summary>
    public float PixelSize => Sizes[Math.Max (0, size.SelectedIndex)] * 96f / 72;

    public string? Family => family.SelectedIndex > 0 ? family.SelectedItem?.ToString () : null;

    public bool Bold => bold.Checked;

    public bool Italic => italic.Checked;

    public SKFont CreateFont ()
    {
        var style = new SKFontStyle (
            Bold ? SKFontStyleWeight.Bold : SKFontStyleWeight.Normal, SKFontStyleWidth.Normal,
            Italic ? SKFontStyleSlant.Italic : SKFontStyleSlant.Upright);

        var typeface = Family is { } name ? SKTypeface.FromFamilyName (name, style) : null;

        // The default typeface comes in one weight and slant, so those are synthesised for it.
        return new SKFont (typeface ?? ThemeSkia.UIFont, PixelSize) {
            Embolden = typeface is null && Bold,
            SkewX = typeface is null && Italic ? -0.25f : 0,
        };
    }

    private void Changed (object? sender, EventArgs e) => FontChoiceChanged?.Invoke (this, e);
}
