using TsukidenFinancePortal.Controls;
using TsukidenFinancePortal.Services;
namespace TsukidenFinancePortal.Forms;

public class LoginForm : Form
{
    readonly TextBox user = new() { Width = 350, Font = Theme.F(11), BorderStyle = BorderStyle.FixedSingle }, pass = new() { Width = 300, Font = Theme.F(11), UseSystemPasswordChar = true, BorderStyle = BorderStyle.FixedSingle };
    readonly Label error = new() { ForeColor = Color.Firebrick, AutoSize = false, Width = 350, Height = 36, Font = Theme.F(9.5f) };
    readonly Button login = Theme.MakeButton("Sign in");
    readonly ProgressBar busy = new() { Style = ProgressBarStyle.Marquee, Width = 300, Height = 6, Visible = false };

    public LoginForm(AuthService auth)
    {
        Text = "Tsukiden Finance Application Portal"; Theme.ConfigurePortalWindow(this);
        BackColor = Theme.Background; FormBorderStyle = FormBorderStyle.Sizable; MaximizeBox = true; Font = Theme.F(10);
        var card = new RoundedPanel { Size = new Size(460, 480), Radius = 18, Padding = new Padding(1) };
        var logo = new Label { Text = "TSUKIDEN", Font = Theme.F(23, FontStyle.Bold), ForeColor = Theme.Primary, AutoSize = false, Width = 350, Height = 46, TextAlign = ContentAlignment.MiddleCenter };
        var sub = new Label { Text = "Finance Application Portal", ForeColor = Theme.Muted, AutoSize = false, Width = 350, Height = 24, TextAlign = ContentAlignment.MiddleCenter };
        var heading = new Label { Text = "Sign in to your account", Font = Theme.F(15, FontStyle.Bold), ForeColor = Theme.Text, AutoSize = false, Width = 350, Height = 32, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(3, 20, 3, 6) };
        var show = new CheckBox { Text = "Show password", AutoSize = true, Cursor = Cursors.Hand, ForeColor = Theme.Muted, Margin = new Padding(8, 8, 0, 0) };
        show.CheckedChanged += (_, _) => pass.UseSystemPasswordChar = !show.Checked;
        var passRow = new FlowLayoutPanel { Width = 350, Height = 38, WrapContents = false, Margin = new Padding(3, 0, 3, 4) }; passRow.Controls.AddRange([pass, show]);
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(48, 26, 48, 16), WrapContents = false };
        flow.Controls.AddRange([logo, sub, heading, new Label { Text = "Username", AutoSize = true, ForeColor = Theme.Text, Margin = new Padding(3, 12, 3, 5) }, user,
            new Label { Text = "Password", AutoSize = true, ForeColor = Theme.Text, Margin = new Padding(3, 14, 3, 5) }, passRow, error, login, busy]);
        card.Controls.Add(flow); Controls.Add(card);
        void CenterCard() => card.Location = new Point(Math.Max(0, (ClientSize.Width - card.Width) / 2), Math.Max(0, (ClientSize.Height - card.Height) / 2));
        Resize += (_, _) => CenterCard(); CenterCard();
        AcceptButton = login;
        login.Width = 350; login.Height = 44; login.Click += async (_, _) =>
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
