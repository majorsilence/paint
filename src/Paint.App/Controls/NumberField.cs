// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using System.Drawing;
using Majorsilence.Forms;

namespace PaintApp.Controls;

/// <summary>A NumericUpDown that brings up the on-screen keyboard, which the framework's own does not.</summary>
public sealed class NumberField : NumericUpDown, ITextInputControl
{
    public bool AcceptsTextInput => Enabled && !ReadOnly;

    public Rectangle CaretBounds => new (0, 0, 1, Height);
}
