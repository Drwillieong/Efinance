using TsukidenFinancePortal.Models;
namespace TsukidenFinancePortal.Controls;

/// <summary>Renders resources in Grid, Card, Table or Spotlight mode according to a LayoutSetting.</summary>
public class ResourceBrowser : Panel
{
    public event Action<AppResource>? OpenRequested;
    public event Action<AppResource>? FavoriteToggled;
    List<AppResource> items = []; LayoutSetting layout = new(); HashSet<int> favs = [];
    AppResource? selected;
    public Func<AppResource, string>? SizeOf { get; set; }

    public ResourceBrowser() { BackColor = Theme.Background; DoubleBuffered = true; Resize += (_, _) => { if (Width > 0 && IsHandleCreated) Render(items, layout, favs); }; }

    public static List<AppResource> Sort(IEnumerable<AppResource> src, string sortBy) => sortBy switch
    {
        "Name" => src.OrderBy(a => a.Name).ToList(),
        "Newest" => src.OrderByDescending(a => a.CreatedAt).ToList(),
        _ => src.OrderBy(a => a.DisplayOrder).ThenBy(a => a.Name).ToList()
    };

    public void Render(List<AppResource> data, LayoutSetting l, HashSet<int> favorites)
    {
        items = data; layout = l; favs = favorites;
        SuspendLayout();
        foreach (Control c in Controls.Cast<Control>().ToList()) { Controls.Remove(c); c.Dispose(); }
        var sorted = Sort(items, l.SortBy);
        if (sorted.Count == 0)
            Controls.Add(new Label { Text = "No resources to show.", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Theme.Muted, Font = Theme.F(12) });
        else switch (l.Mode)
        {
            case "Table": BuildTable(sorted); break;
            case "Spotlight": BuildSpotlight(sorted); break;
            case "Card": BuildFlow(sorted, card: true); break;
            default: BuildFlow(sorted, card: false); break;
        }
        ResumeLayout();
    }

    double DensityFactor => layout.Density switch { "Compact" => 0.8, "Spacious" => 1.2, _ => 1.0 };

    void BuildFlow(List<AppResource> list, bool card)
    {
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(layout.Spacing), BackColor = Theme.Background };
        int cols = Math.Max(1, layout.Columns);
        int avail = Math.Max(200, Width - 2 * layout.Spacing - SystemInformation.VerticalScrollBarWidth);
        int w = Math.Max(100, Math.Min((int)(layout.TileSize * DensityFactor * (card ? 1.6 : 1.0)), avail / cols - layout.Spacing));
        if (layout.Columns > 0) w = Math.Max(100, avail / cols - layout.Spacing);
        int h = card ? (int)(w * 0.75) + (layout.ShowDescription ? 40 : 0) : (int)(w * 0.9);
        foreach (var r in list) flow.Controls.Add(MakeTile(r, w, h, card));
        Controls.Add(flow);
    }

    Control MakeTile(AppResource r, int w, int h, bool card, bool compactForStrip = false)
    {
        var p = new RoundedPanel { Width = w, Height = h, Margin = new Padding(layout.Spacing / 2), TabStop = true, Cursor = Cursors.Hand, Selected = r == selected };
        int icon = Math.Max(32, Math.Min(w, h) / (card ? 3 : 2) - 8);
        int y = 12;
        if (layout.ShowImage) { var pb = new PictureBox { Image = Theme.Icon(r, icon), SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(icon, icon), Location = new Point(card ? 14 : (w - icon) / 2, y), BackColor = Color.Transparent, Enabled = false }; p.Controls.Add(pb); if (card) { } y += icon + 8; }
        var name = new Label { Text = r.Name, Font = Theme.F(10.5f, FontStyle.Bold), ForeColor = Theme.Text, AutoEllipsis = true, BackColor = Color.Transparent, Enabled = false,
            Location = new Point(10, y), Size = new Size(w - 20 - 30, 24), TextAlign = card ? ContentAlignment.MiddleLeft : ContentAlignment.MiddleCenter };
        p.Controls.Add(name); y += 24;
        if (layout.ShowCategory) { p.Controls.Add(new Label { Text = r.Category, Font = Theme.F(8.5f), ForeColor = Theme.Accent, BackColor = Color.Transparent, Enabled = false, Location = new Point(10, y), Size = new Size(w - 20, 18), TextAlign = name.TextAlign }); y += 18; }
        if (layout.ShowDescription && !string.IsNullOrEmpty(r.Description)) p.Controls.Add(new Label { Text = r.Description, Font = Theme.F(9), ForeColor = Theme.Muted, BackColor = Color.Transparent, Enabled = false, Location = new Point(10, y), Size = new Size(w - 20, Math.Max(18, h - y - 8)), TextAlign = name.TextAlign });
        var star = new Label { Text = favs.Contains(r.AppId) ? "★" : "☆", Font = Theme.F(14), ForeColor = Theme.Accent, BackColor = Color.Transparent, Cursor = Cursors.Hand, Location = new Point(w - 34, 6), Size = new Size(28, 28) };
        star.Click += (_, _) => FavoriteToggled?.Invoke(r);
        p.Controls.Add(star);
        p.Click += (_, _) => OpenRequested?.Invoke(r);
        p.Enter += (_, _) => p.Invalidate(); p.Leave += (_, _) => p.Invalidate();
        p.MouseEnter += (_, _) => p.BackColor = Theme.Background; p.MouseLeave += (_, _) => p.BackColor = Theme.Surface;
        p.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) OpenRequested?.Invoke(r); };
        return p;
    }

    void BuildTable(List<AppResource> list)
    {
        var g = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, RowHeadersVisible = false, BackgroundColor = Theme.Surface,
            BorderStyle = BorderStyle.None, SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            RowTemplate = { Height = (int)(36 * DensityFactor) }, EnableHeadersVisualStyles = false };
        g.ColumnHeadersDefaultCellStyle.BackColor = Theme.Primary; g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White; g.ColumnHeadersDefaultCellStyle.Font = Theme.F(10, FontStyle.Bold);
        g.DefaultCellStyle.SelectionBackColor = Theme.Accent; g.DefaultCellStyle.Font = Theme.F(10);
        g.Columns.Add("Name", "Name"); g.Columns.Add("Category", "Category"); g.Columns.Add("Description", "Description");
        g.Columns.Add("Type", "Type"); g.Columns.Add("Size", "Size"); g.Columns.Add("Added", "Added");
        g.Columns.Add(new DataGridViewButtonColumn { Name = "Open", HeaderText = "", Text = "Open", UseColumnTextForButtonValue = true, FillWeight = 40, SortMode = DataGridViewColumnSortMode.NotSortable });
        g.Columns.Add(new DataGridViewButtonColumn { Name = "Fav", HeaderText = "", FillWeight = 25, SortMode = DataGridViewColumnSortMode.NotSortable });
        foreach (DataGridViewColumn c in g.Columns) if (c.SortMode != DataGridViewColumnSortMode.NotSortable) c.SortMode = DataGridViewColumnSortMode.Automatic;
        foreach (var r in list)
        {
            int i = g.Rows.Add(r.Name, r.Category, r.Description, r.ResourceType, SizeOf?.Invoke(r) ?? "", r.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd"), "Open", favs.Contains(r.AppId) ? "★" : "☆");
            g.Rows[i].Tag = r;
        }
        g.CellClick += (_, e) => { if (e.RowIndex < 0 || g.Rows[e.RowIndex].Tag is not AppResource r) return; var col = g.Columns[e.ColumnIndex].Name; if (col == "Open") OpenRequested?.Invoke(r); else if (col == "Fav") FavoriteToggled?.Invoke(r); };
        g.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0 && g.Rows[e.RowIndex].Tag is AppResource r) OpenRequested?.Invoke(r); };
        g.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter && g.CurrentRow?.Tag is AppResource r) { OpenRequested?.Invoke(r); e.SuppressKeyPress = true; } };
        Controls.Add(g);
    }

    void BuildSpotlight(List<AppResource> list)
    {
        selected ??= list[0]; if (!list.Contains(selected)) selected = list[0];
        var feat = new RoundedPanel { Dock = DockStyle.Fill, Radius = 20, Margin = new Padding(20) };
        var host = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24), BackColor = Theme.Background };
        var strip = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = (int)(layout.TileSize * DensityFactor) + 40, WrapContents = false, AutoScroll = true, Padding = new Padding(layout.Spacing), BackColor = Theme.Background };
        int w = (int)(layout.TileSize * DensityFactor);
        foreach (var r in list) { var t = MakeTile(r, w, w, false); t.Click += (_, _) => { selected = r; Render(items, layout, favs); }; strip.Controls.Add(t); }
        var icon = new PictureBox { Image = Theme.Icon(selected, 160), Size = new Size(160, 160), Location = new Point(40, 40), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Transparent };
        var name = new Label { Text = selected.Name, Font = Theme.F(26, FontStyle.Bold), ForeColor = Theme.Text, AutoSize = true, Location = new Point(230, 40), BackColor = Color.Transparent };
        var cat = new Label { Text = selected.Category, Font = Theme.F(11), ForeColor = Theme.Accent, AutoSize = true, Location = new Point(232, 95), BackColor = Color.Transparent };
        var desc = new Label { Text = selected.Description ?? "", Font = Theme.F(12), ForeColor = Theme.Muted, Location = new Point(232, 125), Size = new Size(600, 80), BackColor = Color.Transparent };
        var open = Theme.MakeButton("Open"); open.Location = new Point(232, 215); open.Click += (_, _) => OpenRequested?.Invoke(selected);
        var fav = Theme.MakeButton(favs.Contains(selected.AppId) ? "★ Favorited" : "☆ Favorite", false); fav.Location = new Point(340, 215); fav.Click += (_, _) => FavoriteToggled?.Invoke(selected);
        feat.Controls.AddRange([icon, name, cat, desc, open, fav]);
        host.Controls.Add(feat); Controls.Add(host); Controls.Add(strip);
        strip.KeyDown += (_, e) => { int i = list.IndexOf(selected!); if (e.KeyCode == Keys.Right && i < list.Count - 1) selected = list[i + 1]; else if (e.KeyCode == Keys.Left && i > 0) selected = list[i - 1]; else return; Render(items, layout, favs); };
    }
}
