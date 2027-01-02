// SPDX-License-Identifier: MIT OR Apache-2.0 OR BSD-3-Clause
using System.Drawing;
using Majorsilence.Forms;
using PaintApp.Controls;
using PaintApp.Core;
using PaintApp.Core.Tools;
using PaintApp.Dialogs;
using SkiaSharp;

namespace PaintApp;

public partial class MainForm : Form
{
    private readonly ToolStripStatusLabel help = new ("For Help, see the About box.") { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly ToolStripStatusLabel position = new ("") { AutoSize = false, Width = 90 };
    private readonly ToolStripStatusLabel size = new ("") { AutoSize = false, Width = 90 };
    private readonly Majorsilence.Forms.Timer spray = new () { Interval = 30 };

    private TextBox? textEntry;
    private bool keepTextToolbar;
    private SKRectI textArea;

    public MainForm ()
        : this (
            adaptive: OperatingSystem.IsAndroid () || OperatingSystem.IsIOS () || OperatingSystem.IsBrowser (),
            touch: OperatingSystem.IsAndroid () || OperatingSystem.IsIOS ())
    {
    }

    /// <param name="adaptive">Whether the layout follows the size of the screen. See MainForm.Layout.cs.</param>
    /// <param name="touch">Whether to make targets big enough for fingers.</param>
    public MainForm (bool adaptive, bool touch)
    {
        this.adaptive = adaptive;
        Theme.SetBuiltInTheme (BuiltInTheme.Classic);

        Size = new Size (800, 600);

        // A phone's screen is the size it is: a minimum would only push the bottom out of sight.
        if (!adaptive)
            MinimumSize = new Size (320, 360);

        Editor = new PaintEditor ();
        CanvasArea = new CanvasArea (Editor) { Dock = DockStyle.Fill };
        ToolBox = new ToolBox (Editor, touch) { Dock = DockStyle.Left };
        ColorBox = new ColorBox (Editor, touch) { Dock = DockStyle.Bottom };
        TextToolbar = new TextToolbar { Dock = DockStyle.Top, Visible = false };
        StatusStrip = new StatusStrip { Dock = DockStyle.Bottom };
        StatusStrip.Items.Add (help);
        StatusStrip.Items.Add (position);
        StatusStrip.Items.Add (size);
        MenuStrip = BuildMenu ();

        // Docking is applied from the last control added to the first.
        Controls.Add (CanvasArea);
        Controls.Add (TextToolbar);
        Controls.Add (ToolBox);
        Controls.Add (ColorBox);
        Controls.Add (StatusStrip);
        Controls.Add (MenuStrip);

        Editor.Invalidated += (_, _) => {
            Canvas.Invalidate ();
            UpdateSizeText ();
            UpdateEditMenu ();
        };
        Editor.Document.Changed += (_, _) => {
            Canvas.Invalidate ();
            UpdateEditMenu ();
        };
        Editor.ToolChanged += (_, _) => {
            CommitText ();
            ShowTextToolbarFor (Editor.ToolKind);
            ToolBox.Invalidate ();
        };
        Editor.ColorsChanged += (_, _) => StyleTextEntry ();
        Editor.ZoomRequested += (zoom, around) => CanvasArea.SetZoom (zoom, around);
        Editor.TextRequested += BeginText;
        ColorBox.EditRequested += async (_, _) => await EditColorsAsync ();
        TextToolbar.FontChoiceChanged += (_, _) => StyleTextEntry ();

        Canvas.PointerPositionChanged += point => position.Text = point is { } p ? $"{p.X}, {p.Y}" : "";
        Canvas.InterceptPress = () => {
            if (textEntry is null)
                return false;

            CommitText ();
            return true;
        };
        Canvas.StrokeChanged += down => {
            if (down)
                spray.Start ();
            else
                spray.Stop ();
        };
        Canvas.ViewChanged += (_, _) => PlaceTextEntry ();
        CanvasArea.ZoomChanging += (_, _) => CommitText ();
        spray.Tick += (_, _) => Editor.Tool.Tick ();

        BackRequested += (_, e) => e.Cancel = CancelOpenDialog ();

        UpdateTitle ();
        UpdateEditMenu ();
    }

    public PaintEditor Editor { get; }

    public CanvasArea CanvasArea { get; }

    public CanvasView Canvas => CanvasArea.View;

    public ToolBox ToolBox { get; }

    public ColorBox ColorBox { get; }

    public TextToolbar TextToolbar { get; }

    public StatusStrip StatusStrip { get; }

    public MenuStrip MenuStrip { get; }

    protected override void OnShown (EventArgs e)
    {
        base.OnShown (e);
        CanvasArea.UpdateScrollBars ();
        Canvas.Focus ();
    }

    protected override void Dispose (bool disposing)
    {
        if (disposing)
            spray.Dispose ();

        base.Dispose (disposing);
    }

    private void UpdateSizeText ()
        => size.Text = Editor.Selection is { } selection ? $"{selection.Bounds.Width} x {selection.Bounds.Height}" : "";

    // ── Text tool ────────────────────────────────────────────────────────────────────────────────

    private void BeginText (SKRectI area)
    {
        CommitText ();
        textArea = area;
        textEntry = new TextBox { Multiline = true, BorderStyle = BorderStyle.FixedSingle };
        PlaceTextEntry ();
        textEntry.KeyDown += (_, e) => {
            if (e.KeyCode == Keys.Escape) {
                EndText ();
                e.Handled = true;
            }
        };

        Canvas.Controls.Add (textEntry);
        StyleTextEntry ();
        textEntry.Focus ();
        UpdateEditMenu ();
    }

    private void PlaceTextEntry ()
    {
        if (textEntry is null)
            return;

        var bounds = Canvas.ToView (textArea);
        textEntry.SetBounds (bounds.X, bounds.Y, bounds.Width, bounds.Height);
    }

    // The toolbar comes and goes with the text tool, unless View asked for it to stay.
    private void ShowTextToolbarFor (ToolKind tool)
    {
        var wanted = tool == ToolKind.Text || keepTextToolbar;

        if (TextToolbar.Visible == wanted)
            return;

        TextToolbar.Visible = wanted;
        PerformLayout ();
        CanvasArea.UpdateScrollBars ();
    }

    private void StyleTextEntry ()
    {
        if (textEntry is null)
            return;

        var style = Majorsilence.Forms.Drawing.FontStyle.Regular;

        if (TextToolbar.Bold)
            style |= Majorsilence.Forms.Drawing.FontStyle.Bold;

        if (TextToolbar.Italic)
            style |= Majorsilence.Forms.Drawing.FontStyle.Italic;

        if (TextToolbar.Underline)
            style |= Majorsilence.Forms.Drawing.FontStyle.Underline;

        var family = TextToolbar.Family ?? textEntry.Font.FontFamily.Name;
        textEntry.Font = new Majorsilence.Forms.Drawing.Font (family, TextToolbar.PixelSize * Editor.Zoom * 72 / 96, style);
        textEntry.ForeColor = ToColor (Editor.Document.Foreground);
        textEntry.BackColor = ToColor (Editor.Document.Background);
    }

    /// <summary>Writes the text being typed into the picture.</summary>
    internal void CommitText ()
    {
        if (textEntry is not { } entry)
            return;

        var text = entry.Text;
        EndText ();

        using var font = TextToolbar.CreateFont ();
        Editor.CommitText (textArea, text, font, TextToolbar.Underline, Editor.Settings.OpaqueSelection);
    }

    private void EndText ()
    {
        if (textEntry is not { } entry)
            return;

        textEntry = null;
        Canvas.Controls.Remove (entry);
        entry.Dispose ();
        Canvas.Focus ();
        Canvas.Invalidate ();
        UpdateEditMenu ();
    }

    private static Color ToColor (SKColor color) => Color.FromArgb (color.Alpha, color.Red, color.Green, color.Blue);

    private static SKColor ToSkColor (Color color) => new (color.R, color.G, color.B);
}
