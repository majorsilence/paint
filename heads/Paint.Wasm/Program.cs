// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using System.Runtime.InteropServices.JavaScript;
using Majorsilence.Forms;

namespace PaintApp.Wasm;

public partial class Program
{
    private static Task Main (string[] args) => Application.RunBrowserAsync (() => new MainForm (adaptive: true, touch: IsTouchScreen ()));

    // Whether the main pointer is a finger: true on phones and tablets, false on a laptop with a touch screen.
    private static bool IsTouchScreen ()
    {
        using var query = MatchMedia ("(pointer: coarse)");
        return query.GetPropertyAsBoolean ("matches");
    }

    [JSImport ("globalThis.matchMedia")]
    private static partial JSObject MatchMedia (string query);
}
