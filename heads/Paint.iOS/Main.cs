// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using UIKit;

namespace PaintApp.Ios;

public static class Application
{
    private static void Main (string[] args) => UIApplication.Main (args, null, typeof (AppDelegate));
}
