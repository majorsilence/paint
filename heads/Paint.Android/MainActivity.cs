// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using Android.App;
using Android.Content.PM;
using Android.OS;
using Avalonia.Android;
using Majorsilence.Forms.Backends;

namespace PaintApp.Droid;

// The theme must descend from Theme.AppCompat, or the activity crashes on its first frame.
[Activity (
    Label = "Paint",
    Theme = "@style/PaintTheme",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public class MainActivity : AvaloniaMainActivity
{
    protected override void OnCreate (Bundle? savedInstanceState)
    {
        base.OnCreate (savedInstanceState);
        BackRequested += (_, e) => e.Handled = AvaloniaPlatformBackend.RaiseBackRequested ();
    }
}
