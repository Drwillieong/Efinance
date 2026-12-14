using Microsoft.Extensions.DependencyInjection;
using TsukidenFinancePortal.Controls;
using TsukidenFinancePortal.Models;
using TsukidenFinancePortal.Services;
namespace TsukidenFinancePortal.Forms;

public class EmployeeForm : Form
{
    readonly ResourceService res; readonly AuthService auth; readonly Session session;
    readonly ResourceBrowser browser = new() { Dock = DockStyle.Fill };
    readonly TextBox search = new()
    {
        Font = Theme.F(10.5f),
        PlaceholderText = "Search resources...",
        BorderStyle = BorderStyle.None,
        Dock = DockStyle.Fill,
        BackColor = Theme.Background
    };
    readonly Dictionary<string, Button> nav = [];
    string current = "Overview"; Dictionary<string, LayoutSetting> layouts = [];
    HashSet<int> favs = [];
    readonly Label pageTitle = new() { AutoSize = false, Height = 32, Font = Theme.F(17, FontStyle.Bold), ForeColor = Theme.Text, Dock = DockStyle.Top };
    readonly Label pageHint = new() { AutoSize = false, Height = 27, Font = Theme.F(9.5f), ForeColor = Theme.Muted, Dock = DockStyle.Top };

    public EmployeeForm(IServiceProvider sp)
    {
        res = sp.GetRequiredService<ResourceService>(); auth = sp.GetRequiredService<AuthService>(); session = sp.GetRequiredService<Session>();
        Text = "eFinance | Tsukiden Employee Portal"; Theme.ConfigurePortalWindow(this); BackColor = Theme.Background;

        // ---------- Top bar ----------
        var top = new Panel { Dock = DockStyle.Top, Height = 70, BackColor = Theme.Surface, Padding = new Padding(18, 10, 18, 8) };

        // Nav fills whatever space is left; it scrolls instead of pushing the search box out
        var navFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, AutoScroll = true, BackColor = Theme.Surface, Padding = new Padding(0, 5, 0, 0) };
        var wordmark = new Label { Text = "TSUKIDEN", Font = Theme.F(15, FontStyle.Bold), ForeColor = Theme.Dark, AutoSize = true, Margin = new Padding(0, 6, 18, 0) };
        navFlow.Controls.Add(wordmark);
        var sections = new (string key, string label)[] { ("Overview", "Home"), ("Apps", "Applications"), ("Files", "Documents") };
        foreach (var (key, label) in sections)
        {
            var b = new Button { Text = label, AutoSize = true, MinimumSize = new Size(85, 42), FlatStyle = FlatStyle.Flat, Font = Theme.F(9.5f), ForeColor = Theme.Text, Cursor = Cursors.Hand, Margin = new Padding(2, 0, 2, 0) };
            b.FlatAppearance.BorderSize = 0; b.FlatAppearance.MouseOverBackColor = Theme.SoftGreen; b.Click += async (_, _) => { current = key; await LoadAsync(); };
            nav[key] = b; navFlow.Controls.Add(b);
        }

        // Right-hand actions size themselves so the search box is always fully visible
        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Theme.Surface,
            Padding = new Padding(0, 5, 0, 0)
        };
        var logout = Theme.MakeButton("Sign out", false); logout.Height = 40; logout.Click += (_, _) => { auth.Logout(); Close(); };
        var profile = new Label { Text = session.Current!.FullName, AutoSize = true, ForeColor = Theme.Text, Font = Theme.F(9.5f, FontStyle.Bold), Margin = new Padding(12, 12, 8, 0) };
        var searchBox = new Panel { Width = 250, Height = 40, BackColor = Theme.Background, Padding = new Padding(12, 11, 12, 0), Margin = new Padding(4, 0, 14, 0), Cursor = Cursors.IBeam };
        searchBox.Controls.Add(search);
        searchBox.Click += (_, _) => search.Focus();
        search.TextChanged += async (_, _) => await LoadAsync();
        actions.Controls.AddRange([logout, profile, searchBox]);

        top.Controls.Add(navFlow);   // Fill is added first...
        top.Controls.Add(actions);   // ...edge-docked control after, so it keeps its full size

        // ---------- Left brand panel ----------
        var brand = new Panel { Dock = DockStyle.Left, Width = 226, BackColor = Theme.LightGreen, Padding = new Padding(22, 28, 18, 18) };
        var brandContent = new Panel { Dock = DockStyle.Fill };
        var logoPath = Path.Combine(AppContext.BaseDirectory, "img", "ePORTAL Tsukiden Logo.png");
        if (File.Exists(logoPath))
        {
            using var logoSource = Image.FromFile(logoPath);
            brandContent.Controls.Add(new PictureBox { Image = new Bitmap(logoSource), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.White, Size = new Size(180, 92), Location = new Point(0, 0) });
        }
        brandContent.Controls.Add(new Label { Text = "FINANCE DEPARTMENT", Font = Theme.F(8.5f, FontStyle.Bold), ForeColor = Theme.Secondary, AutoSize = true, Location = new Point(1, 102) });
        brandContent.Controls.Add(new Panel { BackColor = Theme.Primary, Size = new Size(52, 4), Location = new Point(0, 132) });
        brandContent.Controls.Add(new Label { Text = "", Font = Theme.F(10), ForeColor = Theme.Muted, AutoSize = true, Location = new Point(0, 158) });
        brandContent.Controls.Add(new Label { Text = session.Current.FullName, Font = Theme.F(15, FontStyle.Bold), ForeColor = Theme.Text, AutoSize = false, Size = new Size(175, 48), Location = new Point(0, 180) });
        brandContent.Controls.Add(new Label { Text = "", Font = Theme.F(10), ForeColor = Theme.Muted, AutoSize = false, Size = new Size(175, 54), Location = new Point(0, 240) });
        var brandFooter = new Label { Text = "eFINANCE PORTAL", Font = Theme.F(8.5f, FontStyle.Bold), ForeColor = Theme.Secondary, Dock = DockStyle.Bottom, AutoSize = true };
        brandContent.Controls.Add(brandFooter); brand.Controls.Add(brandContent);

        // ---------- Workspace ----------
        var workspace = new Panel { Dock = DockStyle.Fill, Padding = new Padding(22, 18, 22, 18), BackColor = Theme.Background };
        var pageHeader = new Panel { Dock = DockStyle.Top, Height = 74, BackColor = Theme.Background };
        pageHeader.Controls.Add(pageHint); pageHeader.Controls.Add(pageTitle);
        workspace.Controls.Add(browser); workspace.Controls.Add(pageHeader);
        var body = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
        body.Controls.Add(workspace); body.Controls.Add(brand);
        Controls.Add(body); Controls.Add(top);

        browser.OpenRequested += r => { if (res.Launch(r) is { } err) MessageBox.Show(err, "Cannot open", MessageBoxButtons.OK, MessageBoxIcon.Warning); };
        browser.FavoriteToggled += async r => { await res.ToggleFavoriteAsync(session.Current!.UserId, r.AppId); await LoadAsync(); };
        browser.SizeOf = r => r.ResourceType == "File" && File.Exists(r.Path) ? $"{new FileInfo(r.Path).Length / 1024.0:N0} KB" : "";
        Shown += async (_, _) => await LoadAsync();
    }

    async Task LoadAsync()
    {
        foreach (var (k, b) in nav) { b.BackColor = k == current ? Theme.Primary : Theme.Surface; b.ForeColor = k == current ? Color.White : Theme.Text; }
        pageTitle.Text = current == "Overview" ? "eFinance Resource Portal" : current;
        pageHint.Text = current == "Overview" ? "Quick access to your applications and documents." : "Select a resource to open it. Use search to find a specific item.";
        layouts = await res.GetLayoutsAsync(); favs = await res.FavoriteIdsAsync(session.Current!.UserId);
        string? type = current switch { "Apps" or "Overview" => "Link", "Files" => "File", _ => null };
        var items = await res.GetAsync(type, search.Text);
        var section = current == "Overview" ? "Apps" : current;
        browser.Render(items, layouts.GetValueOrDefault(section) ?? new LayoutSetting(), favs);
    }
}