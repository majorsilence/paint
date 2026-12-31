# Paint

A picture editor in the style of the Paint program of the mid-1990s, written as an exercise of
[Majorsilence.Forms](https://github.com/majorsilence/Majorsilence.Forms), the cross-platform WinForms
layer. One UI, written against the WinForms programming model, runs on desktop, in the browser and on
phones.

This is an independent project. It is not affiliated with or endorsed by Microsoft.

![Paint showing a drawing of a sailing boat and a lighthouse](docs/screenshot.png)

## Features

- All sixteen tools: free-form and rectangle select, eraser and colour eraser, fill, pick colour,
  magnifier, pencil, brush (12 shapes), airbrush, text, line, curve, rectangle, polygon, ellipse and
  rounded rectangle.
- The 28-colour box, Edit Colors, and loading and saving `.pal` palettes.
- Flip, rotate, stretch, skew, invert, clear, black-and-white mode and canvas resizing.
- Zoom to 800% with a pixel grid, View Bitmap, three levels of undo, and Repeat.
- Opens BMP, PNG, JPEG and GIF. Saves BMP, PNG and JPEG.

Not included: Print, Send, Set As Wallpaper and the help file. Pictures are offered to the system
clipboard where the platform allows it, but exchanging them with other applications is untested.

## Layout

| Path | Contents |
|---|---|
| `src/Paint.Core` | The document, tools and codecs. SkiaSharp only, no UI. |
| `src/Paint.App` | The window, controls and dialogs, on Majorsilence.Forms. |
| `heads/` | One small project each for desktop, WebAssembly, Android and iOS. |
| `docs/` | The project site, for GitHub Pages. See [docs/README.md](docs/README.md). |
| `tests/Paint.Tests` | Tool and imaging tests, and UI tests on the headless backend. |

Dependencies come from nuget.org; the versions are in `Directory.Packages.props`.

## Build and run

Needs the .NET 10 SDK.

```bash
dotnet test -c Release                                  # build and test
dotnet run --project heads/Paint.Desktop                # Windows, macOS, Linux
```

**Native build** (self-contained, ahead-of-time compiled; needs a C toolchain, and is built on the
system it targets):

```bash
dotnet publish heads/Paint.Desktop -c Release -r linux-x64 --self-contained -p:PublishAot=true
```

Use `win-x64` or `osx-arm64` on those systems (untested). Keep the Skia and HarfBuzz libraries from
the publish folder beside the program.

**Browser** (needs `dotnet workload install wasm-tools`):

```bash
dotnet publish heads/Paint.Wasm -c Release
python3 -m http.server -d heads/Paint.Wasm/bin/Release/net10.0-browser/publish/wwwroot
```

**Android** (needs `dotnet workload install android`, an Android SDK and a JDK):

```bash
dotnet build heads/Paint.Android -c Release             # makes a signed .apk
dotnet build heads/Paint.Android -t:Run                 # on a device or emulator
```

**iOS** (needs a Mac and `dotnet workload install ios`):

```bash
dotnet build heads/Paint.iOS -t:Run
```

Without the workload, the Android and iOS projects build as empty libraries, so building the whole
solution still works. The iOS head has not been built or run yet.

To draw the window to a PNG without a display:

```bash
dotnet run --project heads/Paint.Desktop -- --render-headless window.png 800 600
```

## Touch screens

- Drag with one finger to draw. Use the scroll bars to move around, and pinch to zoom.
- There is no right button: tap the two current colours to swap them. Long-press a palette colour to
  make it the background colour.

## Licence

Your choice of any one of:

- [MIT](LICENSE-MIT)
- [Apache License 2.0](LICENSE-APACHE)
- [BSD 3-Clause](LICENSE-BSD3)

`SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause`

Unless you state otherwise, a contribution you submit for inclusion is licensed the same way, without
further terms. Dependencies keep their own licences: see
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
