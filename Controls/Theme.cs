using TsukidenFinancePortal.Models;
namespace TsukidenFinancePortal.Controls;

/// <summary>Central design system: colors, spacing, fonts, buttons, inputs, grids.</summary>
public static class Theme
{
    // ---- palette ----
       // ---- palette ----
    public static readonly Color Primary = ColorTranslator.FromHtml("#1A5C35"), Dark = ColorTranslator.FromHtml("#12432A"),
        Secondary = ColorTranslator.FromHtml("#237045"), Background = ColorTranslator.FromHtml("#F5F8F6"), Surface = Color.White,
        Border = ColorTranslator.FromHtml("#DDE7E0"), Text = ColorTranslator.FromHtml("#22302A"),
        Muted = ColorTranslator.FromHtml("#6B7A71"), Accent = ColorTranslator.FromHtml("#237045"),
        LightGreen = ColorTranslator.FromHtml("#E3F0E8"), SoftGreen = ColorTranslator.FromHtml("#F0F7F3"),
        Tint = ColorTranslator.FromHtml("#C2DECD"),
        Danger = ColorTranslator.FromHtml("#C0392B"), DangerSoft = ColorTranslator.FromHtml("#FDECEA"),
        Warning = ColorTranslator.FromHtml("#B9770E"), Disabled = ColorTranslator.FromHtml("#B8C2B9");
    // ---- spacing scale (use instead of magic numbers) ----
    public const int S1 = 4, S2 = 8, S3 = 12, S4 = 16, S5 = 24, S6 = 32;
    public const int ControlHeight = 44;   // touch-friendly minimum

    // Fonts are cached: creating a new Font per call leaks GDI handles on a long-running kiosk.
    static readonly Dictionary<(float, FontStyle), Font> fonts = [];
    public static Font F(float size, FontStyle s = FontStyle.Regular)
    {
        if (!fonts.TryGetValue((size, s), out var f)) fonts[(size, s)] = f = new Font("Segoe UI", size, s);
        return f;
    }

    /// <summary>Window size rules are unchanged from the original application.</summary>
    public static void ConfigurePortalWindow(Form form)
    {
        form.Icon = PortalBranding.Icon;
        var workingArea = Screen.FromPoint(Cursor.Position).WorkingArea;
        var width = Math.Max(320, Math.Min(1280, workingArea.Width - 40));
        var height = Math.Max(240, Math.Min(820, workingArea.Height - 80));

        form.AutoScaleMode = AutoScaleMode.Dpi;
        form.StartPosition = FormStartPosition.CenterScreen;
        form.WindowState = FormWindowState.Normal;
        form.ClientSize = new Size(width, height);
        form.MinimumSize = new Size(Math.Min(900, width), Math.Min(600, height));
    }

    public static Button MakeButton(string text, bool primary = true, bool danger = false)
    {
        var solid = primary || danger;
        var fill = danger ? Danger : primary ? Primary : Surface;
        var b = new Button
        {
            Text = text, AutoSize = true, MinimumSize = new Size(96, ControlHeight), FlatStyle = FlatStyle.Flat, Font = F(10, FontStyle.Bold),
            BackColor = fill, ForeColor = solid ? Color.White : Text, Cursor = Cursors.Hand, UseVisualStyleBackColor = false,
            Padding = new Padding(S3, 0, S3, 0), Margin = new Padding(0, 0, S2, 0)
        };
        b.FlatAppearance.BorderColor = danger ? Danger : primary ? Primary : Border;
        b.FlatAppearance.MouseOverBackColor = danger ? ColorTranslator.FromHtml("#A5301F") : primary ? Dark : LightGreen;
        b.FlatAppearance.MouseDownBackColor = danger ? ColorTranslator.FromHtml("#8E281A") : primary ? Secondary : Tint;
        b.EnabledChanged += (_, _) =>
        {
            b.BackColor = b.Enabled ? fill : (solid ? Disabled : Background);
            b.ForeColor = b.Enabled ? (solid ? Color.White : Text) : Muted;
            b.Cursor = b.Enabled ? Cursors.Hand : Cursors.Default;
        };
        return b;
    }

    /// <summary>Consistent input look: font, flat border, spacing.</summary>
    public static T StyleInput<T>(T c, int width = 0) where T : Control
    {
        c.Font = F(10.5f); c.Margin = new Padding(0, 0, S2, S2);
        if (width > 0) c.Width = width;
        if (c is TextBox t) { t.BorderStyle = BorderStyle.FixedSingle; t.BackColor = Surface; t.ForeColor = Text; }
        if (c is ComboBox cb) { cb.FlatStyle = FlatStyle.Flat; cb.BackColor = Surface; cb.ForeColor = Text; }
        return c;
    }

    public static Label FieldLabel(string text) =>
        new() { Text = text, AutoSize = true, Font = F(9, FontStyle.Bold), ForeColor = Muted, Margin = new Padding(0, S2, 0, S1) };

    public static void StyleGrid(DataGridView g)
    {
        g.Dock = DockStyle.Fill; g.ReadOnly = true; g.AllowUserToAddRows = false; g.AllowUserToDeleteRows = false; g.AllowUserToResizeRows = false;
        g.RowHeadersVisible = false; g.BackgroundColor = Surface; g.BorderStyle = BorderStyle.None; g.EnableHeadersVisualStyles = false;
        g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal; g.GridColor = Border;
        g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing; g.ColumnHeadersHeight = 42;
        g.SelectionMode = DataGridViewSelectionMode.FullRowSelect; g.MultiSelect = false;
        g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        g.RowTemplate.Height = 40;
        var h = g.ColumnHeadersDefaultCellStyle;
        h.BackColor = LightGreen; h.ForeColor = Dark; h.Font = F(9.5f, FontStyle.Bold); h.SelectionBackColor = LightGreen; h.SelectionForeColor = Dark;
        h.Padding = new Padding(S2, 0, 0, 0);
        var d = g.DefaultCellStyle;
        d.Font = F(10); d.ForeColor = Text; d.BackColor = Surface; d.SelectionBackColor = Tint; d.SelectionForeColor = Text;
        d.Padding = new Padding(S2, 0, 0, 0);
        g.AlternatingRowsDefaultCellStyle.BackColor = SoftGreen;
        g.AlternatingRowsDefaultCellStyle.SelectionBackColor = Tint;
        g.AlternatingRowsDefaultCellStyle.SelectionForeColor = Text;
        // DataGridView.DoubleBuffered is protected; enable it to remove scroll flicker.
        typeof(DataGridView).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.SetValue(g, true);
    }

    public static string TypeLabel(string type) => type switch
    {
        "DesktopApp" => "Application",
        "Link" => "Website",
        "Folder" => "Shared folder",
        "File" => "Document",
        _ => type
    };

    /// <summary>Loads the icon image if it exists, otherwise draws a letter badge.</summary>
    public static Image Icon(AppResource r, int size)
    {
        try { if (!string.IsNullOrEmpty(r.IconPath) && File.Exists(r.IconPath)) { using var src = Image.FromFile(r.IconPath); return new Bitmap(src, size, size); } } catch { }
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        var c = r.ResourceType switch { "DesktopApp" => Dark, "Folder" => Accent, "File" => Muted, _ => Secondary };
        using (var br = new SolidBrush(c)) g.FillEllipse(br, 0, 0, size - 1, size - 1);
        using var f = new Font("Segoe UI", size / 2.6f, FontStyle.Bold);
        var s = r.Name.Length > 0 ? r.Name[..1].ToUpper() : "?";
        var m = g.MeasureString(s, f);
        g.DrawString(s, f, Brushes.White, (size - m.Width) / 2, (size - m.Height) / 2);
        return bmp;
    }
}

public class RoundedPanel : Panel
{
    public bool Selected { get; set; }
    public int Radius { get; set; } = 12;
    public RoundedPanel() { DoubleBuffered = true; BackColor = Theme.Surface; ResizeRedraw = true; }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var rect = new Rectangle(1, 1, Width - 3, Height - 3);
        using var p = new System.Drawing.Drawing2D.GraphicsPath();
        int d = Radius * 2;
        p.AddArc(rect.X, rect.Y, d, d, 180, 90); p.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        p.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90); p.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90); p.CloseFigure();
        using var fill = new SolidBrush(BackColor); e.Graphics.FillPath(fill, p);
        using var pen = new Pen(Selected || Focused ? Theme.Accent : Theme.Border, Selected || Focused ? 2.5f : 1f);
        e.Graphics.DrawPath(pen, p);
    }
}
