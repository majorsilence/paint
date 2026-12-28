# Notes on Majorsilence.Forms

What building this app turned up, against the 26.11.19 packages. Line numbers refer to the framework
repository at commit `dc496bb8`.

Fixes for all eight were merged in
[Majorsilence.Forms#742](https://github.com/majorsilence/Majorsilence.Forms/pull/742), and the app now
uses a later release (see `Directory.Packages.props`). Its workarounds have not been removed yet, so
the list below describes 26.11.19.

## Gaps and bugs

### 1. A custom control cannot receive a touch drag (Android, iOS, browser)

`MajorsilenceFormsSingleViewHost.SynthesiseTouchScroll` turns any touch drag longer than 8 px into a
scroll gesture and releases the mouse press. The only exemption is `WindowBase.IsScrollBarAt`, a
`control is ScrollBar` test. A drawing surface, signature pad, slider or map therefore gets a press and
then nothing.

- Seen: in the browser, with the canvas deriving from `Control`, a finger drag left a single dot.
- Workaround: `CanvasView` derives from `ScrollBar` and overrides its painting and input.
- Cost: the canvas has a scroll bar's automation identity, and `Control.MouseDown`/`MouseUp` are not
  raised because the base methods must not run.
- Suggestion: a public opt-out, such as a `ControlStyles` flag or a virtual "captures touch" property,
  checked where `IsScrollBarAt` is.

### 2. A one-finger drag also raises `ScrollGesture` on Android

Even over a control exempt from the synthesised scroll, Avalonia's own recognizer reports the drag.
A handler that pans on `ScrollGesture` moves the content under the finger that is drawing. There is no
pointer count in `ScrollGestureEventArgs` to tell one finger from two, so this app does not pan by
gesture at all.

### 3. `NumericUpDown` is mis-laid-out on high-density screens

`NumericUpDown.cs:277` defines `ButtonWidth` as `LogicalToDeviceUnits (18)`, and `OnLayout` (line 44)
uses it as a logical width. On a 2.75x Android screen the arrows were drawn over the number.
Workaround: text boxes (`NumberBox`) and a drop-down for the font size.

### 4. Clipboard pictures stay inside the process

`Clipboard.SetImage`/`GetImage` keep a reference in a field and never reach the operating system, so
pictures cannot be copied to or from other applications.

### 5. A long menu shortcut overlaps the item text

"Clear Image" with Ctrl+Shift+N draws the shortcut over the label, seen in the browser and on Android.
Workaround: `ShowShortcutKeys = false` on that item.

### 6. Android's save picker doubles the extension

With `DefaultExt = "bmp"` and `FileName = "untitled.bmp"`, the picker offered `untitled.bmp.bmp`.
Workaround: suggest the name without an extension on Android. The cause may be in Avalonia.

### 7. Dialogs have no title bar on Android

A form shown with `ShowDialogAsync` is a bordered box with no caption.

### 8. Workload detection misses user-local installs

The repository's `Directory.Build.props` looks for `packs/Microsoft.Android.Sdk.*` beside the SDK. With
a user-local workload install (SDK in `/usr/lib/dotnet`, packs in `~/.dotnet`) it concludes the
workload is absent and builds the Android head as a stub. This repo also checks `~/.dotnet`.

## Things to know when writing an app

- A root namespace of `Paint` collides with the `Control.Paint` event, so this app uses `PaintApp`.
- A disabled `ToolStripMenuItem` ignores its shortcut (as in WinForms), so enabled state has to be kept
  current, not just refreshed in `DropDownOpening`.

## What worked well

- One UI served desktop, browser and Android. The only platform checks are larger touch targets on
  phones and the Android file name in item 6.
- `OnPaint` and mouse events both use logical units, so a pixel-exact canvas needs no DPI arithmetic.
- The headless backend made UI tests quick to write, including keyboard shortcuts and file dialogs.
- `OpenFileDialog.OpenFileAsync` and `SaveFileDialog.OpenFileAsync` gave one file code path for all
  platforms, and saving again through a kept dialog worked in the browser (tested with a stand-in file handle,
  as headless Chrome has no file picker).
