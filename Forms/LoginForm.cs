using TsukidenFinancePortal.Controls;
using TsukidenFinancePortal.Services;
namespace TsukidenFinancePortal.Forms;

public class LoginForm : Form
{
    readonly TextBox user = new() { Width = 390, Font = Theme.F(11), BorderStyle = BorderStyle.FixedSingle };
    readonly TextBox pass = new() { Width = 390, Font = Theme.F(11), UseSystemPasswordChar = true, BorderStyle = BorderStyle.FixedSingle };
    readonly Label error = new() { ForeColor = Color.Firebrick, AutoSize = false, Width = 390, Height = 38, Font = Theme.F(9.5f) };
    readonly Button login = Theme.MakeButton("Sign in");
    readonly ProgressBar busy = new() { Style = ProgressBarStyle.Marquee, Width = 390, Height = 6, Visible = false };

    public LoginForm(AuthService auth)
    {
        Text = "eFinance | Tsukiden Finance Portal"; Theme.ConfigurePortalWindow(this);
        BackColor = Theme.Background; FormBorderStyle = FormBorderStyle.Sizable; MaximizeBox = true; Font = Theme.F(10);

        var brand = new Panel { Dock = DockStyle.Left, Width = 360, BackColor = Theme.LightGreen, Padding = new Padding(32) };
        var brandContent = new Panel { Dock = DockStyle.Fill };
        var wordmark = new Label { Text = "eFinance", Font = Theme.F(25, FontStyle.Bold), ForeColor = Theme.Dark, AutoSize = true, Location = new Point(0, 30) };
        var department = new Label { Text = "TSUKIDEN FINANCE PORTAL", Font = Theme.F(10, FontStyle.Bold), ForeColor = Theme.Secondary, AutoSize = true, Location = new Point(2, 72) };
        var accent = new Panel { BackColor = Theme.Primary, Size = new Size(68, 5), Location = new Point(0, 126) };
        var welcome = new Label { Text = "Your eFinance\nResource Portal", Font = Theme.F(25, FontStyle.Bold), ForeColor = Theme.Text, AutoSize = false, Size = new Size(290, 104), Location = new Point(0, 160) };
        var description = new Label { Text = "A simple place to reach the applications\nand documents you need for work.", Font = Theme.F(10), ForeColor = Theme.Muted, AutoSize = false, Size = new Size(290, 74), Location = new Point(2, 278) };
        var footer = new Label { Text = "eFINANCE  ·  TSUKIDEN", Font = Theme.F(9, FontStyle.Bold), ForeColor = Theme.Secondary, AutoSize = true, Dock = DockStyle.Bottom, Padding = new Padding(0, 0, 0, 4) };
        brandContent.Controls.AddRange([wordmark, department, accent, welcome, description, footer]); brand.Controls.Add(brandContent);

        var host = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
        var card = new RoundedPanel { Size = new Size(500, 510), Radius = 18, Padding = new Padding(36), BackColor = Theme.Surface };
        var heading = new Label { Text = "Welcome to eFinance", Font = Theme.F(24, FontStyle.Bold), ForeColor = Theme.Text, AutoSize = false, Width = 420, Height = 40 };
        var sub = new Label { Text = "Sign in with your eFinance account.", Font = Theme.F(10.5f), ForeColor = Theme.Muted, AutoSize = false, Width = 420, Height = 28, Margin = new Padding(3, 2, 3, 28) };
        var show = new CheckBox { Text = "Show password", AutoSize = true, Cursor = Cursors.Hand, ForeColor = Theme.Muted, Margin = new Padding(4, 9, 0, 0) };
        show.CheckedChanged += (_, _) => pass.UseSystemPasswordChar = !show.Checked;
        var passRow = new FlowLayoutPanel { Width = 420, Height = 40, WrapContents = false, Margin = new Padding(3, 0, 3, 8) };
        passRow.Controls.AddRange([pass, show]);
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(38, 34, 38, 24), WrapContents = false, BackColor = Theme.Surface };
        flow.Controls.AddRange([heading, sub,
            new Label { Text = "Username", AutoSize = true, ForeColor = Theme.Text, Font = Theme.F(9.5f, FontStyle.Bold), Margin = new Padding(3, 0, 3, 7) }, user,
            new Label { Text = "Password", AutoSize = true, ForeColor = Theme.Text, Font = Theme.F(9.5f, FontStyle.Bold), Margin = new Padding(3, 20, 3, 7) }, passRow,
            new Panel { Width = 420, Height = 12 }, error, login, busy]);
        login.Width = 420; login.Height = 46; login.Margin = new Padding(3, 4, 3, 10);
        card.Controls.Add(flow); host.Controls.Add(card);
        void CenterCard() => card.Location = new Point(Math.Max(16, (host.ClientSize.Width - card.Width) / 2), Math.Max(12, (host.ClientSize.Height - card.Height) / 2));
        host.Resize += (_, _) => CenterCard(); CenterCard();
        Controls.Add(host); Controls.Add(brand);
        AcceptButton = login;
        login.Click += async (_, _) =>
        {
            error.Text = "";
            if (string.IsNullOrWhiteSpace(user.Text) || string.IsNullOrEmpty(pass.Text)) { error.Text = "Enter your username and password."; return; }
            login.Enabled = false; busy.Visible = true;
            try
            {
                var (ok, msg) = await auth.LoginAsync(user.Text.Trim(), pass.Text);
                if (ok) { DialogResult = DialogResult.OK; Close(); } else error.Text = msg;
            }
            catch (Exception ex)
            {
                error.Text = "Sign-in failed. See error details.";
                MessageBox.Show(this, ex.ToString(), "Login error details", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { login.Enabled = true; busy.Visible = false; pass.Clear(); }
        };
    }
}
