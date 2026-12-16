using System.Drawing.Drawing2D;
using Microsoft.Extensions.DependencyInjection;
using TsukidenFinancePortal.Controls;
using TsukidenFinancePortal.Models;
using TsukidenFinancePortal.Services;
namespace TsukidenFinancePortal.Forms;

public class AdminForm : Form
{
    static readonly Font IconFont = new("Segoe MDL2 Assets", 13f);
    static readonly Font BigIconFont = new("Segoe MDL2 Assets", 16f);

    readonly ResourceService res; readonly AuthService auth; readonly PortalOptions opt;
    readonly Panel content = new() { Dock = DockStyle.Fill, Padding = new Padding(24, 20, 24, 20), BackColor = Theme.Background };
    readonly Label pageTitle = new() { Text = "Overview", AutoSize = false, Font = Theme.F(18, FontStyle.Bold), ForeColor = Theme.Text, Location = new Point(24, 12), Size = new Size(420, 30) };
    readonly Label pageDescription = new() { Text = "Finance portal activity and resource totals.", AutoSize = false, Font = Theme.F(9.5f), ForeColor = Theme.Muted, Location = new Point(25, 43), Size = new Size(480, 24) };
    readonly Dictionary<string, AdminNavItem> nav = [];
    readonly Dictionary<string, (string Description, Func<Task> Show)> pages = [];
    readonly string fullName;
    int navId;   // bumps on every page change so late async results are ignored

    public AdminForm(IServiceProvider sp)
    {
        res = sp.GetRequiredService<ResourceService>(); auth = sp.GetRequiredService<AuthService>(); opt = sp.GetRequiredService<PortalOptions>();
        fullName = sp.GetRequiredService<Session>().Current?.FullName ?? "Administrator";
        Text = "eFinance | Tsukiden Administrator Portal"; Theme.ConfigurePortalWindow(this); BackColor = Theme.Background;

        pages["Overview"] = ("Finance portal activity and resource totals.", ShowOverview);
        pages["User Management"] = ("Manage employee and administrator access.", ShowUsers);
        pages["Resource Management"] = ("Organize the resources employees use.", ShowResources);

        // ================= SIDEBAR (white, so the logo blends in) =================
        var side = new Panel { Dock = DockStyle.Left, Width = 232, BackColor = Theme.Surface };
        var brand = new Panel { Dock = DockStyle.Top, Height = 112, BackColor = Theme.Surface };
        brand.Controls.Add(new PictureBox
        {
            Image = PortalBranding.Logo, SizeMode = PictureBoxSizeMode.Zoom,
            Location = new Point(20, 12), Size = new Size(190, 64)
        });
        brand.Controls.Add(new Label { Text = "ADMINISTRATION", Font = Theme.F(8, FontStyle.Bold), ForeColor = Theme.Secondary, AutoSize = true, Location = new Point(22, 84) });
        brand.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Theme.Border });

        var menu = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(0, 16, 0, 0), BackColor = Theme.Surface };
        menu.Controls.Add(new Label { Text = "MANAGE", Font = Theme.F(8, FontStyle.Bold), ForeColor = Theme.Muted, AutoSize = true, Margin = new Padding(22, 0, 0, 8) });
        var items = new (string key, string glyph)[] { ("Overview", "\uE80F"), ("User Management", "\uE716"), ("Resource Management", "\uE71D") };
        foreach (var (key, glyph) in items)
        {
            var item = new AdminNavItem { Caption = key, Glyph = glyph };
            item.Click += async (_, _) => await Navigate(key);
            nav[key] = item; menu.Controls.Add(item);
        }

        var footer = new Label
        {
            Text = "Tsukiden Finance Portal", Dock = DockStyle.Bottom, Height = 44, TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(22, 0, 0, 0), Font = Theme.F(8.5f), ForeColor = Theme.Muted, BackColor = Theme.Surface
        };
        side.Controls.Add(menu); side.Controls.Add(footer); side.Controls.Add(brand);
        side.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 1, BackColor = Theme.Border });

        // ================= HEADER (title left, user + sign out right) =================
        var shell = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
        var header = new Panel { Dock = DockStyle.Top, Height = 82, BackColor = Theme.Surface };

        var right = new Panel { Dock = DockStyle.Right, Width = 540, BackColor = Theme.Surface };
        var date = new Label
        {
            Text = DateTime.Now.ToString("ddd, d MMM yyyy"), AutoSize = false, Size = new Size(150, 24), Location = new Point(0, 29),
            TextAlign = ContentAlignment.MiddleRight, Font = Theme.F(9.5f), ForeColor = Theme.Muted, BackColor = Theme.Surface
        };
        var sep = new Panel { BackColor = Theme.Border, Size = new Size(1, 38), Location = new Point(166, 22) };
        var avatar = new Panel { Size = new Size(42, 42), Location = new Point(184, 20), BackColor = Theme.Surface };
        avatar.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var ring = new SolidBrush(Theme.LightGreen); e.Graphics.FillEllipse(ring, 0, 0, 40, 40);
            using var fill = new SolidBrush(Theme.Primary); e.Graphics.FillEllipse(fill, 3, 3, 34, 34);
            TextRenderer.DrawText(e.Graphics, Initials(fullName), Theme.F(10, FontStyle.Bold), new Rectangle(0, 0, 40, 40), Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        };
        var who = new Label { Text = fullName, Font = Theme.F(10, FontStyle.Bold), ForeColor = Theme.Text, AutoSize = false, AutoEllipsis = true, Size = new Size(150, 20), Location = new Point(234, 22), BackColor = Theme.Surface };
        var role = new Label { Text = "Administrator", Font = Theme.F(8.5f), ForeColor = Theme.Muted, AutoSize = false, Size = new Size(150, 18), Location = new Point(234, 42), BackColor = Theme.Surface };
        var logout = Theme.MakeButton("Sign out", false);
        logout.AutoSize = false; logout.Size = new Size(108, 38); logout.Location = new Point(540 - 24 - 108, 22); logout.Cursor = Cursors.Hand;
        logout.Click += (_, _) => { auth.Logout(); Close(); };
        right.Controls.AddRange([date, sep, avatar, who, role, logout]);

        header.Controls.Add(right); header.Controls.AddRange([pageTitle, pageDescription]);
        var accent = new Panel { Dock = DockStyle.Top, Height = 3, BackColor = Theme.Primary };
        var divider = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Theme.Border };
        shell.Controls.Add(content); shell.Controls.Add(divider); shell.Controls.Add(header); shell.Controls.Add(accent);

        Controls.Add(shell); Controls.Add(side);
        Shown += async (_, _) => await Navigate("Overview");
    }

    // ---------- navigation ----------
    async Task Navigate(string key)
    {
        var (desc, show) = pages[key];
        navId++;
        pageTitle.Text = key; pageDescription.Text = desc;
        foreach (var (k, n) in nav) { n.Active = k == key; n.Invalidate(); }
        ClearContent();
        await Safe(show);
    }

    /// <summary>Removes AND disposes the old page (Controls.Clear alone leaks grids and timers).</summary>
    void ClearContent()
    {
        foreach (var c in content.Controls.Cast<Control>().ToList()) { content.Controls.Remove(c); c.Dispose(); }
    }

    async Task Safe(Func<Task> work)
    {
        try { await work(); }
        catch (ObjectDisposedException) { }   // page was closed while loading
        catch (Exception ex) { Dialogs.Error(this, ex.Message); }
    }

    // ---------- shared building blocks ----------
    static DataGridView Grid()
    {
        var g = new DataGridView(); Theme.StyleGrid(g);
        g.SelectionMode = DataGridViewSelectionMode.FullRowSelect; g.MultiSelect = false; g.ReadOnly = true;
        return g;
    }

    /// <summary>Filters on the left, actions on the right.</summary>
    static Control Toolbar(Control[] left, Control[] right)
    {
        var bar = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = Theme.Background, Padding = new Padding(0, 0, 0, Theme.S3) };
        var l = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, BackColor = Theme.Background };
        var r = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Theme.Background };
        void Prep(Control x, Padding gap) { if (x is TextBox or ComboBox) Theme.StyleInput(x); if (x is not Label) x.Margin = gap; }
        foreach (var x in left) { Prep(x, new Padding(0, 0, Theme.S2, 0)); l.Controls.Add(x); }
        foreach (var x in right.Reverse()) { Prep(x, new Padding(Theme.S2, 0, 0, 0)); r.Controls.Add(x); }   // RightToLeft: first added = far right
        bar.Controls.Add(l); bar.Controls.Add(r);
        return bar;
    }

    Label CountLabel() => new() { AutoSize = true, ForeColor = Theme.Muted, Font = Theme.F(9.5f), Margin = new Padding(8, 12, 0, 0) };

    /// <summary>Waits until the user stops typing so we don't query on every keystroke.</summary>
    void OnTypingStopped(TextBox box, Func<Task> action)
    {
        var t = new System.Windows.Forms.Timer { Interval = 250 };
        t.Tick += async (_, _) => { t.Stop(); await Safe(action); };
        box.TextChanged += (_, _) => { t.Stop(); t.Start(); };
        box.Disposed += (_, _) => t.Dispose();
    }

    static string Initials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch { 0 => "?", 1 => parts[0][..1].ToUpper(), _ => $"{parts[0][0]}{parts[^1][0]}".ToUpper() };
    }

    static GraphicsPath Rounded(Rectangle r, int radius)
    {
        int d = radius * 2; var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure(); return p;
    }

    // ---------- overview ----------
    async Task ShowOverview()
    {
        var id = navId;
        var all = await res.GetAsync(null, activeOnly: false); var users = await auth.ListUsersAsync();
        if (id != navId) return;

        // --- welcome banner ---
        var first = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "Administrator";
        var bannerWrap = new Panel { Dock = DockStyle.Top, Height = 128, BackColor = Theme.Background, Padding = new Padding(0, 0, 0, 16) };
        var banner = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
        banner.Paint += (_, e) =>
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, banner.Width - 1, banner.Height - 1);
            using var path = Rounded(rect, 16);
            using var grad = new LinearGradientBrush(rect, Theme.Dark, Theme.Primary, 0f);
            g.FillPath(grad, path);
            g.SetClip(path);
            using var c1 = new SolidBrush(Color.FromArgb(28, Color.White)); using var c2 = new SolidBrush(Color.FromArgb(18, Color.White));
            g.FillEllipse(c1, rect.Right - 170, -60, 220, 220);
            g.FillEllipse(c2, rect.Right - 280, 40, 170, 170);
            g.ResetClip();
        };
        banner.Controls.Add(new Label { Text = $"Welcome back, {first}", Font = Theme.F(18, FontStyle.Bold), ForeColor = Color.White, AutoSize = true, BackColor = Color.Transparent, Location = new Point(26, 24) });
        banner.Controls.Add(new Label
        {
            Text = $"{users.Count(u => u.IsActive)} active users  \u2022  {all.Count(a => a.IsActive)} visible resources  \u2022  {all.Count} total resources",
            Font = Theme.F(10), ForeColor = Theme.LightGreen, AutoSize = true, BackColor = Color.Transparent, Location = new Point(28, 66)
        });
        bannerWrap.Controls.Add(banner);

        // --- stat cards ---
        var cards = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = true, BackColor = Theme.Background, Padding = new Padding(0, 0, 0, 4) };
        void AddStat(string glyph, string value, string caption, string target)
        {
            var card = new RoundedPanel { Size = new Size(212, 120), Margin = new Padding(0, 0, Theme.S3, Theme.S3), Radius = 14, Cursor = Cursors.Hand };
            var icon = new Panel { Size = new Size(44, 44), Location = new Point(16, 16), BackColor = Color.Transparent };
            icon.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var b = new SolidBrush(Theme.LightGreen); e.Graphics.FillEllipse(b, 0, 0, 42, 42);
                TextRenderer.DrawText(e.Graphics, glyph, BigIconFont, new Rectangle(0, 0, 42, 42), Theme.Primary, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };
            var parts = new Control[]
            {
                icon,
                new Label { Text = value, Font = Theme.F(26, FontStyle.Bold), ForeColor = Theme.Dark, AutoSize = true, BackColor = Color.Transparent, Location = new Point(70, 12) },
                new Label { Text = caption, Font = Theme.F(9.5f), ForeColor = Theme.Muted, AutoSize = false, Size = new Size(180, 36), BackColor = Color.Transparent, Location = new Point(18, 70) }
            };
            foreach (var p in parts) { p.Cursor = Cursors.Hand; p.Click += async (_, _) => await Navigate(target); card.Controls.Add(p); }
            card.Click += async (_, _) => await Navigate(target);
            cards.Controls.Add(card);
        }
        AddStat("\uE716", users.Count.ToString(), $"Employees and admins ({users.Count(u => u.IsActive)} active)", "User Management");
        AddStat("\uE774", all.Count(a => a.ResourceType == "Link").ToString(), "Web applications", "Resource Management");
        AddStat("\uE7F4", all.Count(a => a.ResourceType == "DesktopApp").ToString(), "Desktop applications", "Resource Management");
        AddStat("\uE8B7", all.Count(a => a.ResourceType == "Folder").ToString(), "Shared folders", "Resource Management");
        AddStat("\uE8A5", all.Count(a => a.ResourceType == "File").ToString(), "Documents", "Resource Management");

        // --- quick actions ---
        var addUser = Theme.MakeButton("+ Add user"); var addRes = Theme.MakeButton("+ Add resource", false);
        addUser.Margin = new Padding(0, 0, Theme.S2, 0); addRes.Margin = new Padding(0);
        addUser.Click += async (_, _) => { if (await EditUserAsync(0)) await Navigate("Overview"); };
        addRes.Click += async (_, _) => { if (OpenResourceEditor(new AppResource())) await Navigate("Overview"); };
        var actions = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = Theme.Background };
        actions.Controls.AddRange([addUser, addRes]);
        var heading = new Label { Text = "Quick actions", Dock = DockStyle.Top, Height = 38, Font = Theme.F(11, FontStyle.Bold), ForeColor = Theme.Text, TextAlign = ContentAlignment.BottomLeft };
        var statsHeading = new Label { Text = "At a glance", Dock = DockStyle.Top, Height = 34, Font = Theme.F(11, FontStyle.Bold), ForeColor = Theme.Text, TextAlign = ContentAlignment.BottomLeft };

        // Dock.Top: last added sits on top, so add bottom-to-top
        content.Controls.Add(actions); content.Controls.Add(heading); content.Controls.Add(cards); content.Controls.Add(statsHeading); content.Controls.Add(bannerWrap);
    }

    // ---------- users ----------
    async Task<bool> EditUserAsync(int id)
    {
        var u = id == 0 ? new User() : (await auth.ListUsersAsync()).First(x => x.UserId == id);
        var v = FieldsDialog.Show("User",
            [("Username", u.Username), ("Full name", u.FullName), ("Role", id == 0 ? "Employee" : u.Role), (id == 0 ? "Password" : "New password (blank = keep)", "")],
            new Dictionary<string, string[]> { ["Role"] = ["Employee", "Administrator"] });
        if (v == null) return false;
        if (await auth.SaveUserAsync(id, v[0], v[1], v[2], v[3]) is { } err) { Dialogs.Warn(this, err, "Could not save user"); return false; }
        return true;
    }

    async Task ShowUsers()
    {
        var g = Grid(); var q = new TextBox { Width = 240, PlaceholderText = "Search users..." }; var count = CountLabel();
        var add = Theme.MakeButton("+ Add user"); var edit = Theme.MakeButton("Edit / Reset password", false); var tog = Theme.MakeButton("Activate / Deactivate", false);
        int version = 0;
        async Task Reload()
        {
            var v = ++version;
            var u = await auth.ListUsersAsync(q.Text);
            if (v != version || g.IsDisposed) return;
            g.DataSource = u.Select(x => new { x.UserId, x.Username, x.FullName, x.Role, x.IsActive, Created = x.CreatedAt.ToLocalTime() }).ToList(); // never exposes Password
            if (g.Columns["UserId"] is { } c0) c0.Visible = false;
            if (g.Columns["FullName"] is { } c1) c1.HeaderText = "Full name";
            if (g.Columns["IsActive"] is { } c2) c2.HeaderText = "Active";
            if (g.Columns["Created"] is { } c3) c3.DefaultCellStyle.Format = "dd MMM yyyy";
            count.Text = $"{u.Count} user(s)";
        }
        int? Sel() => g.CurrentRow?.Cells["UserId"].Value as int?;
        async Task EditSelected() { if (Sel() is int id && await EditUserAsync(id)) await Reload(); }

        add.Click += async (_, _) => { if (await EditUserAsync(0)) await Reload(); };
        edit.Click += async (_, _) => await EditSelected();
        g.CellDoubleClick += async (_, e) => { if (e.RowIndex >= 0) await EditSelected(); };
        tog.Click += async (_, _) => { if (Sel() is int id) { var cur = (bool)g.CurrentRow!.Cells["IsActive"].Value; await auth.SetActiveAsync(id, !cur); await Reload(); } };
        OnTypingStopped(q, Reload);
        content.Controls.Add(g); content.Controls.Add(Toolbar([q, count], [add, edit, tog])); await Reload();
    }

    // ---------- resources ----------
    bool OpenResourceEditor(AppResource a)
    {
        using var d = new ResourceEditor(res, opt, a);
        return d.ShowDialog(this) == DialogResult.OK;
    }

    async Task ShowResources()
    {
        var g = Grid();
        var q = new TextBox { Width = 240, PlaceholderText = "Search resources..." };
        var type = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
        type.Items.Add("All types"); type.Items.AddRange(ResourceService.Types); type.SelectedIndex = 0;
        var add = Theme.MakeButton("+ Add"); var edit = Theme.MakeButton("Edit", false); var tog = Theme.MakeButton("Show / Hide", false); var del = Theme.MakeButton("Delete", false, danger: true);
        var count = CountLabel();
        List<AppResource> data = [];
        int version = 0;

        async Task Reload()
        {
            var v = ++version;
            var result = await res.GetAsync(type.SelectedIndex > 0 ? type.Text : null, q.Text, activeOnly: false);
            if (v != version || g.IsDisposed) return;
            data = result;
            g.DataSource = data.Select(a => new { a.AppId, a.Name, Type = a.ResourceType, a.Category, Location = a.Path, Visible = a.IsActive ? "Yes" : "No", Order = a.DisplayOrder }).ToList();
            if (g.Columns["AppId"] is { } id) id.Visible = false;
            count.Text = $"{data.Count} resource(s)";
        }
        AppResource? Sel() => g.CurrentRow == null ? null : data.FirstOrDefault(a => a.AppId == (int)g.CurrentRow.Cells["AppId"].Value);
        async Task Run(Func<Task> work)
        {
            try { await work(); await Reload(); }
            catch (Exception ex) { Dialogs.Error(this, ex.Message); }
        }
        Task Open(AppResource a) => Run(() => { OpenResourceEditor(a); return Task.CompletedTask; });

        add.Click += async (_, _) => await Open(new AppResource());
        edit.Click += async (_, _) => { if (Sel() is { } a) await Open(a); };
        g.CellDoubleClick += async (_, e) => { if (e.RowIndex >= 0 && Sel() is { } a) await Open(a); };
        tog.Click += async (_, _) => { if (Sel() is { } a) await Run(async () => { a.IsActive = !a.IsActive; if (await res.SaveAsync(a) is { } err) Dialogs.Warn(this, err, "Could not update"); }); };
        del.Click += async (_, _) =>
        {
            if (Sel() is { } a && Dialogs.Confirm(this, $"Delete '{a.Name}' from the portal? This cannot be undone.", "Delete resource", "Delete", danger: true))
                await Run(() => res.DeleteAsync(a.AppId));
        };
        OnTypingStopped(q, Reload);
        type.SelectedIndexChanged += async (_, _) => await Safe(Reload);
        content.Controls.Add(g); content.Controls.Add(Toolbar([q, type, count], [add, edit, tog, del])); await Reload();
    }

    /// <summary>Sidebar row: icon + label, accent bar and bold text when active.</summary>
    sealed class AdminNavItem : Button
    {
        bool hover;
        public string Glyph { get; init; } = "";
        public string Caption { get; init; } = "";
        public bool Active { get; set; }

        public AdminNavItem()
        {
            FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0;
            Size = new Size(231, 52); Margin = new Padding(0); Cursor = Cursors.Hand;
            SetStyle(ControlStyles.Selectable, false);
            MouseEnter += (_, _) => { hover = true; Invalidate(); };
            MouseLeave += (_, _) => { hover = false; Invalidate(); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Active ? Theme.LightGreen : hover ? Theme.SoftGreen : Theme.Surface);
            if (Active) { using var bar = new SolidBrush(Theme.Primary); e.Graphics.FillRectangle(bar, 0, 0, 4, Height); }
            var fore = Active ? Theme.Dark : Theme.Text;
            TextRenderer.DrawText(e.Graphics, Glyph, IconFont, new Rectangle(20, 0, 30, Height), Active ? Theme.Primary : fore, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            TextRenderer.DrawText(e.Graphics, Caption, Theme.F(10.5f, Active ? FontStyle.Bold : FontStyle.Regular), new Rectangle(56, 0, Width - 60, Height), fore, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }
    }
}

public static class FieldsDialog
{
    /// <param name="choices">Optional: field label -> allowed values, shown as a drop-down instead of free text.</param>
    public static string[]? Show(string title, (string label, string value)[] fields, Dictionary<string, string[]>? choices = null)
    {
        using var f = new Form
        {
            Text = title, StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false,
            ShowInTaskbar = false, Font = Theme.F(10), BackColor = Theme.Surface, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, AutoScaleMode = AutoScaleMode.Dpi
        };
        var layout = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Padding = new Padding(Theme.S5), Dock = DockStyle.Fill };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 420));
        var boxes = new List<Control>();
        foreach (var (l, v) in fields)
        {
            layout.Controls.Add(Theme.FieldLabel(l));
            if (choices != null && choices.TryGetValue(l, out var options))
            {
                var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, Theme.S2) };
                cb.Items.AddRange(options); Theme.StyleInput(cb);
                cb.SelectedIndex = Math.Max(0, Array.FindIndex(options, o => o.Equals(v, StringComparison.OrdinalIgnoreCase)));
                layout.Controls.Add(cb); boxes.Add(cb);
                continue;
            }
            var t = Theme.StyleInput(new TextBox { Text = v, Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, Theme.S2) });
            if (l.Contains("password", StringComparison.OrdinalIgnoreCase)) t.UseSystemPasswordChar = true;
            layout.Controls.Add(t); boxes.Add(t);
        }
        var ok = Theme.MakeButton("Save"); ok.DialogResult = DialogResult.OK; ok.Margin = new Padding(Theme.S2, 0, 0, 0);
        var cancel = Theme.MakeButton("Cancel", false); cancel.DialogResult = DialogResult.Cancel; cancel.Margin = new Padding(0);
        var row = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill, AutoSize = true, Margin = new Padding(0, Theme.S4, 0, 0) };
        row.Controls.Add(cancel); row.Controls.Add(ok);
        layout.Controls.Add(row);
        f.Controls.Add(layout); f.AcceptButton = ok; f.CancelButton = cancel;
        return f.ShowDialog() == DialogResult.OK ? boxes.Select(b => b.Text).ToArray() : null;
    }
}