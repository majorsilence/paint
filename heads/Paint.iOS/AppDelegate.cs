// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.iOS;
using Foundation;
using MSForms = Majorsilence.Forms;

namespace PaintApp.Ios;

[Register ("AppDelegate")]
public class AppDelegate : AvaloniaAppDelegate<AvaloniaApp>
{
}

public sealed class AvaloniaApp : Avalonia.Application
{
    public override void OnFrameworkInitializationCompleted ()
    {
        if (ApplicationLifetime is ISingleViewApplicationLifetime)
            MSForms.Application.RunIOS (() => new MainForm ());

        base.OnFrameworkInitializationCompleted ();
    }
}
