---
title: Build
description: How to build and run Paint on desktop, in the browser, and on Android and iOS.
---

# Build and run

Get the source from [GitHub]({{ site.repo_url }}):

```bash
git clone https://github.com/majorsilence/paint.git
cd paint
```

You need the .NET 10 SDK.

```bash
dotnet test -c Release                                  # build and test
dotnet run --project heads/Paint.Desktop                # Windows, macOS, Linux
```

## Native build

One self-contained executable, compiled ahead of time. It needs a C toolchain, and must be built on the
system it targets.

```bash
dotnet publish heads/Paint.Desktop -c Release -r linux-x64
```

Use `win-x64` or `osx-arm64` on those systems. On Linux this also needs `clang`, `zlib1g-dev`,
`libfontconfig1-dev` and `libfreetype-dev`, and the result runs only on systems with the same or a newer
glibc.

## Browser

Needs `dotnet workload install wasm-tools`.

```bash
dotnet publish heads/Paint.Wasm -c Release
python3 -m http.server -d heads/Paint.Wasm/bin/Release/net10.0-browser/publish/wwwroot
```

## Android

Needs `dotnet workload install android`, an Android SDK and a JDK.

```bash
dotnet build heads/Paint.Android -c Release             # makes a signed .apk
dotnet build heads/Paint.Android -t:Run                 # on a device or emulator
```

## iOS

Needs a Mac and `dotnet workload install ios`.

```bash
dotnet build heads/Paint.iOS -t:Run
```

Without the workload, the Android and iOS projects build as empty libraries, so building the whole
solution still works. The iOS app builds for the simulator in CI, but has not been run yet.

## Screenshot

To draw the window to a PNG without a display:

```bash
dotnet run --project heads/Paint.Desktop -- --render-headless window.png 800 600
```

