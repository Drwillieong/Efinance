using System.Drawing.Drawing2D;
using TsukidenFinancePortal.Controls;
using TsukidenFinancePortal.Services;
namespace TsukidenFinancePortal.Forms;

public class LoginForm : Form
{
    static readonly Color Line = Color.FromArgb(214, 220, 216);
    static readonly Font IconFont = new("Segoe MDL2 Assets", 12f);

    // Logo is capped to a small, fixed box (client feedback: it was too large).
    const int LogoMaxWidth = 250;
    const int LogoMaxHeight = 88;

    readonly TextBox user = new() { Font = Theme.F(11), PlaceholderText = "Enter your username", AccessibleName = "Username" };
    readonly TextBox pass = new() { Font = Theme.F(11), PlaceholderText = "Enter your password", AccessibleName = "Password", UseSystemPasswordChar = true };
    readonly Banner error = new() { Visible = false, Dock = DockStyle.Fill, Height = 46, Margin = new Padding(0, 16, 0, 0) };
    readonly Label capsHint = new() { Text = "Caps Lock is on", ForeColor = Theme.Warning, Font = Theme.F(9), AutoSize = true, Visible = false, Margin = new Padding(2, 8, 0, 0) };
    readonly RoundButton login = new() { Text = "Sign in", Dock = DockStyle.Fill, Height = 50, Margin = new Padding(0, 24, 0, 0) };
    readonly ToolTip tips = new();

    public LoginForm(AuthService auth)
    {
        Text = "eFinance | Tsukiden Finance Portal"; Theme.ConfigurePortalWindow(this);
        BackColor = Theme.Surface; FormBorderStyle = FormBorderStyle.Sizable; MaximizeBox = true; Font = Theme.F(10);
        MinimumSize = new Size(760, 640);

        var brand = new BrandPanel { Dock = DockStyle.Left };
        var pane = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Surface };

        // ================= SIGN-IN FORM =================
        var form = new TableLayoutPanel { Width = 400, AutoSize = true, ColumnCount = 1, BackColor = Theme.Surface };
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        void Add(Control c) { form.RowStyles.Add(new RowStyle(SizeType.AutoSize)); form.Controls.Add(c); }
        Label MakeLabel(string t, float size, FontStyle style, Color color, Padding margin, ContentAlignment align = ContentAlignment.TopLeft) =>
            new() { Text = t, AutoSize = true, Font = Theme.F(size, style), ForeColor = color, Margin = margin, TextAlign = align };

        // Small logo shown above the form only when the brand panel is hidden (narrow window)
        var compactLogo = new PictureBox
        {
            Image = PortalBranding.Logo,
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Theme.Surface,
            Size = FitLogo(LogoMaxWidth, LogoMaxHeight).Size,
            Margin = new Padding(0, 0, 0, 28),
            Visible = false
        };

        var eye = new Button
        {
            Text = "\uE7B3",
            Font = IconFont,
            Width = 42,
            Dock = DockStyle.Right,
            FlatStyle = FlatStyle.Flat,
            ForeColor = Theme.Muted,
            BackColor = Theme.Background,
            Cursor = Cursors.Hand,
            AccessibleName = "Show password"
        };
        eye.FlatAppearance.BorderSize = 0;
        eye.FlatAppearance.MouseOverBackColor = Theme.SoftGreen;
        tips.SetToolTip(eye, "Show password");
        eye.Click += (_, _) =>
        {
            pass.UseSystemPasswordChar = !pass.UseSystemPasswordChar;
            var hidden = pass.UseSystemPasswordChar;
            eye.Text = hidden ? "\uE7B3" : "\uED1A";
            eye.AccessibleName = hidden ? "Show password" : "Hide password";
            tips.SetToolTip(eye, eye.AccessibleName);
            pass.Focus();
        };

        var userField = new Field(user, "\uE77B");
        var passField = new Field(pass, "\uE72E", eye);

        Add(compactLogo);
        Add(MakeLabel("Welcome back", 24, FontStyle.Bold, Theme.Text, new Padding(0, 0, 0, 6)));
        Add(MakeLabel("Sign in with your eFinance account to continue.", 10, FontStyle.Regular, Theme.Muted, new Padding(2, 0, 0, 32)));
        Add(MakeLabel("Username", 9.5f, FontStyle.Bold, Theme.Text, new Padding(2, 0, 0, 8)));
        Add(userField);
        Add(MakeLabel("Password", 9.5f, FontStyle.Bold, Theme.Text, new Padding(2, 20, 0, 8)));
        Add(passField);
        Add(capsHint);
        Add(error);
        Add(login);
        Add(MakeLabel("Forgot your password? Contact your administrator.", 9, FontStyle.Regular, Theme.Muted, new Padding(2, 20, 0, 0)));
        pane.Controls.Add(form);

        // ================= RESPONSIVE LAYOUT =================
        void LayoutAll()
        {
            bool wide = ClientSize.Width >= 860;
            brand.Visible = wide;                 // narrow window: form only
            compactLogo.Visible = !wide;          // ...with the small logo on top
            brand.Width = Math.Clamp((int)(ClientSize.Width * 0.40), 340, 520);
            form.Width = Math.Clamp(pane.ClientSize.Width - 96, 320, 400);
            var h = form.GetPreferredSize(new Size(form.Width, 0)).Height;
            form.Location = new Point(
                Math.Max(24, (pane.ClientSize.Width - form.Width) / 2),
                Math.Max(24, (pane.ClientSize.Height - h) / 2));
        }
        pane.Resize += (_, _) => LayoutAll();
        Resize += (_, _) => LayoutAll();

        Controls.Add(pane); Controls.Add(brand);
        AcceptButton = login;
        Shown += (_, _) => { LayoutAll(); user.Focus(); };
        FormClosed += (_, _) => tips.Dispose();

        // ================= BEHAVIOUR =================
        void UpdateCaps() => capsHint.Visible = pass.Focused && IsKeyLocked(Keys.CapsLock);
        pass.Enter += (_, _) => UpdateCaps();
        pass.KeyUp += (_, _) => UpdateCaps();
        pass.Leave += (_, _) => capsHint.Visible = false;

        void ShowError(string? message, params Field[] fields)
        {
            error.Text = message ?? "";
            error.Visible = !string.IsNullOrEmpty(message);
            userField.Invalid = fields.Contains(userField);
            passField.Invalid = fields.Contains(passField);
        }
        // Typing removes the error (clearing the box in code does not)
        foreach (var box in new[] { user, pass })
            box.TextChanged += (_, _) => { if (box.TextLength > 0) ShowError(null); };

        login.Click += async (_, _) =>
        {
            ShowError(null);
            if (string.IsNullOrWhiteSpace(user.Text)) { ShowError("Enter your username.", userField); user.Focus(); return; }
            if (pass.TextLength == 0) { ShowError("Enter your password.", passField); pass.Focus(); return; }

            var success = false;
            login.Enabled = user.Enabled = pass.Enabled = eye.Enabled = false;
            login.Text = "Signing in…"; UseWaitCursor = true;
            try
            {
                var (ok, msg) = await auth.LoginAsync(user.Text.Trim(), pass.Text);
                success = ok;
                if (ok) { DialogResult = DialogResult.OK; Close(); }
                else ShowError(msg, userField, passField);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                ShowError("Couldn't sign in. Check your connection, then try again.");
            }
            finally
            {
                if (!success)
                {
                    UseWaitCursor = false;
                    login.Enabled = user.Enabled = pass.Enabled = eye.Enabled = true;
                    login.Text = "Sign in"; pass.Clear(); pass.Focus();
                }
            }
        };
    }

    // ================= HELPERS =================

    static GraphicsPath Rounded(Rectangle r, int d)
    {
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90); path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    /// <summary>Largest logo size that fits the box while keeping its aspect ratio (never upscaled).</summary>
    static Rectangle FitLogo(int maxW, int maxH)
    {
        var logo = PortalBranding.Logo;
        double scale = Math.Min(1.0, Math.Min((double)maxW / logo.Width, (double)maxH / logo.Height));
        return new Rectangle(0, 0, Math.Max(1, (int)(logo.Width * scale)), Math.Max(1, (int)(logo.Height * scale)));
    }

    // ================= CONTROLS =================

    /// <summary>Brand side: small logo, headline, supporting line, feature list and a rising-bar motif.</summary>
    sealed class BrandPanel : Panel
    {
        const int Margin_ = 56;
        public BrandPanel() { DoubleBuffered = true; ResizeRedraw = true; BackColor = Theme.LightGreen; }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            // Soft vertical gradient background
            using (var bg = new LinearGradientBrush(ClientRectangle, Theme.LightGreen, Theme.SoftGreen, 90f))
                g.FillRectangle(bg, ClientRectangle);

            // Rising bars along the bottom, echoing the logo mark
            using (var soft = new SolidBrush(Color.FromArgb(22, Theme.Primary)))
            {
                int gap = 12, count = 5;
                int w = Math.Max(20, (Width - Margin_ * 2 - gap * (count - 1)) / count);
                for (int i = 0; i < count; i++)
                {
                    int h = 60 + i * 34;
                    using var bar = Rounded(new Rectangle(Margin_ + i * (w + gap), Height - h, w, h + 24), 18);
                    g.FillPath(soft, bar);
                }
            }

            // Logo: small and fixed
            var fit = FitLogo(LogoMaxWidth, LogoMaxHeight);
            g.DrawImage(PortalBranding.Logo, new Rectangle(Margin_, 44, fit.Width, fit.Height));

            const TextFormatFlags wrap = TextFormatFlags.WordBreak | TextFormatFlags.NoPadding;
            int width = Width - Margin_ * 2;
            int y = Math.Max(150, Height / 4);

            // Headline
            const string headline = "Your finance apps and files, in one place.";
            var hFont = Theme.F(22, FontStyle.Bold);
            var hSize = TextRenderer.MeasureText(g, headline, hFont, new Size(width, 0), wrap);
            TextRenderer.DrawText(g, headline, hFont, new Rectangle(Margin_, y, width, hSize.Height), Theme.Text, wrap);
            y += hSize.Height + 14;

            // Supporting line
            const string sub = "Sign in once to reach the tools you use every day.";
            var sFont = Theme.F(10.5f);
            var sSize = TextRenderer.MeasureText(g, sub, sFont, new Size(width, 0), wrap);
            TextRenderer.DrawText(g, sub, sFont, new Rectangle(Margin_, y, width, sSize.Height), Theme.Muted, wrap);
            y += sSize.Height + 32;

            // Feature rows: icon chip + text
            foreach (var (glyph, text) in new[]
            {
                ("\uE71D", "Open the applications you use for work"),
                // ("\uE8B7", "Find shared files and folders"),
            })
            {
                var chip = new Rectangle(Margin_, y, 36, 36);
                using (var chipPath = Rounded(chip, 12))
                using (var chipFill = new SolidBrush(Color.FromArgb(36, Theme.Primary)))
                    g.FillPath(chipFill, chipPath);
                TextRenderer.DrawText(g, glyph, IconFont, chip, Theme.Primary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, text, Theme.F(10.5f), new Rectangle(chip.Right + 14, y, width - 50, 36), Theme.Text,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
                y += 52;
            }
        }
    }

    /// <summary>Error message with a soft background and a left accent bar.</summary>
    sealed class Banner : Label
    {
        public Banner()
        {
            ForeColor = Theme.Danger; BackColor = Theme.DangerSoft; Font = Theme.F(9.5f);
            Padding = new Padding(16, 0, 12, 0); TextAlign = ContentAlignment.MiddleLeft; AutoSize = false;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var accent = new SolidBrush(Theme.Danger);
            e.Graphics.FillRectangle(accent, 0, 0, 4, Height);
        }
    }

    /// <summary>Rounded input with a leading icon, focus ring and error state.</summary>
    sealed class Field : Panel
    {
        readonly TextBox box; readonly Label icon; readonly Control? trailing;
        bool invalid;
        public bool Invalid { get => invalid; set { invalid = value; Invalidate(); } }

        public Field(TextBox tb, string glyph, Control? trailing = null)
        {
            box = tb; this.trailing = trailing;
            DoubleBuffered = true; ResizeRedraw = true; Height = 50; Dock = DockStyle.Fill; Margin = new Padding(0);
            Padding = new Padding(44, 0, 6, 0); BackColor = Theme.Surface; Cursor = Cursors.IBeam;
            tb.BorderStyle = BorderStyle.None; tb.BackColor = Theme.Background;
            icon = new Label { Text = glyph, Font = IconFont, ForeColor = Theme.Muted, BackColor = Theme.Background, AutoSize = true };
            Controls.Add(tb); Controls.Add(icon);
            if (trailing != null)
            {
                trailing.Dock = DockStyle.None;
                Controls.Add(trailing);
            }
            tb.Enter += (_, _) => Invalidate(); tb.Leave += (_, _) => Invalidate();
            Click += (_, _) => tb.Focus();
            icon.Click += (_, _) => tb.Focus();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (box is null || icon is null) return;
            int right = Padding.Right + (trailing?.Width ?? 0);
            icon.Location = new Point(14, (Height - icon.Height) / 2);
            box.SetBounds(Padding.Left, (Height - box.Height) / 2, Math.Max(10, Width - Padding.Left - right), box.Height);
            trailing?.SetBounds(Width - trailing.Width - 6, 6, trailing.Width, Height - 12);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var path = Rounded(new Rectangle(1, 1, Width - 3, Height - 3), 16);
            using var fill = new SolidBrush(Theme.Background);
            var strong = invalid || box.Focused;
            using var pen = new Pen(invalid ? Theme.Danger : box.Focused ? Theme.Primary : Line, strong ? 2 : 1);
            e.Graphics.FillPath(fill, path);
            e.Graphics.DrawPath(pen, path);
        }
    }

    /// <summary>Rounded primary button with hover, disabled and keyboard-focus states.</summary>
    sealed class RoundButton : Button
    {
        bool hover;
        public RoundButton() { Cursor = Cursors.Hand; }
        protected override void OnMouseEnter(EventArgs e) { hover = true; base.OnMouseEnter(e); Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; base.OnMouseLeave(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(Theme.Surface); g.SmoothingMode = SmoothingMode.AntiAlias;
            using var path = Rounded(new Rectangle(0, 0, Width - 1, Height - 1), 16);
            using var fill = new SolidBrush(!Enabled ? Theme.Muted : hover ? Theme.Dark : Theme.Primary);
            g.FillPath(fill, path);
            TextRenderer.DrawText(g, Text, Theme.F(11, FontStyle.Bold), ClientRectangle, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, new Rectangle(6, 6, Width - 12, Height - 12));
        }
    }
}