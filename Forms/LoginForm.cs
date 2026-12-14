using System.Drawing.Drawing2D;
using TsukidenFinancePortal.Controls;
using TsukidenFinancePortal.Services;
namespace TsukidenFinancePortal.Forms;

public class LoginForm : Form
{
    readonly TextBox user = new() { Font = Theme.F(11) };
    readonly TextBox pass = new() { Font = Theme.F(11), UseSystemPasswordChar = true };
    readonly Label error = new()
    {
        ForeColor = Theme.Danger,
        BackColor = Theme.DangerSoft,
        Font = Theme.F(9.5f),
        Dock = DockStyle.Fill,
        Height = 42,
        Padding = new Padding(12, 0, 12, 0),
        TextAlign = ContentAlignment.MiddleLeft,
        Visible = false,
        Margin = new Padding(0, 16, 0, 0)
    };
    readonly Label capsHint = new()
    {
        Text = "Caps Lock is on",
        ForeColor = Theme.Warning,
        Font = Theme.F(9),
        AutoSize = true,
        Visible = false,
        Margin = new Padding(2, 6, 0, 0)
    };
    readonly Button login = Theme.MakeButton("Sign in");

    public LoginForm(AuthService auth)
    {
        Text = "eFinance | Tsukiden Finance Portal"; Theme.ConfigurePortalWindow(this);
        BackColor = Theme.Surface; FormBorderStyle = FormBorderStyle.Sizable; MaximizeBox = true; Font = Theme.F(10);

        // ================= LEFT: brand panel (scales with window) =================
        var brand = new BrandPanel { Dock = DockStyle.Left, Width = 480, Padding = new Padding(56, 52, 48, 44) };
        var brandLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.Transparent };
        brandLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        brandLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        brandLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var top = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Dock = DockStyle.Fill, BackColor = Color.Transparent };
        top.Controls.Add(new Label { Text = "eFinance", Font = Theme.F(26, FontStyle.Bold), ForeColor = Theme.Dark, AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(0) });
        top.Controls.Add(new Label { Text = "TSUKIDEN FINANCE PORTAL", Font = Theme.F(9, FontStyle.Bold), ForeColor = Theme.Secondary, AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(2, 2, 0, 0) });

        var middle = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Anchor = AnchorStyles.Left, BackColor = Color.Transparent };
        middle.Controls.Add(new Panel { BackColor = Theme.Primary, Size = new Size(64, 5), Margin = new Padding(2, 0, 0, 22) });
        middle.Controls.Add(new Label
        {
            Text = "Your resource\nportal, all in\none place.",
            Font = Theme.F(30, FontStyle.Bold),
            ForeColor = Theme.Text,
            AutoSize = true,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 0, 0, 18)
        });
        middle.Controls.Add(new Label
        {
            Text = "Reach the applications and documents\nyou need for work.",
            Font = Theme.F(11),
            ForeColor = Theme.Muted,
            AutoSize = true,
            BackColor = Color.Transparent,
            Margin = new Padding(2, 0, 0, 0)
        });

        var footer = new Label { Text = "eFINANCE  ·  TSUKIDEN", Font = Theme.F(8.5f, FontStyle.Bold), ForeColor = Theme.Secondary, AutoSize = true, BackColor = Color.Transparent, Anchor = AnchorStyles.Left };
        brandLayout.Controls.Add(top, 0, 0); brandLayout.Controls.Add(middle, 0, 1); brandLayout.Controls.Add(footer, 0, 2);
        brand.Controls.Add(brandLayout);

        // ================= RIGHT: full-bleed form pane (no floating card) =================
        var pane = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Surface };

        var form = new TableLayoutPanel { Width = 400, AutoSize = true, ColumnCount = 1, BackColor = Theme.Surface };
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        void Add(Control c) { form.RowStyles.Add(new RowStyle(SizeType.AutoSize)); form.Controls.Add(c); }
        Label Caption(string t, int topGap) => new() { Text = t, AutoSize = true, ForeColor = Theme.Text, Font = Theme.F(9.5f, FontStyle.Bold), Margin = new Padding(2, topGap, 0, 7) };

        var toggle = new Label
        {
            Text = "Show",
            Width = 60,
            Dock = DockStyle.Right,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Theme.Primary,
            Font = Theme.F(9.5f, FontStyle.Bold),
            Cursor = Cursors.Hand,
            BackColor = Theme.Background
        };
        toggle.Click += (_, _) =>
        {
            pass.UseSystemPasswordChar = !pass.UseSystemPasswordChar;
            toggle.Text = pass.UseSystemPasswordChar ? "Show" : "Hide";
            pass.Focus();
        };
        pass.KeyUp += (_, _) => capsHint.Visible = IsKeyLocked(Keys.CapsLock);
        pass.Leave += (_, _) => capsHint.Visible = false;

        Add(new Label { Text = "Welcome back", Font = Theme.F(28, FontStyle.Bold), ForeColor = Theme.Text, AutoSize = true, Margin = new Padding(0, 0, 0, 6) });
        Add(new Label { Text = "Sign in with your eFinance account to continue.", Font = Theme.F(10.5f), ForeColor = Theme.Muted, AutoSize = true, Margin = new Padding(2, 0, 0, 34) });
        Add(Caption("Username", 0)); Add(new Field(user));
        Add(Caption("Password", 20)); Add(new Field(pass, toggle));
        Add(capsHint);
        Add(error);
        login.Dock = DockStyle.Fill; login.Height = 52; login.Margin = new Padding(0, 28, 0, 0);
        Add(login);
        pane.Controls.Add(form);

        void LayoutAll()
        {
            // brand takes ~42% of the window, but never too small or too big
            brand.Width = Math.Clamp((int)(ClientSize.Width * 0.42), 340, 620);
            // form fills the pane comfortably and sits slightly above true center
            form.Width = Math.Clamp(pane.ClientSize.Width - 120, 340, 440);
            var h = form.GetPreferredSize(new Size(form.Width, 0)).Height;
            form.Location = new Point(
                Math.Max(24, (pane.ClientSize.Width - form.Width) / 2),
                Math.Max(24, (int)((pane.ClientSize.Height - h) * 0.45)));
        }
        pane.Resize += (_, _) => LayoutAll();
        Resize += (_, _) => LayoutAll();

        Controls.Add(pane); Controls.Add(brand);
        LayoutAll();
        AcceptButton = login;
        Shown += (_, _) => { LayoutAll(); user.Focus(); };

        void ShowError(string? m) { error.Text = m ?? ""; error.Visible = !string.IsNullOrEmpty(m); }

        login.Click += async (_, _) =>
        {
            ShowError(null);
            if (string.IsNullOrWhiteSpace(user.Text) || string.IsNullOrEmpty(pass.Text)) { ShowError("Enter your username and password."); return; }
            login.Enabled = false; user.Enabled = pass.Enabled = false; login.Text = "Signing in…"; UseWaitCursor = true;
            try
            {
                var (ok, msg) = await auth.LoginAsync(user.Text.Trim(), pass.Text);
                if (ok) { DialogResult = DialogResult.OK; Close(); } else ShowError(msg);
            }
            catch (Exception ex)
            {
                // Technical details go to the debug log, not in front of a kiosk user.
                System.Diagnostics.Debug.WriteLine(ex);
                ShowError("Sign-in failed. Please check the connection and try again, or contact your administrator.");
            }
            finally
            {
                UseWaitCursor = false; user.Enabled = pass.Enabled = true;
                login.Enabled = true; login.Text = "Sign in"; pass.Clear(); pass.Focus();
            }
        };
    }

    /// <summary>Brand side: soft gradient with decorative circles.</summary>
    sealed class BrandPanel : Panel
    {
        public BrandPanel() { DoubleBuffered = true; BackColor = Theme.LightGreen; }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Width < 2 || Height < 2) return;
            var a = Theme.LightGreen;
            var b = Color.FromArgb(
                a.R + (Theme.Primary.R - a.R) / 6,
                a.G + (Theme.Primary.G - a.G) / 6,
                a.B + (Theme.Primary.B - a.B) / 6);
            using (var bg = new LinearGradientBrush(ClientRectangle, a, b, 60f)) g.FillRectangle(bg, ClientRectangle);
            using var c1 = new SolidBrush(Color.FromArgb(26, Theme.Primary));
            using var c2 = new SolidBrush(Color.FromArgb(18, Theme.Primary));
            g.FillEllipse(c1, Width - 220, -120, 380, 380);
            g.FillEllipse(c2, -140, Height - 260, 400, 400);
            g.FillEllipse(c1, Width - 120, Height - 140, 200, 200);
        }
    }

    /// <summary>Flat input with tinted fill; border highlights on focus. Optional trailing control.</summary>
    sealed class Field : Panel
    {
        readonly TextBox box; readonly Control? trailing;
        public Field(TextBox tb, Control? trailing = null)
        {
            box = tb; this.trailing = trailing;
            DoubleBuffered = true; Height = 52; Dock = DockStyle.Fill; Margin = new Padding(0);
            Padding = new Padding(14, 0, 4, 0); BackColor = Theme.Background; Cursor = Cursors.IBeam;
            tb.BorderStyle = BorderStyle.None; tb.BackColor = Theme.Background;
            Controls.Add(tb);
            if (trailing != null) Controls.Add(trailing);
            tb.Enter += (_, _) => Invalidate(); tb.Leave += (_, _) => Invalidate();
            Click += (_, _) => tb.Focus();
        }
        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int right = Padding.Right + (trailing?.Width ?? 0);
            box.SetBounds(Padding.Left, (Height - box.Height) / 2, Math.Max(10, Width - Padding.Left - right), box.Height);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            bool focused = box.Focused;
            using var pen = new Pen(focused ? Theme.Primary : Color.FromArgb(214, 220, 216), focused ? 2 : 1);
            var r = focused ? new Rectangle(1, 1, Width - 3, Height - 3) : new Rectangle(0, 0, Width - 1, Height - 1);
            e.Graphics.DrawRectangle(pen, r);
        }
    }
}