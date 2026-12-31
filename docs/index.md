---
title: Paint
---

# Paint

A picture editor in the style of the Paint program of the mid-1990s. It is written with
[Majorsilence.Forms](https://github.com/majorsilence/Majorsilence.Forms), the cross-platform WinForms
layer, so one UI runs on desktop, in the browser and on phones.

![Paint showing a drawing of a sailing boat and a lighthouse]({{ '/screenshot.png' | relative_url }})

<p><a class="button" href="{{ site.repo_url }}/releases/latest">Download the latest release</a>
<a class="button" href="{{ '/try.html' | relative_url }}">Try it in your browser</a></p>

You can also [read the guide]({{ '/guide.html' | relative_url }}) or
[build it yourself]({{ '/build.html' | relative_url }}).

## Download

Each download holds one executable, with nothing to install. Choose the file for your system from the
[latest release]({{ site.repo_url }}/releases/latest):

| System | File ends in |
|---|---|
| Windows (x64) | `windows-x64.zip` |
| macOS (Apple silicon) | `macos-arm64.tar.gz` |
| Linux (x64) | `linux-x64.tar.gz` |

Linux needs Ubuntu 24.04 or another system at least as recent.

The executables are not signed, so Windows and macOS warn about them. On macOS, unpack the file, then run
this in its folder before opening Paint:

```bash
xattr -d com.apple.quarantine Paint
```

## Features

- All sixteen tools, from the pencil and airbrush to the curve and polygon.
- The 28-colour box, with custom colours and `.pal` palettes.
- Flip, rotate, stretch, skew, invert, black-and-white mode and canvas resizing.
- Zoom to 800% with a pixel grid, and three levels of undo.
- Opens BMP, PNG, JPEG and GIF. Saves BMP, PNG and JPEG.

## Not included

Print, Send, Set As Wallpaper and the help file. Pictures are offered to the system clipboard where the
platform allows it, but exchanging them with other applications is untested.
