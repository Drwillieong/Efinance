using TsukidenFinancePortal.Controls;
using TsukidenFinancePortal.Services;
namespace TsukidenFinancePortal.Forms;

public class LoginForm : Form
{
    readonly TextBox user = new() { Width = 300, Font = Theme.F(11) }, pass = new() { Width = 260, Font = Theme.F(11), UseSystemPasswordChar = true };
    readonly Label error = new() { ForeColor = Color.Firebrick, AutoSize = false, Width = 300, Height = 36, Font = Theme.F(9.5f) };
    readonly Button login = Theme.MakeButton("Sign in");
    readonly ProgressBar busy = new() { Style = ProgressBarStyle.Marquee, Width = 300, Height = 6, Visible = false };

    public LoginForm(AuthService auth)
    {
        Text = "Tsukiden Finance Application Portal"; StartPosition = FormStartPosition.CenterScreen; ClientSize = new Size(420, 520);
        BackColor = Theme.Background; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; Font = Theme.F(10);
        var card = new RoundedPanel { Location = new Point(30, 30), Size = new Size(360, 460), Radius = 16 };
        var logo = new Label { Text = "TSUKIDEN", Font = Theme.F(22, FontStyle.Bold), ForeColor = Theme.Primary, AutoSize = false, Width = 300, Height = 44, TextAlign = ContentAlignment.MiddleCenter };
        var sub = new Label { Text = "Finance Application Portal", ForeColor = Theme.Muted, AutoSize = false, Width = 300, Height = 24, TextAlign = ContentAlignment.MiddleCenter };
        var show = new CheckBox { Text = "Show", AutoSize = true, Cursor = Cursors.Hand };
        show.CheckedChanged += (_, _) => pass.UseSystemPasswordChar = !show.Checked;
        var passRow = new FlowLayoutPanel { Width = 320, Height = 34, WrapContents = false }; passRow.Controls.AddRange([pass, show]);
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(30, 28, 30, 10), WrapContents = false };
        flow.Controls.AddRange([logo, sub, new Label { Text = "Username", AutoSize = true, Margin = new Padding(3, 20, 3, 3) }, user,
            new Label { Text = "Password", AutoSize = true, Margin = new Padding(3, 12, 3, 3) }, passRow, error, login, busy]);
        card.Controls.Add(flow); Controls.Add(card);
        AcceptButton = login;
        login.Width = 300; login.Click += async (_, _) =>
        {
            error.Text = "";
            if (string.IsNullOrWhiteSpace(user.Text) || string.IsNullOrEmpty(pass.Text)) { error.Text = "Enter your username and password."; return; }
            login.Enabled = false; busy.Visible = true;
            try
            {
                var (ok, msg) = await auth.LoginAsync(user.Text.Trim(), pass.Text);
                if (ok) { DialogResult = DialogResult.OK; Close(); } else error.Text = msg;
            }
            catch (Exception) { error.Text = "Unable to reach the database."; }
            finally { login.Enabled = true; busy.Visible = false; pass.Clear(); }
        };
    }
}
