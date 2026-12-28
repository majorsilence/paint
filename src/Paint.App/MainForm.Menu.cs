// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using Majorsilence.Forms;
using Majorsilence.Forms.Skia;
using PaintApp.Controls;
using PaintApp.Core;
using PaintApp.Dialogs;

namespace PaintApp;

public partial class MainForm
{
    private Action? updateEditMenu;

    private void UpdateEditMenu () => updateEditMenu?.Invoke ();

    private MenuStrip BuildMenu ()
    {
        var menu = new MenuStrip { Dock = DockStyle.Top };

        var undo = Item ("&Undo", UndoCommand, Keys.Control | Keys.Z);
        var redo = Item ("&Repeat", () => Editor.Redo (), Keys.F4);
        var cut = Item ("Cu&t", CutCommand, Keys.Control | Keys.X);
        var copy = Item ("&Copy", CopyCommand, Keys.Control | Keys.C);
        var paste = Item ("&Paste", PasteCommand, Keys.Control | Keys.V);
        var clearSelection = Item ("C&lear Selection", () => Editor.DeleteSelection ());
        var copyTo = Item ("C&opy To...", () => _ = CopyToAsync ());

        var toolBox = Item ("&Tool Box", () => Toggle (ToolBox), Keys.Control | Keys.T);
        var colorBox = Item ("&Color Box", () => Toggle (ColorBox), Keys.Control | Keys.L);
        var statusBar = Item ("&Status Bar", () => Toggle (StatusStrip));
        var textToolbar = Item ("T&ext Toolbar", () => {
            Toggle (TextToolbar);
            keepTextToolbar = TextToolbar.Visible;
        });
        var grid = Item ("Show &Grid", () => {
            Canvas.ShowGrid = !Canvas.ShowGrid;
            Canvas.Invalidate ();
        }, Keys.Control | Keys.G);

        var opaque = Item ("&Draw Opaque", () => {
            Editor.Settings.OpaqueSelection = !Editor.Settings.OpaqueSelection;
            ToolBox.Invalidate ();
            Editor.Invalidate ();
        });

        // The framework draws a shortcut this long over the item's own text, so it is not shown.
        var clearImage = Item ("&Clear Image", () => Editor.ClearImage (), Keys.Control | Keys.Shift | Keys.N);
        clearImage.ShowShortcutKeys = false;

        var file = SubMenu ("&File",
            Item ("&New", () => _ = NewAsync (), Keys.Control | Keys.N),
            Item ("&Open...", () => _ = OpenAsync (), Keys.Control | Keys.O),
            Item ("&Save", () => _ = SaveAsync (), Keys.Control | Keys.S),
            Item ("Save &As...", () => _ = SaveAsAsync ()),
            new ToolStripSeparator (),
            Item ("E&xit", Close));

        var edit = SubMenu ("&Edit",
            undo, redo, new ToolStripSeparator (),
            cut, copy, paste, clearSelection,
            Item ("Select &All", SelectAllCommand, Keys.Control | Keys.A),
            new ToolStripSeparator (),
            copyTo,
            Item ("Paste &From...", () => _ = PasteFromAsync ()));

        var zoom = SubMenu ("&Zoom",
            Item ("&Normal Size", () => CanvasArea.SetZoom (1), Keys.Control | Keys.PageUp),
            Item ("&Large Size", () => CanvasArea.SetZoom (4), Keys.Control | Keys.PageDown),
            Item ("C&ustom...", () => _ = CustomZoomAsync ()),
            new ToolStripSeparator (),
            grid);

        var view = SubMenu ("&View",
            toolBox, colorBox, statusBar, textToolbar,
            new ToolStripSeparator (),
            zoom,
            Item ("&View Bitmap", () => _ = ViewBitmapAsync (), Keys.Control | Keys.F));

        var image = SubMenu ("&Image",
            Item ("&Flip/Rotate...", () => _ = FlipRotateAsync (), Keys.Control | Keys.R),
            Item ("&Stretch/Skew...", () => _ = StretchSkewAsync (), Keys.Control | Keys.W),
            Item ("&Invert Colors", () => Editor.Transform (ImageOps.Invert), Keys.Control | Keys.I),
            Item ("&Attributes...", () => _ = AttributesAsync (), Keys.Control | Keys.E),
            clearImage,
            opaque);

        var colors = SubMenu ("&Colors",
            Item ("S&wap Colors", () => Editor.SwapColors ()),
            Item ("&Edit Colors...", () => _ = EditColorsAsync ()),
            Item ("&Get Colors...", () => _ = GetColorsAsync ()),
            Item ("&Save Colors...", () => _ = SaveColorsAsync ()));

        var helpMenu = SubMenu ("&Help", Item ("&About Paint", () => _ = ShowAsync (new AboutDialog ())));

        // A greyed item also ignores its shortcut, so this has to follow every change, not just the
        // moments the menu is open.
        updateEditMenu = () => {
            var selected = Editor.Selection is not null;
            var typing = textEntry is not null;
            undo.Enabled = Editor.Document.CanUndo || typing || selected;
            redo.Enabled = Editor.Document.CanRedo;
            cut.Enabled = copy.Enabled = selected || typing;
            clearSelection.Enabled = copyTo.Enabled = selected;
            paste.Enabled = true;
        };
        // Asking the system clipboard is slow, too slow to do on every change. So Paste is greyed only
        // while the menu is open, and Ctrl+V still works for a picture copied elsewhere since.
        edit.DropDownOpening += (_, _) => {
            UpdateEditMenu ();
            paste.Enabled = textEntry is not null || Clipboard.ContainsImage ();
        };
        edit.DropDownClosed += (_, _) => UpdateEditMenu ();
        view.DropDownOpening += (_, _) => {
            toolBox.Checked = ToolBox.Visible;
            colorBox.Checked = ColorBox.Visible;
            statusBar.Checked = StatusStrip.Visible;
            textToolbar.Checked = TextToolbar.Visible;
        };
        // Not greyed below 400%, where it only has no visible effect: that would disable Ctrl+G too.
        zoom.DropDownOpening += (_, _) => grid.Checked = Canvas.ShowGrid;
        image.DropDownOpening += (_, _) => opaque.Checked = Editor.Settings.OpaqueSelection;

        foreach (var top in new[] { file, edit, view, image, colors, helpMenu })
            menu.Items.Add (top);

        return menu;
    }

    private static ToolStripMenuItem Item (string text, Action action, Keys shortcut = Keys.None)
    {
        var item = new ToolStripMenuItem (text) { ShortcutKeys = shortcut };
        item.Click += (_, _) => action ();
        return item;
    }

    private static ToolStripMenuItem SubMenu (string text, params ToolStripItem[] items)
    {
        var menu = new ToolStripMenuItem (text);

        foreach (var item in items)
            menu.DropDownItems.Add (item);

        return menu;
    }

    private void Toggle (Control control)
    {
        control.Visible = !control.Visible;
        PerformLayout ();
        CanvasArea.UpdateScrollBars ();
    }

    // While text is being typed, the editing shortcuts belong to the text box.

    private void UndoCommand ()
    {
        if (textEntry is { } entry)
            entry.Undo ();
        else
            Editor.Undo ();
    }

    private void CutCommand ()
    {
        if (textEntry is { } entry) {
            entry.Cut ();
            return;
        }

        CopyToClipboard (Editor.Cut ());
    }

    private void CopyCommand ()
    {
        if (textEntry is { } entry)
            entry.Copy ();
        else
            CopyToClipboard (Editor.Copy ());
    }

    private void PasteCommand ()
    {
        if (textEntry is { } entry) {
            entry.Paste ();
            return;
        }

        if (Clipboard.GetImage () is { } image) {
            using var bitmap = image.ToSKBitmap ()!;
            PasteBitmap (bitmap);
        }
    }

    private void SelectAllCommand ()
    {
        if (textEntry is { } entry)
            entry.SelectAll ();
        else
            Editor.SelectAll ();
    }

    private void CopyToClipboard (SkiaSharp.SKBitmap? bitmap)
    {
        // The clipboard image keeps the bitmap, so it is not disposed here.
        if (bitmap is not null)
            Clipboard.SetImage ((Majorsilence.Forms.Drawing.Image) bitmap!);

        UpdateEditMenu ();
    }

    private void PasteBitmap (SkiaSharp.SKBitmap bitmap)
    {
        // Paste where the user is looking.
        var corner = Canvas.ToImage (new System.Drawing.Point (CanvasView.ImageMargin, CanvasView.ImageMargin));
        Editor.Paste (bitmap, corner);
        CanvasArea.UpdateScrollBars ();
    }
}
