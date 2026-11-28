// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using System.Globalization;
using Majorsilence.Forms;

namespace PaintApp.Controls;

/// <summary>A text box for a whole number within limits.</summary>
/// <remarks>
/// Used instead of NumericUpDown, whose arrow buttons are laid out wrongly on high-density screens
/// (see FRAMEWORK_NOTES.md). The original dialogs used plain edit fields too.
/// </remarks>
public sealed class NumberBox : TextBox
{
    private readonly int minimum, maximum, fallback;

    public NumberBox (int minimum, int maximum, int value)
    {
        this.minimum = minimum;
        this.maximum = maximum;
        fallback = Math.Clamp (value, minimum, maximum);
        Text = fallback.ToString (CultureInfo.CurrentCulture);
    }

    /// <summary>The number typed, held to the limits; the starting value if it is not a number.</summary>
    public int Value => int.TryParse (Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out var value)
        ? Math.Clamp (value, minimum, maximum)
        : fallback;
}
