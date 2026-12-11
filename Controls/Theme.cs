using TsukidenFinancePortal.Models;
namespace TsukidenFinancePortal.Controls;

public static class Theme
{
    public static readonly Color Primary = ColorTranslator.FromHtml("#76B947"), Dark = ColorTranslator.FromHtml("#5A9638"),
        Secondary = ColorTranslator.FromHtml("#659F3D"), Background = ColorTranslator.FromHtml("#F6F8F5"), Surface = Color.White,
        Border = ColorTranslator.FromHtml("#E1E9DE"), Text = ColorTranslator.FromHtml("#26332A"),
        Muted = ColorTranslator.FromHtml("#738074"), Accent = ColorTranslator.FromHtml("#5A9638"),
        LightGreen = ColorTranslator.FromHtml("#EAF5E3"), SoftGreen = ColorTranslator.FromHtml("#F3F8EF");
    public static Font F(float size, FontStyle s = FontStyle.Regular) => new("Segoe UI", size, s);

    public static void ConfigurePortalWindow(Form form)
    {
        var workingArea = Screen.FromPoint(Cursor.Position).WorkingArea;
        var width = Math.Max(320, Math.Min(1280, workingArea.Width - 40));
        var height = Math.Max(240, Math.Min(820, workingArea.Height - 80));

        form.StartPosition = FormStartPosition.CenterScreen;
        form.WindowState = FormWindowState.Normal;
        form.ClientSize = new Size(width, height);
        form.MinimumSize = new Size(Math.Min(900, width), Math.Min(600, height));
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
