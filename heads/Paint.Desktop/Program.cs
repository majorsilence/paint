// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using Majorsilence.Forms;
using Majorsilence.Forms.Headless;

namespace PaintApp.Desktop;

internal static class Program
{
    [STAThread]
    private static int Main (string[] args)
    {
        // "--render-headless <path.png> [width height]" draws the main window without a display.
        var render = Array.IndexOf (args, "--render-headless");

        if (render >= 0 && render + 1 < args.Length) {
            var width = render + 2 < args.Length && int.TryParse (args[render + 2], out var w) ? w : 800;
            var height = render + 3 < args.Length && int.TryParse (args[render + 3], out var h) ? h : 600;

            HeadlessRenderer.Use ();
            var form = new MainForm ();
            HeadlessRenderer.CapturePng (form, width, height);   // initial layout pass
            File.WriteAllBytes (args[render + 1], HeadlessRenderer.CapturePng (form, width, height));
            return 0;
        }

        Application.Run (new MainForm ());
        return 0;
    }
}
