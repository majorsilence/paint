// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using Majorsilence.Forms;
using PaintApp.Core;
using PaintApp.Dialogs;
using SkiaSharp;

namespace PaintApp;

// Every dialog here is awaited and every file is read and written as a stream: the browser and the
// mobile platforms cannot block, and give a picked file no path.
public partial class MainForm
{
    private const string AppName = "Paint";
    private const string OpenFilter = "Pictures|*.bmp;*.png;*.jpg;*.jpeg;*.gif|All files|*.*";
    private const string SaveFilter = "Bitmap (*.bmp)|*.bmp|PNG (*.png)|*.png|JPEG (*.jpg)|*.jpg;*.jpeg";
    private const string PaletteFilter = "Palette (*.pal)|*.pal";

    private string? filePath;                  // set when the file can be written to again by path
    private SaveFileDialog? savedThrough;      // otherwise, the dialog that holds the platform's handle
    private string fileName = "untitled";
    private bool closeConfirmed;
    private bool askingToClose;

    internal string FileName => fileName;

    private void UpdateTitle () => Text = $"{fileName} - {AppName}";

    private void SetFile (string name, string? path, SaveFileDialog? dialog)
    {
        fileName = Path.GetFileName (name);
        filePath = path;
        savedThrough = dialog;
        UpdateTitle ();
    }

    protected override void OnFormClosing (FormClosingEventArgs e)
    {
        base.OnFormClosing (e);
        FinishDrawing ();

        if (e.Cancel || closeConfirmed || !Editor.Document.IsDirty)
            return;

        // The question cannot be waited for here, so cancel and close again once it is answered.
        e.Cancel = true;
        _ = CloseAfterAskingAsync ();
    }

    private async Task CloseAfterAskingAsync ()
    {
        if (askingToClose)
            return;

        askingToClose = true;

        try {
            if (await ConfirmDiscardAsync ()) {
                closeConfirmed = true;
                Close ();
            }
        } finally {
            askingToClose = false;
        }
    }

    // Text being typed, or a curve or polygon not yet closed, belongs to the picture being saved.
    private void FinishDrawing ()
    {
        CommitText ();
        Editor.Tool.Finish ();
    }

    /// <summary>Offers to save unsaved work.</summary>
    /// <returns>Whether it is all right to throw the picture away.</returns>
    private async Task<bool> ConfirmDiscardAsync ()
    {
        FinishDrawing ();

        if (!Editor.Document.IsDirty)
            return true;

        var answer = await MessageBox.ShowAsync ($"Save changes to {fileName}?", AppName, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);

        return answer switch {
            DialogResult.Yes => await SaveAsync (),
            DialogResult.No => true,
            _ => false,
        };
    }

    private async Task NewAsync ()
    {
        if (!await ConfirmDiscardAsync ())
            return;

        Editor.Load (Bitmaps.Create (640, 480, SKColors.White));
        SetFile ("untitled", null, null);
        CanvasArea.SetZoom (1);
    }

    private async Task OpenAsync ()
    {
        if (!await ConfirmDiscardAsync ())
            return;

        using var dialog = new OpenFileDialog { Filter = OpenFilter };

        if (await dialog.ShowDialogAsync (this) != DialogResult.OK)
            return;

        await ReportingErrorsAsync ("open", async () => {
            await using var stream = await dialog.OpenFileAsync ();
            var bitmap = await LoadAsync (stream);
            Editor.Load (bitmap);

            // A GIF cannot be written back, and neither can a file with no path.
            var path = Path.IsPathRooted (dialog.FileName) && !dialog.FileName.EndsWith (".gif", StringComparison.OrdinalIgnoreCase)
                ? dialog.FileName
                : null;

            SetFile (dialog.FileName, path, null);
            CanvasArea.SetZoom (1);
        });
    }

    private async Task<bool> SaveAsync ()
    {
        if (filePath is not null)
            return await WriteAsync (fileName, () => Task.FromResult<Stream> (File.Create (filePath)));

        if (savedThrough is { } dialog)
            return await WriteAsync (fileName, () => dialog.OpenFileAsync ());

        return await SaveAsAsync ();
    }

    private async Task<bool> SaveAsAsync ()
    {
        FinishDrawing ();

        // Android's picker appends the default extension even to a name that has one.
        var suggested = Path.GetFileNameWithoutExtension (fileName);

        var dialog = new SaveFileDialog {
            Filter = SaveFilter,
            DefaultExt = "bmp",
            AddExtension = true,
            FileName = OperatingSystem.IsAndroid () ? suggested : suggested + ".bmp",
        };

        if (await dialog.ShowDialogAsync (this) != DialogResult.OK)
            return false;

        if (!await WriteAsync (dialog.FileName, () => dialog.OpenFileAsync ()))
            return false;

        var rooted = Path.IsPathRooted (dialog.FileName);
        SetFile (dialog.FileName, rooted ? dialog.FileName : null, rooted ? null : dialog);
        return true;
    }

    private async Task<bool> WriteAsync (string name, Func<Task<Stream>> open)
    {
        FinishDrawing ();

        var saved = await ReportingErrorsAsync ("save", async () => {
            using var picture = Editor.Render ();
            await WriteBitmapAsync (picture, name, open);
        });

        if (saved)
            Editor.Document.IsDirty = false;

        return saved;
    }

    // Encoded in full before the destination is touched, so a failure cannot leave half a file.
    private async Task WriteBitmapAsync (SKBitmap picture, string name, Func<Task<Stream>> open)
    {
        var data = new MemoryStream ();
        ImageCodec.Save (picture, data, ImageCodec.FormatFor (name, Editor.Document.IsMonochrome));

        await using var stream = await open ();
        await stream.WriteAsync (data.ToArray ());
        await stream.FlushAsync ();
    }

    private static async Task<SKBitmap> LoadAsync (Stream stream)
    {
        // Browser streams only read asynchronously.
        var data = new MemoryStream ();
        await stream.CopyToAsync (data);
        data.Position = 0;
        return ImageCodec.Load (data);
    }

    private static async Task<bool> ReportingErrorsAsync (string verb, Func<Task> action)
    {
        try {
            await action ();
            return true;
        } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or NotSupportedException) {
            await MessageBox.ShowAsync ($"Could not {verb} the file.\n\n{ex.Message}", AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    private async Task CopyToAsync ()
    {
        using var selection = Editor.Copy ();

        if (selection is null)
            return;

        using var dialog = new SaveFileDialog { Filter = SaveFilter, DefaultExt = "bmp", AddExtension = true };

        if (await dialog.ShowDialogAsync (this) == DialogResult.OK)
            await ReportingErrorsAsync ("save", () => WriteBitmapAsync (selection, dialog.FileName, () => dialog.OpenFileAsync ()));
    }

    private async Task PasteFromAsync ()
    {
        CommitText ();
        using var dialog = new OpenFileDialog { Filter = OpenFilter };

        if (await dialog.ShowDialogAsync (this) != DialogResult.OK)
            return;

        await ReportingErrorsAsync ("open", async () => {
            await using var stream = await dialog.OpenFileAsync ();
            using var bitmap = await LoadAsync (stream);
            PasteBitmap (bitmap);
        });
    }

    // ── Dialogs ──────────────────────────────────────────────────────────────────────────────────

    private async Task<DialogResult> ShowAsync (Form dialog)
    {
        CommitText ();
        return await dialog.ShowDialogAsync (this);
    }

    private async Task AttributesAsync ()
    {
        using var dialog = new AttributesDialog (Editor.Document);

        if (await ShowAsync (dialog) != DialogResult.OK)
            return;

        Editor.ResizeImage (dialog.ImageWidth, dialog.ImageHeight);
        Editor.SetMonochrome (dialog.Monochrome);
    }

    private async Task FlipRotateAsync ()
    {
        using var dialog = new FlipRotateDialog ();

        if (await ShowAsync (dialog) == DialogResult.OK)
            Editor.Transform (dialog.Transform);
    }

    private async Task StretchSkewAsync ()
    {
        using var dialog = new StretchSkewDialog ();

        if (await ShowAsync (dialog) == DialogResult.OK)
            await ReportingErrorsAsync ("resize", () => {
                Editor.Transform (dialog.Transform (Editor.Document.Background));
                return Task.CompletedTask;
            });
    }

    private async Task CustomZoomAsync ()
    {
        using var dialog = new CustomZoomDialog (Editor.Zoom);

        if (await ShowAsync (dialog) == DialogResult.OK)
            CanvasArea.SetZoom (dialog.Zoom);
    }

    private async Task ViewBitmapAsync ()
    {
        CommitText ();
        using var viewer = new ViewBitmapForm (Editor.Render ());
        await viewer.ShowDialogAsync (this);
    }

    private async Task EditColorsAsync ()
    {
        using var dialog = new ColorDialog { Color = ToColor (ColorBox.Colors[ColorBox.Slot]), FullOpen = true };

        if (await dialog.ShowDialogAsync (this) == DialogResult.OK)
            ColorBox.SetSlotColor (ToSkColor (dialog.Color));
    }

    private async Task GetColorsAsync ()
    {
        using var dialog = new OpenFileDialog { Filter = PaletteFilter };

        if (await dialog.ShowDialogAsync (this) != DialogResult.OK)
            return;

        await ReportingErrorsAsync ("open", async () => {
            await using var stream = await dialog.OpenFileAsync ();
            var data = new MemoryStream ();
            await stream.CopyToAsync (data);
            data.Position = 0;
            ColorBox.SetColors (Palette.Load (data));
        });
    }

    private async Task SaveColorsAsync ()
    {
        using var dialog = new SaveFileDialog { Filter = PaletteFilter, DefaultExt = "pal", AddExtension = true };

        if (await dialog.ShowDialogAsync (this) != DialogResult.OK)
            return;

        await ReportingErrorsAsync ("save", async () => {
            var data = new MemoryStream ();
            Palette.Save (data, ColorBox.Colors);
            await using var stream = await dialog.OpenFileAsync ();
            await stream.WriteAsync (data.ToArray ());
        });
    }
}
