using TsukidenFinancePortal.Models;
namespace TsukidenFinancePortal.Controls;

public static class Theme
{
    public static readonly Color Primary = ColorTranslator.FromHtml("#087A18"), Dark = ColorTranslator.FromHtml("#075C13"),
        Secondary = ColorTranslator.FromHtml("#16852B"), Background = ColorTranslator.FromHtml("#F7F9F7"), Surface = Color.White,
        Border = ColorTranslator.FromHtml("#E2E8F0"), Text = ColorTranslator.FromHtml("#172B24"),
        Muted = ColorTranslator.FromHtml("#64748B"), Accent = ColorTranslator.FromHtml("#E66B36");
    public static Font F(float size, FontStyle s = FontStyle.Regular) => new("Segoe UI", size, s);

    public static void ConfigurePortalWindow(Form form)
    {
        var workingArea = Screen.FromPoint(Cursor.Position).WorkingArea;
        var width = Math.Max(320, Math.Min(940, workingArea.Width - 40));
        var height = Math.Max(240, Math.Min(620, workingArea.Height - 80));

        form.StartPosition = FormStartPosition.CenterScreen;
        form.WindowState = FormWindowState.Normal;
        form.ClientSize = new Size(width, height);
        form.MinimumSize = new Size(Math.Min(780, width), Math.Min(520, height));
    }

    public static Button MakeButton(string text, bool primary = true)
    {
        var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(90, 40), FlatStyle = FlatStyle.Flat, Font = F(10),
            BackColor = primary ? Primary : Surface, ForeColor = primary ? Color.White : Text, Cursor = Cursors.Hand };
        b.FlatAppearance.BorderColor = primary ? Primary : Border;
        b.FlatAppearance.MouseOverBackColor = primary ? Dark : Background;
        return b;
    }

    /// <summary>Loads the icon image if it exists, otherwise draws a letter badge.</summary>
    public static Image Icon(AppResource r, int size)
    {
        try { if (!string.IsNullOrEmpty(r.IconPath) && File.Exists(r.IconPath)) { using var src = Image.FromFile(r.IconPath); return new Bitmap(src, size, size); } } catch { }
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var c = r.ResourceType switch { "DesktopApp" => Dark, "Folder" => Accent, "File" => Muted, _ => Secondary };
        using (var br = new SolidBrush(c)) g.FillEllipse(br, 0, 0, size - 1, size - 1);
        using var f = F(size / 2.6f, FontStyle.Bold);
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
