# Third-party notices

The tri-licence of this repository covers its own source code only. Builds of the application include
the following, each under its own licence. Check the exact set for a release in
`heads/*/obj/project.assets.json`.

| Component | Licence | Used by |
|---|---|---|
| [Majorsilence.Forms](https://github.com/majorsilence/Majorsilence.Forms) | MIT | all |
| [Avalonia](https://avaloniaui.net), MicroCom, Tmds.DBus | MIT | all (as each platform needs) |
| [SkiaSharp](https://github.com/mono/SkiaSharp) and HarfBuzzSharp | MIT | all |
| [Skia](https://skia.org), inside SkiaSharp's native libraries | BSD-3-Clause | all |
| [HarfBuzz](https://github.com/harfbuzz/harfbuzz), inside HarfBuzzSharp's native libraries | "Old MIT" | all |
| [ANGLE](https://chromium.googlesource.com/angle/angle) (Avalonia.Angle.Windows.Natives) | BSD-3-Clause | Windows desktop |
| [RichTextKit](https://github.com/toptensoftware/RichTextKit) | Apache-2.0 | all |
| .NET runtime and libraries | MIT | all |
| AndroidX, Kotlin and Google Android bindings | MIT (bindings) and Apache-2.0 (libraries) | Android |

This software is based in part on the work of the Independent JPEG Group.

The native desktop executables have these libraries linked in. Their downloads carry the full licence
texts in `THIRD-PARTY-NOTICES.txt`.

The tool icons and the rest of the artwork are drawn by this repository's code. No Microsoft code,
bitmaps, icons or help text are included.
