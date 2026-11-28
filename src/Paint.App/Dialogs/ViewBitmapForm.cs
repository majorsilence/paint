// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using System.Drawing;
using Majorsilence.Forms;
using SkiaSharp;

namespace PaintApp.Dialogs;

/// <summary>The picture alone, full screen; any click or key returns.</summary>
public sealed class ViewBitmapForm : Form
{
    public ViewBitmapForm (SKBitmap bitmap)
    {
        Text = "View Bitmap";
        FormBorderStyle = FormBorderStyle.None;
        WindowState = FormWindowState.Maximized;
        KeyPreview = true;

        var view = new Viewer (bitmap) { Dock = DockStyle.Fill };
        view.MouseDown += (_, _) => Close ();
        KeyDown += (_, _) => Close ();
        Controls.Add (view);
    }

    private sealed class Viewer : Control
    {
        private readonly SKBitmap bitmap;

        public Viewer (SKBitmap bitmap)
        {
            this.bitmap = bitmap;
        }

        protected override void OnPaintBackground (PaintEventArgs e) => e.Canvas.Clear (new SKColor (0xFF808080));

        protected override void OnPaint (PaintEventArgs e)
        {
            // Actual size, shrunk only if it would not fit.
            var scale = Math.Min (1f, Math.Min (Width / (float) bitmap.Width, Height / (float) bitmap.Height));
            float width = bitmap.Width * scale, height = bitmap.Height * scale;
            using var image = SKImage.FromBitmap (bitmap);
            e.Canvas.DrawImage (image, SKRect.Create ((Width - width) / 2, (Height - height) / 2, width, height), new SKSamplingOptions (SKFilterMode.Linear));
        }

        protected override void Dispose (bool disposing)
        {
            if (disposing)
                bitmap.Dispose ();

            base.Dispose (disposing);
        }
    }
}
