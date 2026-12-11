using Microsoft.Extensions.DependencyInjection;
using TsukidenFinancePortal.Controls;
using TsukidenFinancePortal.Models;
using TsukidenFinancePortal.Services;
namespace TsukidenFinancePortal.Forms;

public class EmployeeForm : Form
{
    readonly ResourceService res; readonly AuthService auth; readonly Session session;
    readonly ResourceBrowser browser = new() { Dock = DockStyle.Fill };
    readonly TextBox search = new() { Width = 220, Font = Theme.F(10.5f), PlaceholderText = "Search..." };
    readonly Dictionary<string, Button> nav = [];
    string current = "Overview"; Dictionary<string, LayoutSetting> layouts = [];
    HashSet<int> favs = [];

    public EmployeeForm(IServiceProvider sp)
    {
        res = sp.GetRequiredService<ResourceService>(); auth = sp.GetRequiredService<AuthService>(); session = sp.GetRequiredService<Session>();
        Text = "Tsukiden Finance Application Portal"; Theme.ConfigurePortalWindow(this); BackColor = Theme.Background;

        var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = Theme.Surface, Padding = new Padding(16, 10, 16, 6), WrapContents = true };
        top.Controls.Add(new Label { Text = "TSUKIDEN", Font = Theme.F(16, FontStyle.Bold), ForeColor = Theme.Primary, AutoSize = true, Margin = new Padding(0, 6, 24, 0) });
        foreach (var n in new[] { "Overview", "Apps", "Folders", "Files", "Desktop Apps", "Favorites" })
        {
            var b = new Button { Text = n, AutoSize = true, MinimumSize = new Size(90, 42), FlatStyle = FlatStyle.Flat, Font = Theme.F(10.5f), ForeColor = Theme.Text, Cursor = Cursors.Hand };
            b.FlatAppearance.BorderSize = 0; b.Click += async (_, _) => { current = n; await LoadAsync(); };
            nav[n] = b; top.Controls.Add(b);
        }
        search.TextChanged += async (_, _) => await LoadAsync();
        top.Controls.Add(new Label { Text = "🔍", AutoSize = true, Margin = new Padding(20, 10, 0, 0) });
        top.Controls.Add(search); search.Margin = new Padding(3, 8, 20, 0);
        top.Controls.Add(new Label { Text = "👤 " + session.Current!.FullName, AutoSize = true, ForeColor = Theme.Muted, Margin = new Padding(8, 11, 8, 0) });
        var logout = Theme.MakeButton("Logout", false); logout.Click += (_, _) => { auth.Logout(); Close(); }; top.Controls.Add(logout);
        Controls.Add(browser); Controls.Add(top);
        browser.OpenRequested += r => { if (res.Launch(r) is { } err) MessageBox.Show(err, "Cannot open", MessageBoxButtons.OK, MessageBoxIcon.Warning); };
        browser.FavoriteToggled += async r => { await res.ToggleFavoriteAsync(session.Current!.UserId, r.AppId); await LoadAsync(); };
        browser.SizeOf = r => r.ResourceType == "File" && File.Exists(r.Path) ? $"{new FileInfo(r.Path).Length / 1024.0:N0} KB" : "";
        Shown += async (_, _) => await LoadAsync();
    }

    async Task LoadAsync()
    {
        foreach (var (k, b) in nav) { b.BackColor = k == current ? Theme.Primary : Theme.Surface; b.ForeColor = k == current ? Color.White : Theme.Text; }
        layouts = await res.GetLayoutsAsync(); favs = await res.FavoriteIdsAsync(session.Current!.UserId);
        string? type = current switch { "Apps" => "Link", "Folders" => "Folder", "Files" => "File", "Desktop Apps" => "DesktopApp", _ => null };
        var items = await res.GetAsync(type, search.Text, favoritesOf: current == "Favorites" ? session.Current.UserId : null);
        var section = current switch { "Desktop Apps" => "DesktopApps", "Overview" or "Favorites" => "Apps", _ => current };
        browser.Render(items, layouts.GetValueOrDefault(section) ?? new LayoutSetting(), favs);
    }
}
