// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using System.Drawing;
using Majorsilence.Forms;
using PaintApp.Controls;

namespace PaintApp.Dialogs;

/// <summary>A small fixed dialog with OK and Cancel. Show it with ShowDialogAsync.</summary>
/// <remarks>Everything fits in 300 logical units, so it also fits a phone held upright.</remarks>
public abstract class Dialog : Form
{
    protected const int DialogWidth = 300;

    protected Dialog (string title, int height, bool cancel = true)
    {
        Text = title;
        ClientSize = new Size (DialogWidth, height);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = false;

        var ok = Add (new Button { Text = "OK" }, cancel ? DialogWidth - 180 : (DialogWidth - 80) / 2, height - 38, 80, 28);
        ok.Click += (_, _) => {
            // Enter presses OK without moving the focus, and a NumericUpDown only takes up a typed number
            // when it loses it.
            ok.Focus ();
            DialogResult = DialogResult.OK;
        };
        AcceptButton = ok;

        if (cancel) {
            var no = Add (new Button { Text = "Cancel" }, DialogWidth - 92, height - 38, 80, 28);
            no.Click += (_, _) => DialogResult = DialogResult.Cancel;
            CancelButton = no;
        }
    }

    protected T Add<T> (T control, int x, int y, int width, int height = 24, Control? parent = null) where T : Control
    {
        control.SetBounds (x, y, width, height);
        (parent?.Controls ?? Controls).Add (control);
        return control;
    }

    protected NumericUpDown Number (int x, int y, int minimum, int maximum, int value, Control? parent = null)
        => Add (new NumberField { Minimum = minimum, Maximum = maximum, Value = Math.Clamp (value, minimum, maximum) }, x, y, 90, 26, parent);
}
