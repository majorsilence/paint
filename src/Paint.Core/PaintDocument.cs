// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using SkiaSharp;

namespace PaintApp.Core;

/// <summary>The picture being edited, its two drawing colours and its undo history.</summary>
public sealed class PaintDocument : IDisposable
{
    /// <summary>How many changes can be taken back, as in the original.</summary>
    public const int UndoDepth = 3;

    private readonly LinkedList<SKBitmap> undo = new ();
    private readonly Stack<SKBitmap> redo = new ();

    public PaintDocument (int width = 640, int height = 480)
    {
        Image = Bitmaps.Create (width, height, SKColors.White);
    }

    public SKBitmap Image { get; private set; }

    public int Width => Image.Width;

    public int Height => Image.Height;

    public SKRectI Bounds => new (0, 0, Image.Width, Image.Height);

    public SKColor Foreground { get; set; } = SKColors.Black;

    public SKColor Background { get; set; } = SKColors.White;

    public bool IsMonochrome { get; set; }

    public bool IsDirty { get; set; }

    public bool CanUndo => undo.Count > 0;

    public bool CanRedo => redo.Count > 0;

    /// <summary>Raised whenever pixels or the size of the picture change.</summary>
    public event EventHandler? Changed;

    /// <summary>Remembers the picture as it is now. Call once before each change the user can undo.</summary>
    public void BeginChange ()
    {
        undo.AddLast (Bitmaps.Clone (Image));

        if (undo.Count > UndoDepth) {
            undo.First!.Value.Dispose ();
            undo.RemoveFirst ();
        }

        while (redo.Count > 0)
            redo.Pop ().Dispose ();

        IsDirty = true;
    }

    public void NotifyChanged ()
    {
        Image.NotifyPixelsChanged ();
        Changed?.Invoke (this, EventArgs.Empty);
    }

    /// <summary>Swaps in a new bitmap (a resize or transform). Takes ownership of it.</summary>
    public void Replace (SKBitmap image)
    {
        Image.Dispose ();
        Image = image;
        NotifyChanged ();
    }

    public bool Undo ()
    {
        if (undo.Count == 0)
            return false;

        redo.Push (Image);
        Image = undo.Last!.Value;
        undo.RemoveLast ();
        IsDirty = true;
        NotifyChanged ();
        return true;
    }

    public bool Redo ()
    {
        if (redo.Count == 0)
            return false;

        undo.AddLast (Image);
        Image = redo.Pop ();
        IsDirty = true;
        NotifyChanged ();
        return true;
    }

    /// <summary>Starts over with <paramref name="image"/> and no history. Takes ownership of it.</summary>
    public void Reset (SKBitmap image)
    {
        foreach (var bitmap in undo)
            bitmap.Dispose ();

        undo.Clear ();

        while (redo.Count > 0)
            redo.Pop ().Dispose ();

        IsDirty = false;
        IsMonochrome = false;
        Replace (image);
    }

    public void Dispose ()
    {
        Reset (Bitmaps.Create (1, 1, SKColors.White));
        Image.Dispose ();
    }
}
