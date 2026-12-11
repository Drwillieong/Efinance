using Microsoft.Extensions.DependencyInjection;
using TsukidenFinancePortal.Controls;
using TsukidenFinancePortal.Models;
using TsukidenFinancePortal.Services;
namespace TsukidenFinancePortal.Forms;

public class AdminForm : Form
{
    readonly ResourceService res; readonly AuthService auth; readonly PortalOptions opt;
    readonly Panel content = new() { Dock = DockStyle.Fill, Padding = new Padding(20), BackColor = Theme.Background };
    readonly Label pageTitle = new() { Text = "Overview", AutoSize = false, Font = Theme.F(18, FontStyle.Bold), ForeColor = Theme.Text, Location = new Point(22, 12), Size = new Size(500, 30) };
    readonly Label pageDescription = new() { Text = "Finance portal activity and resource totals.", AutoSize = false, Font = Theme.F(9.5f), ForeColor = Theme.Muted, Location = new Point(22, 43), Size = new Size(600, 24) };
    readonly Dictionary<string, Button> nav = [];

    public AdminForm(IServiceProvider sp)
    {
        res = sp.GetRequiredService<ResourceService>(); auth = sp.GetRequiredService<AuthService>(); opt = sp.GetRequiredService<PortalOptions>();
        Text = "eFinance | Tsukiden Administrator Portal"; Theme.ConfigurePortalWindow(this); BackColor = Theme.Background;
        var side = new Panel { Dock = DockStyle.Left, Width = 232, BackColor = Theme.SoftGreen };
        var brand = new Panel { Dock = DockStyle.Top, Height = 112, BackColor = Theme.LightGreen };
        brand.Controls.Add(new Label { Text = "TSUKIDEN", Font = Theme.F(18, FontStyle.Bold), ForeColor = Theme.Dark, AutoSize = true, Location = new Point(20, 17) });
        brand.Controls.Add(new Label { Text = "FINANCE ADMINISTRATION", Font = Theme.F(8, FontStyle.Bold), ForeColor = Theme.Secondary, AutoSize = true, Location = new Point(22, 50) });
        var menu = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(0, 16, 0, 0), BackColor = Theme.SoftGreen };
        void Add(string t, Func<Task> show)
        {
            var b = new Button { Text = t, Width = 232, Height = 48, FlatStyle = FlatStyle.Flat, ForeColor = Theme.Text, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(22, 0, 0, 0), Font = Theme.F(10), Margin = new Padding(0), Cursor = Cursors.Hand, BackColor = Theme.SoftGreen };
            b.FlatAppearance.BorderSize = 0; b.FlatAppearance.MouseOverBackColor = Theme.LightGreen;
            b.Click += async (_, _) => { pageTitle.Text = t; pageDescription.Text = t switch { "Overview" => "Finance portal activity and resource totals.", "User Management" => "Manage employee and administrator access.", "Resource Management" => "Organize the resources employees use.", "Layout Management" => "Choose how resources appear in the employee portal.", _ => "" }; foreach (var (key, item) in nav) { item.BackColor = key == t ? Theme.LightGreen : Theme.SoftGreen; item.ForeColor = key == t ? Theme.Dark : Theme.Text; } content.Controls.Clear(); await show(); };
            nav[t] = b; menu.Controls.Add(b);
        }
        Add("Overview", ShowOverview); Add("User Management", ShowUsers); Add("Resource Management", ShowResources); Add("Layout Management", ShowLayouts);
        nav["Overview"].BackColor = Theme.LightGreen; nav["Overview"].ForeColor = Theme.Dark;
        var shell = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
        var header = new Panel { Dock = DockStyle.Top, Height = 82, BackColor = Theme.Surface };
        var actions = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 330, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, Padding = new Padding(8, 14, 18, 0), BackColor = Theme.Surface };
        var logout = Theme.MakeButton("Sign out", false); logout.Height = 40; logout.Click += (_, _) => { auth.Logout(); Close(); };
        var who = new Label { Text = sp.GetRequiredService<Session>().Current?.FullName ?? "Administrator", AutoSize = true, Font = Theme.F(9.5f, FontStyle.Bold), ForeColor = Theme.Text, Margin = new Padding(12, 12, 8, 0) };
        actions.Controls.AddRange([logout, who]); header.Controls.AddRange([pageTitle, pageDescription, actions]);
        shell.Controls.Add(content); shell.Controls.Add(header);
        side.Controls.Add(menu); side.Controls.Add(brand);
        Controls.Add(shell); Controls.Add(side);
        Shown += async (_, _) => await ShowOverview();
    }

    static DataGridView Grid() { var g = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, RowHeadersVisible = false, BackgroundColor = Theme.Surface, BorderStyle = BorderStyle.None, GridColor = Theme.Border, SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, MultiSelect = false, EnableHeadersVisualStyles = false, RowTemplate = { Height = 36 } }; g.ColumnHeadersDefaultCellStyle.BackColor = Theme.LightGreen; g.ColumnHeadersDefaultCellStyle.ForeColor = Theme.Dark; g.ColumnHeadersDefaultCellStyle.Font = Theme.F(9.5f, FontStyle.Bold); g.DefaultCellStyle.Font = Theme.F(9.5f); g.DefaultCellStyle.SelectionBackColor = Theme.LightGreen; g.DefaultCellStyle.SelectionForeColor = Theme.Text; return g; }
    static FlowLayoutPanel Bar(params Control[] c) { var f = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = true, Padding = new Padding(0, 0, 0, 8) }; f.Controls.AddRange(c); return f; }

    async Task ShowOverview()
    {
        var all = await res.GetAsync(null, activeOnly: false); var users = await auth.ListUsersAsync();
        var cards = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 136, WrapContents = true, BackColor = Theme.Background, Padding = new Padding(0, 4, 0, 8) };
        void AddStat(string value, string caption)
        {
            var card = new RoundedPanel { Size = new Size(200, 102), Margin = new Padding(0, 0, 12, 8), Padding = new Padding(14), Radius = 12 };
            card.Controls.Add(new Label { Text = value, Font = Theme.F(22, FontStyle.Bold), ForeColor = Theme.Dark, AutoSize = true, Location = new Point(14, 14) });
            card.Controls.Add(new Label { Text = caption, Font = Theme.F(9), ForeColor = Theme.Muted, AutoSize = true, Location = new Point(15, 56) }); cards.Controls.Add(card);
        }
        AddStat(users.Count.ToString(), "Employees and admins"); AddStat(all.Count(a => a.ResourceType == "Link").ToString(), "Web applications");
        AddStat(all.Count(a => a.ResourceType == "DesktopApp").ToString(), "Desktop applications"); AddStat(all.Count(a => a.ResourceType == "Folder").ToString(), "Shared folders");
        AddStat(all.Count(a => a.ResourceType == "File").ToString(), "Documents");
        content.Controls.Add(cards);
        content.Controls.Add(new Label { Dock = DockStyle.Top, Height = 120, Font = Theme.F(14), ForeColor = Theme.Text,
            Text = $"Users: {users.Count}   (active {users.Count(u => u.IsActive)})\nResources: {all.Count}   Links {all.Count(a => a.ResourceType == "Link")} · Desktop apps {all.Count(a => a.ResourceType == "DesktopApp")} · Files {all.Count(a => a.ResourceType == "File")} · Folders {all.Count(a => a.ResourceType == "Folder")}" });
    }

    async Task ShowUsers()
    {
        var g = Grid(); var q = new TextBox { Width = 200, PlaceholderText = "Search users...", Font = Theme.F(10.5f) };
        var add = Theme.MakeButton("Add"); var edit = Theme.MakeButton("Edit / Reset password", false); var tog = Theme.MakeButton("Activate / Deactivate", false);
        async Task Reload() { var u = await auth.ListUsersAsync(q.Text); g.DataSource = u.Select(x => new { x.UserId, x.Username, x.FullName, x.Role, x.IsActive, Created = x.CreatedAt.ToLocalTime() }).ToList(); } // never exposes Password
        int? Sel() => g.CurrentRow?.Cells["UserId"].Value as int?;
        async Task Edit(int id)
        {
            var u = id == 0 ? new User() : (await auth.ListUsersAsync()).First(x => x.UserId == id);
            var v = FieldsDialog.Show("User", [("Username", u.Username), ("Full name", u.FullName), ("Role (Employee/Administrator)", id == 0 ? "Employee" : u.Role), ("New password (blank = keep)", "")]);
            if (v == null) return;
            if (await auth.SaveUserAsync(id, v[0], v[1], v[2], v[3]) is { } err) MessageBox.Show(err); await Reload();
        }
        add.Click += async (_, _) => await Edit(0);
        edit.Click += async (_, _) => { if (Sel() is int id) await Edit(id); };
        tog.Click += async (_, _) => { if (Sel() is int id) { var cur = (bool)g.CurrentRow!.Cells["IsActive"].Value; await auth.SetActiveAsync(id, !cur); await Reload(); } };
        q.TextChanged += async (_, _) => await Reload();
        content.Controls.Add(g); content.Controls.Add(Bar(add, edit, tog, q)); await Reload();
    }

    async Task ShowResources()
    {
        var g = Grid();
        var q = new TextBox { Width = 210, PlaceholderText = "Search resources...", Font = Theme.F(10.5f) };
        var add = Theme.MakeButton("Add"); var edit = Theme.MakeButton("Edit", false); var del = Theme.MakeButton("Delete", false); var tog = Theme.MakeButton("Activate / Deactivate", false); var up = Theme.MakeButton("Upload file...", false);
        List<AppResource> data = [];
        async Task Reload() { data = await res.GetAsync(null, q.Text, activeOnly: false); g.DataSource = data.Select(a => new { a.AppId, a.Name, a.ResourceType, a.Category, a.Path, a.IsActive, a.DisplayOrder }).ToList(); }
        AppResource? Sel() => g.CurrentRow == null ? null : data.FirstOrDefault(a => a.AppId == (int)g.CurrentRow.Cells["AppId"].Value);
        async Task Edit(AppResource a)
        {
            var v = FieldsDialog.Show("Resource", [("Name", a.Name), ("Description", a.Description ?? ""), ("Type (Link/DesktopApp/File/Folder)", a.ResourceType), ("URL or path", a.Path), ("Category", a.Category), ("Icon image path", a.IconPath ?? ""), ("Display order", a.DisplayOrder.ToString())]);
            if (v == null) return;
            a.Name = v[0].Trim(); a.Description = v[1]; a.ResourceType = v[2].Trim(); a.Path = v[3].Trim(); a.Category = v[4].Trim(); a.IconPath = string.IsNullOrWhiteSpace(v[5]) ? null : v[5].Trim(); a.DisplayOrder = int.TryParse(v[6], out var d) ? d : 0;
            try { if (await res.SaveAsync(a) is { } err) MessageBox.Show(err); } catch (Exception ex) { MessageBox.Show(ex.Message); }
            await Reload();
        }
        add.Click += async (_, _) => await Edit(new AppResource());
        edit.Click += async (_, _) => { if (Sel() is { } a) await Edit(a); };
        del.Click += async (_, _) => { if (Sel() is { } a && MessageBox.Show($"Delete '{a.Name}'?", "Confirm", MessageBoxButtons.YesNo) == DialogResult.Yes) { await res.DeleteAsync(a.AppId); await Reload(); } };
        tog.Click += async (_, _) => { if (Sel() is { } a) { a.IsActive = !a.IsActive; await res.SaveAsync(a); await Reload(); } };
        up.Click += async (_, _) => { using var o = new OpenFileDialog(); if (o.ShowDialog() != DialogResult.OK) return; var err = await res.UploadFileAsync(o.FileName, Path.GetFileNameWithoutExtension(o.FileName), "Documents"); if (err != null) MessageBox.Show(err); await Reload(); };
        q.TextChanged += async (_, _) => await Reload();
        content.Controls.Add(g); content.Controls.Add(Bar(add, edit, del, tog, up, q)); await Reload();
    }

    async Task ShowLayouts()
    {
        var layouts = await res.GetLayoutsAsync(); var all = await res.GetAsync(null);
        var section = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140 }; section.Items.AddRange(["Apps", "Folders", "Files", "DesktopApps"]);
        var mode = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100 }; mode.Items.AddRange(["Grid", "Card", "Table", "Spotlight"]);
        var density = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 }; density.Items.AddRange(["Compact", "Comfortable", "Spacious"]);
        var sort = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 }; sort.Items.AddRange(["DisplayOrder", "Name", "Newest"]);
        var cols = new NumericUpDown { Minimum = 1, Maximum = 10, Width = 50 }; var tile = new NumericUpDown { Minimum = 80, Maximum = 400, Increment = 10, Width = 60 }; var gap = new NumericUpDown { Minimum = 0, Maximum = 40, Width = 50 };
        var desc = new CheckBox { Text = "Description", AutoSize = true }; var img = new CheckBox { Text = "Image", AutoSize = true }; var cat = new CheckBox { Text = "Category", AutoSize = true };
        var save = Theme.MakeButton("Save"); var preview = new ResourceBrowser { Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle };
        LayoutSetting cur = layouts["Apps"]; bool loading = false;
        void Preview()
        {
            if (loading) return;
            cur.Mode = mode.Text; cur.Density = density.Text; cur.SortBy = sort.Text; cur.Columns = (int)cols.Value; cur.TileSize = (int)tile.Value; cur.Spacing = (int)gap.Value; cur.ShowDescription = desc.Checked; cur.ShowImage = img.Checked; cur.ShowCategory = cat.Checked;
            var type = ResourceService.TypeFor(cur.Section); preview.Render(all.Where(a => a.ResourceType == type).ToList(), cur, []);
        }
        void Load(string s) { loading = true; cur = layouts[s]; mode.Text = cur.Mode; density.Text = cur.Density; sort.Text = cur.SortBy; cols.Value = cur.Columns; tile.Value = cur.TileSize; gap.Value = cur.Spacing; desc.Checked = cur.ShowDescription; img.Checked = cur.ShowImage; cat.Checked = cur.ShowCategory; loading = false; Preview(); }
        section.SelectedIndexChanged += (_, _) => Load(section.Text);
        foreach (var c in new ComboBox[] { mode, density, sort }) c.SelectedIndexChanged += (_, _) => Preview();
        foreach (var c in new[] { cols, tile, gap }) c.ValueChanged += (_, _) => Preview();
        foreach (var c in new[] { desc, img, cat }) c.CheckedChanged += (_, _) => Preview();
        save.Click += async (_, _) => { Preview(); await res.SaveLayoutAsync(cur); MessageBox.Show("Layout saved. Employees see it on next refresh/navigation."); };
        Label L(string t) => new() { Text = t, AutoSize = true, Margin = new Padding(8, 10, 2, 0) };
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = true, Padding = new Padding(0, 0, 0, 8) };
        bar.Controls.AddRange([L("Section"), section, L("Mode"), mode, L("Density"), density, L("Sort"), sort, L("Columns"), cols, L("Tile"), tile, L("Spacing"), gap, desc, img, cat, save]);
        content.Controls.Add(preview); content.Controls.Add(bar); section.SelectedIndex = 0;
    }
}

public static class FieldsDialog
{
    public static string[]? Show(string title, (string label, string value)[] fields)
    {
        using var f = new Form { Text = title, StartPosition = FormStartPosition.CenterParent, ClientSize = new Size(460, 60 + fields.Length * 56), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, Font = Theme.F(10) };
        var boxes = new List<TextBox>(); int y = 10;
        foreach (var (l, v) in fields) { f.Controls.Add(new Label { Text = l, Location = new Point(14, y), AutoSize = true }); var t = new TextBox { Text = v, Location = new Point(14, y + 20), Width = 430 }; f.Controls.Add(t); boxes.Add(t); y += 56; }
        var ok = Theme.MakeButton("Save"); ok.Location = new Point(250, y); ok.DialogResult = DialogResult.OK; var cancel = Theme.MakeButton("Cancel", false); cancel.Location = new Point(350, y); cancel.DialogResult = DialogResult.Cancel;
        f.Controls.AddRange([ok, cancel]); f.AcceptButton = ok; f.CancelButton = cancel;
        return f.ShowDialog() == DialogResult.OK ? boxes.Select(b => b.Text).ToArray() : null;
    }
}
