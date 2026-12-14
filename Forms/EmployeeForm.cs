using System.Drawing.Drawing2D;
using Microsoft.Extensions.DependencyInjection;
using TsukidenFinancePortal.Controls;
using TsukidenFinancePortal.Models;
using TsukidenFinancePortal.Services;
namespace TsukidenFinancePortal.Forms;

public class EmployeeForm : Form
{
    // Only local helpers; every Theme.* member used here already exists in your project.
    static readonly Color Line = Color.FromArgb(226, 230, 228);
    static readonly Font IconFont = new("Segoe MDL2 Assets", 12f);

    readonly ResourceService res; readonly AuthService auth; readonly Session session;
    readonly ResourceBrowser browser = new() { Dock = DockStyle.Fill };
    readonly TextBox search = new()
    {
        Font = Theme.F(10.5f),
        PlaceholderText = "Search apps and files...",
        BorderStyle = BorderStyle.None,
        Dock = DockStyle.Fill,
        BackColor = Theme.Surface
    };
    readonly Dictionary<string, NavItem> nav = [];
    readonly Button cardsView = MakeSegment("Cards");
    readonly Button tableView = MakeSegment("Table");
    readonly System.Windows.Forms.Timer debounce = new() { Interval = 250 };
    readonly LoadingOverlay loading = new() { Dock = DockStyle.Fill, Visible = false };
    string current = "Apps"; string viewMode = "Card";
    int loadId, loadingOperations;
    readonly Label pageTitle = new() { AutoSize = false, Height = 36, Font = Theme.F(19, FontStyle.Bold), ForeColor = Theme.Text, Dock = DockStyle.Top };
    readonly Label pageHint = new() { AutoSize = false, Height = 24, Font = Theme.F(9.5f), ForeColor = Theme.Muted, Dock = DockStyle.Top };

    public EmployeeForm(IServiceProvider sp)
    {
        res = sp.GetRequiredService<ResourceService>(); auth = sp.GetRequiredService<AuthService>(); session = sp.GetRequiredService<Session>();
        Text = "eFinance | Tsukiden Employee Portal"; Theme.ConfigurePortalWindow(this); BackColor = Theme.Background;
        var fullName = session.Current!.FullName;

        // ================= LEFT SIDEBAR (logo + navigation only) =================
        var brand = new Panel { Dock = DockStyle.Left, Width = 226, BackColor = Theme.LightGreen, Padding = new Padding(14, 22, 14, 16) };

        var logoBlock = new Panel { Dock = DockStyle.Top, Height = 146 };
        var logoPath = Path.Combine(AppContext.BaseDirectory, "img", "ePORTAL Tsukiden Logo.png");
        if (File.Exists(logoPath))
        {
            using var logoSource = Image.FromFile(logoPath);
            logoBlock.Controls.Add(new PictureBox { Image = new Bitmap(logoSource), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.White, Size = new Size(198, 92), Location = new Point(0, 0) });
        }
        logoBlock.Controls.Add(new Label { Text = "eFINANCE PORTAL", Font = Theme.F(8.5f, FontStyle.Bold), ForeColor = Theme.Secondary, AutoSize = true, Location = new Point(1, 106) });
        logoBlock.Controls.Add(new Panel { BackColor = Theme.Primary, Size = new Size(52, 4), Location = new Point(0, 130) });

        var navFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Theme.LightGreen, Padding = new Padding(0, 6, 0, 0) };
        navFlow.Controls.Add(new Label { Text = "BROWSE", Font = Theme.F(8, FontStyle.Bold), ForeColor = Theme.Muted, AutoSize = true, Margin = new Padding(4, 0, 0, 8) });
        var sections = new (string key, string label, string glyph)[]
        {
            ("Apps",  "Applications", "\uE71D"),
            ("Files", "Files",        "\uE8B7")
        };
        foreach (var (key, label, glyph) in sections)
        {
            var item = new NavItem { Caption = label, Glyph = glyph };
            item.Click += async (_, _) => { current = key; search.Clear(); await LoadAsync(); };
            nav[key] = item; navFlow.Controls.Add(item);
        }

        var footer = new Label { Text = "Tsukiden Finance Portal", Dock = DockStyle.Bottom, Height = 30, TextAlign = ContentAlignment.MiddleLeft, Font = Theme.F(8.5f), ForeColor = Theme.Muted, BackColor = Theme.LightGreen };

        // Docking: Fill first, then edge-docked controls (last added is docked first)
        brand.Controls.Add(navFlow);
        brand.Controls.Add(footer);
        brand.Controls.Add(logoBlock);

        // ================= TOP BAR (greeting left, user + sign out right) =================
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
        var who = new Label { Text = fullName, Font = Theme.F(10, FontStyle.Bold), ForeColor = Theme.Text, AutoSize = false, AutoEllipsis = true, Size = new Size(150, 20), Location = new Point(66, 13), BackColor = Theme.Surface };
        var dept = new Label { Text = "Finance Department", Font = Theme.F(8.5f), ForeColor = Theme.Muted, AutoSize = false, Size = new Size(150, 18), Location = new Point(66, 34), BackColor = Theme.Surface };
        var logout = Theme.MakeButton("Sign out", false);
        logout.AutoSize = false; logout.Size = new Size(108, 38); logout.Location = new Point(364 - 24 - 108, 14); logout.Cursor = Cursors.Hand;
        logout.Click += (_, _) => { auth.Logout(); Close(); };
        userHost.Controls.AddRange([avatar, who, dept, logout]);
        topBar.Controls.Add(userHost);

        // ================= PAGE HEADER (title left, search + view toggle right) =================
        var pageHeader = new Panel { Dock = DockStyle.Top, Height = 76, BackColor = Theme.Background };

        var titleBlock = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background, Padding = new Padding(0, 4, 0, 0) };
        titleBlock.Controls.Add(pageHint); titleBlock.Controls.Add(pageTitle);

        var headerActions = new FlowLayoutPanel
        {
            Dock = DockStyle.Right, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Theme.Background, Padding = new Padding(0, 4, 0, 0)
        };

        // Segmented Cards | Table toggle
        var segment = new TableLayoutPanel { Size = new Size(168, 42), ColumnCount = 2, RowCount = 1, Padding = new Padding(3), BackColor = Theme.Surface, Margin = new Padding(0) };
        segment.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); segment.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        segment.Controls.Add(cardsView, 0, 0); segment.Controls.Add(tableView, 1, 0);
        segment.Paint += (_, e) => { using var pen = new Pen(Line); e.Graphics.DrawRectangle(pen, 0, 0, segment.Width - 1, segment.Height - 1); };
        cardsView.Click += async (_, _) => { viewMode = "Card"; await LoadAsync(); };
        tableView.Click += async (_, _) => { viewMode = "Table"; await LoadAsync(); };

        // Search field with icon + focus ring
        var searchBox = new Panel { Width = 270, Height = 42, BackColor = Theme.Surface, Padding = new Padding(38, 12, 12, 0), Margin = new Padding(0, 0, 12, 0), Cursor = Cursors.IBeam };
        searchBox.Controls.Add(search);
        searchBox.Controls.Add(new Label { Text = "\uE721", Font = IconFont, ForeColor = Theme.Muted, AutoSize = true, Location = new Point(13, 12), BackColor = Color.Transparent });
        searchBox.Paint += (_, e) =>
        {
            using var pen = new Pen(search.Focused ? Theme.Primary : Line, search.Focused ? 2 : 1);
            e.Graphics.DrawRectangle(pen, 0, 0, searchBox.Width - 1, searchBox.Height - 1);
        };
        searchBox.Click += (_, _) => search.Focus();
        search.Enter += (_, _) => searchBox.Invalidate();
        search.Leave += (_, _) => searchBox.Invalidate();

        // Debounced search so we don't hit the service on every keystroke
        debounce.Tick += async (_, _) => { debounce.Stop(); await LoadAsync(); };
        search.TextChanged += (_, _) => { debounce.Stop(); debounce.Start(); };
        FormClosed += (_, _) => debounce.Dispose();

        headerActions.Controls.Add(segment);     // RightToLeft: first added = far right
        headerActions.Controls.Add(searchBox);
        pageHeader.Controls.Add(titleBlock);     // Fill first...
        pageHeader.Controls.Add(headerActions);  // ...edge-docked after

        // ================= WORKSPACE =================
        var workspace = new Panel { Dock = DockStyle.Fill, Padding = new Padding(26, 20, 26, 18), BackColor = Theme.Background };
        var resourceHost = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
        resourceHost.Controls.Add(browser);
        resourceHost.Controls.Add(loading);
        var spacer = new Panel { Dock = DockStyle.Top, Height = 14, BackColor = Theme.Background };
        workspace.Controls.Add(resourceHost);
        workspace.Controls.Add(spacer);
        workspace.Controls.Add(pageHeader);

        var main = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
        var accent = new Panel { Dock = DockStyle.Top, Height = 3, BackColor = Theme.Primary };
        var divider = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Line };
        main.Controls.Add(workspace);
        main.Controls.Add(divider);
        main.Controls.Add(topBar);
        main.Controls.Add(accent);

        Controls.Add(main);
        Controls.Add(brand);

        // ================= Events (unchanged behaviour) =================
        browser.OpenRequested += async r => await OpenResourceAsync(r);
        browser.SizeOf = r => r.ResourceType == "File" && File.Exists(r.Path) ? $"{new FileInfo(r.Path).Length / 1024.0:N0} KB" : "";
        Shown += async (_, _) => await LoadAsync();
    }

    async Task LoadAsync()
    {
        var id = ++loadId; // ignore stale results if the user types/clicks quickly
        BeginLoading();

        foreach (var (k, n) in nav) { n.Active = k == current; n.Invalidate(); }
        SetSegment(cardsView, viewMode == "Card");
        SetSegment(tableView, viewMode == "Table");
        pageTitle.Text = current switch { "Apps" => "Applications", "Files" => "Files & Folders", _ => current };

        List<AppResource> all;
        try
        {
            all = await res.GetAsync(null, search.Text);
        }
        catch
        {
            EndLoading();
            throw;
        }
        if (id != loadId)
        {
            EndLoading();
            return;
        }

        var items = current switch
        {
            "Files" => all.Where(a => a.ResourceType is "File" or "Folder").ToList(),
            _ => all.Where(a => a.ResourceType is "Link" or "DesktopApp").ToList()
        };
        var noun = current == "Files" ? "item" : "app";
        pageHint.Text = string.IsNullOrWhiteSpace(search.Text)
            ? $"{items.Count} {noun}{(items.Count == 1 ? "" : "s")} available · Select one to open it"
            : $"{items.Count} result{(items.Count == 1 ? "" : "s")} for “{search.Text.Trim()}”";
        browser.Render(items, viewMode == "Table" ? ResourceViewPreset.Table : ResourceViewPreset.Cards);
        EndLoading();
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

    sealed class LoadingOverlay : Panel
    {
        readonly System.Windows.Forms.Timer animation = new() { Interval = 30 };
        int angle;

        public LoadingOverlay()
        {
            BackColor = Theme.Background;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            animation.Tick += (_, _) => { angle = (angle + 8) % 360; Invalidate(); };
            VisibleChanged += (_, _) =>
            {
                if (Visible) animation.Start();
                else animation.Stop();
            };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            const int diameter = 38;
            var ring = new Rectangle((Width - diameter) / 2, (Height - diameter) / 2 - 18, diameter, diameter);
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

    /// <summary>Sidebar navigation row: rounded pill, filled when active, soft highlight on hover.</summary>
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
            var g = e.Graphics; g.Clear(Theme.LightGreen); g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Active || hover)
            {
                int d = 20; var r = new Rectangle(0, 0, Width - 1, Height - 1);
                using var path = new GraphicsPath();
                path.AddArc(r.X, r.Y, d, d, 180, 90); path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
                path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
                path.CloseFigure();
                using var fill = new SolidBrush(Active ? Theme.Primary : Theme.SoftGreen);
                g.FillPath(fill, path);
            }
            var fore = Active ? Color.White : Theme.Text;
            TextRenderer.DrawText(g, Glyph, IconFont, new Rectangle(14, 0, 28, Height), fore, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            TextRenderer.DrawText(g, Caption, Theme.F(10, Active ? FontStyle.Bold : FontStyle.Regular), new Rectangle(48, 0, Width - 52, Height), fore, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }
    }
}
