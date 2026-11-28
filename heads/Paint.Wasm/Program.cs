// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using Majorsilence.Forms;

namespace PaintApp.Wasm;

public class Program
{
    private static Task Main (string[] args) => Application.RunBrowserAsync (() => new MainForm ());
}
