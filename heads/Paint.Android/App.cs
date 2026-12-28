// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using Android.App;
using Android.Runtime;
using Avalonia.Android;
using Avalonia.Controls.ApplicationLifetimes;
using MSForms = Majorsilence.Forms;

namespace PaintApp.Droid;

[Application]
public class MainApplication : AvaloniaAndroidApplication<AvaloniaApp>
{
    public MainApplication (IntPtr handle, JniHandleOwnership transfer) : base (handle, transfer)
    {
    }
}

public sealed class AvaloniaApp : Avalonia.Application
{
    public override void OnFrameworkInitializationCompleted ()
    {
        if (ApplicationLifetime is IActivityApplicationLifetime activityLifetime && ApplicationLifetime is ISingleViewApplicationLifetime singleView) {
            activityLifetime.MainViewFactory = () => {
                MSForms.Application.RunAndroid (() => new MainForm ());
                return singleView.MainView!;
            };
        }

        base.OnFrameworkInitializationCompleted ();
    }
}
