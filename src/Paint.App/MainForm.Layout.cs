// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using System.Drawing;
using Majorsilence.Forms;

namespace PaintApp;

/// <summary>How the tools are arranged around the picture.</summary>
public enum ScreenLayout
{
    /// <summary>Two columns of tools at the left, as on a desktop.</summary>
    Classic,

    /// <summary>A narrow screen, such as a phone held upright: the tools lie across the bottom.</summary>
    Narrow,

    /// <summary>Wide but not tall, such as a phone on its side: more columns of tools, and no status bar.</summary>
    Short,
}

// On phones and in the browser the layout follows the screen, including when it is rotated or resized.
public partial class MainForm
{
    private const int ShortHeight = 480;

    private readonly bool adaptive;
    private bool statusBarBeforeShort = true;

    public ScreenLayout ScreenLayout { get; private set; }

    protected override void OnSizeChanged (EventArgs e)
    {
        base.OnSizeChanged (e);

        // The base constructor can raise this before there is anything to arrange.
        if (adaptive && MenuStrip is not null)
            ArrangeForScreen ();
    }

    private void ArrangeForScreen ()
    {
        var size = ClientSize;

        // SizeClass looks at the width only, and a phone on its side is as wide as a desktop window.
        var wanted = size.Height < ShortHeight && size.Width > size.Height ? ScreenLayout.Short
            : SizeClass == WindowSizeClass.Compact ? ScreenLayout.Narrow
            : ScreenLayout.Classic;

        ColorBox.FitTo (size.Width - SafeAreaPadding.Horizontal, fill: wanted == ScreenLayout.Narrow);

        if (wanted != ScreenLayout) {
            if (wanted == ScreenLayout.Short) {
                statusBarBeforeShort = StatusStrip.Visible;
                StatusStrip.Visible = false;
            } else if (ScreenLayout == ScreenLayout.Short) {
                StatusStrip.Visible = statusBarBeforeShort;
            }

            ScreenLayout = wanted;

            if (wanted == ScreenLayout.Narrow)
                ToolBox.ShowAsStrip ();
            else
                ToolBox.ShowAsColumns (wanted == ScreenLayout.Short ? 4 : 2);
        }

        PerformLayout ();
        CanvasArea.UpdateScrollBars ();

        // A dialog stays where it was when the screen turns, which can put its buttons out of reach.
        foreach (var dialog in OpenDialogs ().Where (form => form.WindowState == FormWindowState.Normal))
            dialog.Location = new Point (Math.Max (0, (size.Width - dialog.Width) / 2), Math.Max (0, (size.Height - dialog.Height) / 2));
    }

    private IEnumerable<Form> OpenDialogs () => Application.OpenForms.Where (form => form != this && form.Modal).ToList ();

    /// <summary>Answers Android's Back: cancels the dialog on top, if there is one.</summary>
    /// <returns>Whether there was; if not, Back leaves the app as usual.</returns>
    private bool CancelOpenDialog ()
    {
        if (OpenDialogs ().LastOrDefault () is not { } dialog)
            return false;

        dialog.DialogResult = DialogResult.Cancel;
        return true;
    }
}
