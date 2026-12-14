namespace TsukidenFinancePortal.Controls;

public enum DialogKind { Info, Warning, Error, Question }

/// <summary>Consistent, themed replacement for MessageBox.</summary>
public static class Dialogs
{
    public static void Info(IWin32Window? owner, string msg, string title = "Notice") => Show(owner, title, msg, DialogKind.Info, false);
    public static void Warn(IWin32Window? owner, string msg, string title = "Please check") => Show(owner, title, msg, DialogKind.Warning, false);
    public static void Error(IWin32Window? owner, string msg, string title = "Something went wrong") => Show(owner, title, msg, DialogKind.Error, false);

    /// <summary>Returns true when the user confirms.</summary>
    public static bool Confirm(IWin32Window? owner, string msg, string title = "Confirm", string yes = "Yes", bool danger = false) =>
        Show(owner, title, msg, danger ? DialogKind.Error : DialogKind.Question, true, yes);

    static bool Show(IWin32Window? owner, string title, string msg, DialogKind kind, bool confirm, string yes = "OK")
    {
        var accent = kind switch { DialogKind.Error => Theme.Danger, DialogKind.Warning => Theme.Warning, _ => Theme.Primary };
        using var f = new Form
        {
            FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.CenterParent, ShowInTaskbar = false,
            BackColor = Theme.Surface, Font = Theme.F(10), AutoScaleMode = AutoScaleMode.Dpi, ClientSize = new Size(440, 120)
        };
        f.Paint += (_, e) => { using var p = new Pen(Theme.Border); e.Graphics.DrawRectangle(p, 0, 0, f.Width - 1, f.Height - 1); };

        var stripe = new Panel { Dock = DockStyle.Left, Width = 6, BackColor = accent };
        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(Theme.S5, Theme.S5, Theme.S5, Theme.S4), AutoSize = true };
        body.Controls.Add(new Label { Text = title, Font = Theme.F(13, FontStyle.Bold), ForeColor = Theme.Text, AutoSize = true, Margin = new Padding(0, 0, 0, Theme.S2) });
        body.Controls.Add(new Label { Text = msg, ForeColor = Theme.Muted, AutoSize = true, MaximumSize = new Size(380, 0), Margin = new Padding(0, 0, 0, Theme.S4) });

        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill, AutoSize = true, WrapContents = false };
        var ok = Theme.MakeButton(confirm ? yes : "OK", true, kind == DialogKind.Error && confirm);
        ok.DialogResult = DialogResult.OK; ok.Margin = new Padding(Theme.S2, 0, 0, 0);
        buttons.Controls.Add(ok);
        if (confirm)
        {
            var no = Theme.MakeButton("Cancel", false); no.DialogResult = DialogResult.Cancel; no.Margin = new Padding(0);
            buttons.Controls.Add(no); f.CancelButton = no;
        }
        body.Controls.Add(buttons);
        f.AcceptButton = ok;

        f.Controls.Add(body); f.Controls.Add(stripe);
        f.ClientSize = new Size(440, body.GetPreferredSize(new Size(434, 0)).Height + 4);
        return f.ShowDialog(owner) == DialogResult.OK;
    }
}