using System.Drawing.Drawing2D;
using Microsoft.Extensions.DependencyInjection;
using TsukidenFinancePortal.Controls;
using TsukidenFinancePortal.Models;
using TsukidenFinancePortal.Services;
namespace TsukidenFinancePortal.Forms;

public class EmployeeForm : Form
{
    static readonly Color Line = Color.FromArgb(226, 230, 228);
    static readonly Font IconFont = new("Segoe MDL2 Assets", 12f);

    readonly ResourceService res; readonly AuthService auth; readonly Session session;
    readonly ResourceBrowser browser = new() { Dock = DockStyle.Fill };
    readonly TextBox search = new()
    {
        Font = Theme.F(10.5f), PlaceholderText = "Search apps and files (Ctrl+F)",
        BorderStyle = BorderStyle.None, Dock = DockStyle.Fill, BackColor = Theme.Surface
    };
    readonly Button clearSearch = new()
    {
        Text = "\uE711", Font = new Font("Segoe MDL2 Assets", 9f), FlatStyle = FlatStyle.Flat,
        Size = new Size(30, 30), ForeColor = Theme.Muted, BackColor = Theme.Surface,
        Cursor = Cursors.Hand, Visible = false, AccessibleName = "Clear search"
    };
    readonly Label noResults = new() { Dock = DockStyle.Fill, Visible = false, TextAlign = ContentAlignment.MiddleCenter, Font = Theme.F(11), ForeColor = Theme.Muted };
    readonly Dictionary<string, NavItem> nav = [];
    readonly Button cardsView = MakeSegment("Cards");
    readonly Button tableView = MakeSegment("Table");
    readonly System.Windows.Forms.Timer debounce = new() { Interval = 250 };
    readonly LoadingOverlay loading = new() { Dock = DockStyle.Fill, Visible = false };
    readonly DoubleClickTracker clicks = new();
    string current = "Apps"; string viewMode = "Card";
    int loadId, loadingOperations, openedDouble;
    readonly Label pageTitle = new() { AutoSize = false, Height = 36, Font = Theme.F(19, FontStyle.Bold), ForeColor = Theme.Text, Dock = DockStyle.Top };
    readonly Label pageHint = new() { AutoSize = false, Height = 24, Font = Theme.F(9.5f), ForeColor = Theme.Muted, Dock = DockStyle.Top };

    public EmployeeForm(IServiceProvider sp)
    {
        res = sp.GetRequiredService<ResourceService>(); auth = sp.GetRequiredService<AuthService>(); session = sp.GetRequiredService<Session>();
        Text = "eFinance | Tsukiden Employee Portal"; Theme.ConfigurePortalWindow(this); BackColor = Theme.Background;
        MinimumSize = new Size(1040, 640);
        var fullName = session.Current!.FullName;

        // ================= SIDEBAR =================
        // White sidebar, so the logo's white background blends in
        var brand = new Panel { Dock = DockStyle.Left, Width = 226, BackColor = Theme.Surface };

        var logoBlock = new Panel { Dock = DockStyle.Top, Height = 104, BackColor = Theme.Surface, Padding = new Padding(20, 18, 20, 14) };
        logoBlock.Controls.Add(new PictureBox { Image = PortalBranding.Logo, SizeMode = PictureBoxSizeMode.Zoom, Dock = DockStyle.Fill });
        logoBlock.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Line });

        var navFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Theme.Surface, Padding = new Padding(13, 18, 0, 0) };
        navFlow.Controls.Add(new Label { Text = "BROWSE", Font = Theme.F(8, FontStyle.Bold), ForeColor = Theme.Muted, AutoSize = true, Margin = new Padding(4, 0, 0, 8) });
        foreach (var (key, label, glyph) in new[] { ("Apps", "Applications", "\uE71D"), ("Files", "Files", "\uE8B7") })
        {
            var item = new NavItem { Caption = label, Glyph = glyph };
            item.Click += async (_, _) => { current = key; search.Clear(); debounce.Stop(); await LoadAsync(); };
            nav[key] = item; navFlow.Controls.Add(item);
        }

        var footer = new Label { Text = "Tsukiden Finance Portal", Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(18, 0, 0, 0), TextAlign = ContentAlignment.MiddleLeft, Font = Theme.F(8.5f), ForeColor = Theme.Muted, BackColor = Theme.Surface };
        var edge = new Panel { Dock = DockStyle.Right, Width = 1, BackColor = Line };
        brand.Controls.AddRange([navFlow, footer, logoBlock, edge]);

        // ================= TOP BAR =================
        var topBar = new Panel { Dock = DockStyle.Top, Height = 66, BackColor = Theme.Surface };
        var first = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? fullName;
        var hour = DateTime.Now.Hour;
        var greeting = hour < 12 ? "Good morning" : hour < 18 ? "Good afternoon" : "Good evening";
        topBar.Controls.Add(new Label { Text = $"{greeting}, {first}", Font = Theme.F(12, FontStyle.Bold), ForeColor = Theme.Text, AutoSize = true, BackColor = Theme.Surface, Location = new Point(26, 11) });
        topBar.Controls.Add(new Label { Text = DateTime.Now.ToString("dddd, d MMMM yyyy"), Font = Theme.F(9), ForeColor = Theme.Muted, AutoSize = true, BackColor = Theme.Surface, Location = new Point(27, 36) });

        var userHost = new Panel { Dock = DockStyle.Right, Width = 364, BackColor = Theme.Surface };
        var avatar = new Panel { Size = new Size(42, 42), Location = new Point(16, 12), BackColor = Theme.Surface };
        avatar.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var ring = new SolidBrush(Theme.LightGreen); e.Graphics.FillEllipse(ring, 0, 0, 40, 40);
            using var fill = new SolidBrush(Theme.Primary); e.Graphics.FillEllipse(fill, 3, 3, 34, 34);
            TextRenderer.DrawText(e.Graphics, Initials(fullName), Theme.F(10, FontStyle.Bold), new Rectangle(0, 0, 40, 40), Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        };
        var who = new Label { Text = fullName, Font = Theme.F(10, FontStyle.Bold), ForeColor = Theme.Text, AutoEllipsis = true, Size = new Size(150, 20), Location = new Point(66, 13), BackColor = Theme.Surface };
        var dept = new Label { Text = "Finance Department", Font = Theme.F(8.5f), ForeColor = Theme.Muted, Size = new Size(150, 18), Location = new Point(66, 34), BackColor = Theme.Surface };
        var logout = Theme.MakeButton("Sign out", false);
        logout.AutoSize = false; logout.Size = new Size(108, 38); logout.Location = new Point(232, 14); logout.Cursor = Cursors.Hand;
        logout.Click += (_, _) => { auth.Logout(); Close(); };
        userHost.Controls.AddRange([avatar, who, dept, logout]);
        topBar.Controls.Add(userHost);

        // ================= PAGE HEADER =================
        var pageHeader = new Panel { Dock = DockStyle.Top, Height = 76, BackColor = Theme.Background };
        var titleBlock = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background, Padding = new Padding(0, 4, 0, 0) };
        titleBlock.Controls.Add(pageHint); titleBlock.Controls.Add(pageTitle);

        var headerActions = new FlowLayoutPanel
        {
            Dock = DockStyle.Right, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Theme.Background, Padding = new Padding(0, 4, 0, 0)
        };

        var segment = new TableLayoutPanel { Size = new Size(168, 42), ColumnCount = 2, RowCount = 1, Padding = new Padding(3), BackColor = Theme.Surface, Margin = new Padding(0) };
        segment.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); segment.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        segment.Controls.Add(cardsView, 0, 0); segment.Controls.Add(tableView, 1, 0);
        segment.Paint += (_, e) => { using var pen = new Pen(Line); e.Graphics.DrawRectangle(pen, 0, 0, segment.Width - 1, segment.Height - 1); };
        cardsView.Click += async (_, _) => { viewMode = "Card"; await LoadAsync(); };
        tableView.Click += async (_, _) => { viewMode = "Table"; await LoadAsync(); };

        // Rounded search box with clear (X) button
        var searchBox = new Panel { Width = 320, Height = 42, BackColor = Theme.Background, Padding = new Padding(40, 11, 44, 0), Margin = new Padding(0, 0, 12, 0), Cursor = Cursors.IBeam };
        var searchIcon = new Label { Text = "\uE721", Font = IconFont, ForeColor = Theme.Muted, BackColor = Theme.Surface, AutoSize = true, Location = new Point(14, 13) };
        clearSearch.FlatAppearance.BorderSize = 0;
        clearSearch.FlatAppearance.MouseOverBackColor = Theme.SoftGreen;
        clearSearch.Location = new Point(282, 6);
        clearSearch.Click += async (_, _) => await ClearSearchAsync();
        var tips = new ToolTip();
        tips.SetToolTip(clearSearch, "Clear search (Esc)");
        searchBox.Controls.AddRange([search, searchIcon, clearSearch]);
        searchBox.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var path = Rounded(new Rectangle(1, 1, searchBox.Width - 3, searchBox.Height - 3), 16);
            using var fill = new SolidBrush(Theme.Surface);
            using var pen = new Pen(search.Focused ? Theme.Primary : Line, search.Focused ? 2 : 1);
            e.Graphics.FillPath(fill, path);
            e.Graphics.DrawPath(pen, path);
        };
        searchBox.Click += (_, _) => search.Focus();
        searchIcon.Click += (_, _) => search.Focus();
        search.Enter += (_, _) => searchBox.Invalidate();
        search.Leave += (_, _) => searchBox.Invalidate();

        debounce.Tick += async (_, _) => { debounce.Stop(); await LoadAsync(); };
        search.TextChanged += (_, _) => { clearSearch.Visible = search.TextLength > 0; debounce.Stop(); debounce.Start(); };

        headerActions.Controls.Add(segment);
        headerActions.Controls.Add(searchBox);
        pageHeader.Controls.Add(titleBlock);
        pageHeader.Controls.Add(headerActions);

        // ================= WORKSPACE =================
        var workspace = new Panel { Dock = DockStyle.Fill, Padding = new Padding(26, 20, 26, 18), BackColor = Theme.Background };
        var resourceHost = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
        resourceHost.Controls.AddRange([browser, noResults, loading]);
        var spacer = new Panel { Dock = DockStyle.Top, Height = 14, BackColor = Theme.Background };
        workspace.Controls.AddRange([resourceHost, spacer, pageHeader]);

        var main = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
        var divider = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Line };
        main.Controls.AddRange([workspace, divider, topBar]);
        Controls.Add(main);
        Controls.Add(brand);

        // ================= EVENTS =================
        Application.AddMessageFilter(clicks);
        FormClosed += (_, _) => { Application.RemoveMessageFilter(clicks); debounce.Dispose(); tips.Dispose(); };
        browser.OpenRequested += async r => await OpenOnDoubleClickAsync(r);
        browser.SizeOf = r => r.ResourceType == "File" && File.Exists(r.Path) ? $"{new FileInfo(r.Path).Length / 1024.0:N0} KB" : "";
        Shown += async (_, _) => await LoadAsync();
    }

    async Task LoadAsync()
    {
        var id = ++loadId;
        BeginLoading();
        try
        {
            foreach (var (k, n) in nav) { n.Active = k == current; n.Invalidate(); }
            SetSegment(cardsView, viewMode == "Card");
            SetSegment(tableView, viewMode == "Table");
            pageTitle.Text = current == "Files" ? "Files & Folders" : "Applications";

            var all = await res.GetAsync(null, search.Text);
            if (id != loadId) return; // a newer search or click replaced this one

            var items = current == "Files"
                ? all.Where(a => a.ResourceType is "File" or "Folder").ToList()
                : all.Where(a => a.ResourceType is "Link" or "DesktopApp").ToList();
            var noun = current == "Files" ? "item" : "app";
            var searching = !string.IsNullOrWhiteSpace(search.Text);
            pageHint.Text = searching
                ? $"{items.Count} result{(items.Count == 1 ? "" : "s")} for “{search.Text.Trim()}”"
                : $"{items.Count} {noun}{(items.Count == 1 ? "" : "s")} available · Double-click to open";

            browser.Visible = items.Count > 0;
            noResults.Visible = items.Count == 0;
            noResults.Text = searching ? "No matches. Press Esc to clear the search." : "Nothing here yet.";
            browser.Render(items, viewMode == "Table" ? ResourceViewPreset.Table : ResourceViewPreset.Cards);
        }
        finally
        {
            EndLoading();
        }
    }

    // Opens only on a double-click (or the keyboard), even if the browser reports a single click.
    async Task OpenOnDoubleClickAsync(AppResource resource)
    {
        if (!clicks.FromKeyboard)
        {
            if (!clicks.LastWasDouble)
            {
                var before = clicks.Doubles;
                await Task.Delay(SystemInformation.DoubleClickTime);
                if (clicks.Doubles == before) return; // single click only
            }
            if (clicks.Doubles == openedDouble) return; // already opened
            openedDouble = clicks.Doubles;
        }
        await OpenResourceAsync(resource);
    }

    async Task OpenResourceAsync(AppResource resource)
    {
        BeginLoading();
        try
        {
            var err = await Task.Run(() => res.Launch(resource));
            if (err is not null)
                MessageBox.Show(err, "Cannot open", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            EndLoading();
        }
    }

    async Task ClearSearchAsync()
    {
        search.Clear();
        debounce.Stop(); // reload now
        search.Focus();
        await LoadAsync();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.F)) { search.Focus(); search.SelectAll(); return true; }
        if (keyData == Keys.Escape && search.TextLength > 0) { _ = ClearSearchAsync(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    void BeginLoading()
    {
        loadingOperations++;
        loading.Visible = true;
        loading.BringToFront();
    }

    void EndLoading()
    {
        if (loadingOperations > 0) loadingOperations--;
        loading.Visible = loadingOperations > 0;
    }

    // ---------- helpers ----------
    static string Initials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch { 0 => "?", 1 => parts[0][..1].ToUpper(), _ => $"{parts[0][0]}{parts[^1][0]}".ToUpper() };
    }

    static GraphicsPath Rounded(Rectangle r, int d)
    {
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90); path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    static Button MakeSegment(string text)
    {
        var b = new Button { Text = text, Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat, Font = Theme.F(9.5f), Cursor = Cursors.Hand, Margin = new Padding(0) };
        b.FlatAppearance.BorderSize = 0;
        return b;
    }

    static void SetSegment(Button b, bool active)
    {
        b.BackColor = active ? Theme.Primary : Theme.Surface;
        b.ForeColor = active ? Color.White : Theme.Text;
        b.FlatAppearance.MouseOverBackColor = active ? Theme.Primary : Theme.SoftGreen;
    }

    /// <summary>Watches mouse and key input to tell single clicks from double-clicks.</summary>
    sealed class DoubleClickTracker : IMessageFilter
    {
        long lastTime; IntPtr lastHandle; Point lastPoint;
        public int Doubles { get; private set; }
        public bool LastWasDouble { get; private set; }
        public bool FromKeyboard { get; private set; }

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg == 0x100) FromKeyboard = (Keys)(int)m.WParam is Keys.Enter or Keys.Space; // WM_KEYDOWN
            if (m.Msg is 0x201 or 0x203) // left button down / double-click
            {
                FromKeyboard = false;
                var now = Environment.TickCount64;
                var point = Cursor.Position;
                var size = SystemInformation.DoubleClickSize;
                LastWasDouble = m.HWnd == lastHandle && now - lastTime <= SystemInformation.DoubleClickTime
                    && Math.Abs(point.X - lastPoint.X) <= size.Width && Math.Abs(point.Y - lastPoint.Y) <= size.Height;
                if (LastWasDouble) Doubles++;
                lastTime = LastWasDouble ? 0 : now; lastHandle = m.HWnd; lastPoint = point;
            }
            return false; // never block the message
        }
    }

    sealed class LoadingOverlay : Panel
    {
        readonly System.Windows.Forms.Timer animation = new() { Interval = 30 };
        int angle;

        public LoadingOverlay()
        {
            BackColor = Theme.Background;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            animation.Tick += (_, _) => { angle = (angle + 8) % 360; Invalidate(); };
            VisibleChanged += (_, _) => { if (Visible) animation.Start(); else animation.Stop(); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var ring = new Rectangle((Width - 38) / 2, (Height - 38) / 2 - 18, 38, 38);
            using (var track = new Pen(Theme.SoftGreen, 4)) e.Graphics.DrawEllipse(track, ring);
            using (var arc = new Pen(Theme.Primary, 4) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                e.Graphics.DrawArc(arc, ring, angle, 105);
            TextRenderer.DrawText(e.Graphics, "Loading...", Theme.F(10), new Rectangle(0, ring.Bottom + 10, Width, 24),
                Theme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) animation.Dispose();
            base.Dispose(disposing);
        }
    }

    /// <summary>Sidebar navigation row.</summary>
    sealed class NavItem : Button
    {
        bool hover;
        public string Glyph { get; init; } = "";
        public string Caption { get; init; } = "";
        public bool Active { get; set; }

        public NavItem()
        {
            FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0;
            Size = new Size(198, 46); Margin = new Padding(0, 0, 0, 4); Cursor = Cursors.Hand;
            SetStyle(ControlStyles.Selectable, false);
            MouseEnter += (_, _) => { hover = true; Invalidate(); };
            MouseLeave += (_, _) => { hover = false; Invalidate(); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(Theme.Surface); g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Active || hover)
            {
                using var path = Rounded(new Rectangle(0, 0, Width - 1, Height - 1), 20);
                using var fill = new SolidBrush(Active ? Theme.Primary : Theme.SoftGreen);
                g.FillPath(fill, path);
            }
            var fore = Active ? Color.White : Theme.Text;
            TextRenderer.DrawText(g, Glyph, IconFont, new Rectangle(14, 0, 28, Height), fore, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            TextRenderer.DrawText(g, Caption, Theme.F(10, Active ? FontStyle.Bold : FontStyle.Regular), new Rectangle(48, 0, Width - 52, Height), fore, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }
    }
}