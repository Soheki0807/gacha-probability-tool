using GachaProbabilityTool.Models;
using GachaProbabilityTool.Services;

namespace GachaProbabilityTool.Forms;

public sealed class SettingsForm : Form
{
    private readonly TextBox urlBox = new() { Dock = DockStyle.Fill };
    private readonly TextBox keyBox = new() { Dock = DockStyle.Fill, UseSystemPasswordChar = true };
    private readonly Button testButton = new() { Text = "接続テスト", AutoSize = true };
    private readonly Label status = new() { AutoSize = true, ForeColor = Color.DarkSlateGray };
    public JevSettings Settings { get; private set; }

    public SettingsForm(JevSettings settings)
    {
        Settings = settings;
        Text = "Jev API設定";
        Width = 620; Height = 250; StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 2, RowCount = 4 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(new Label { Text = "API URL", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        layout.Controls.Add(urlBox, 1, 0);
        layout.Controls.Add(new Label { Text = "API Key", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
        var keyPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
        keyBox.Width = 365;
        var reveal = new CheckBox { Text = "表示", AutoSize = true };
        reveal.CheckedChanged += (_, _) => keyBox.UseSystemPasswordChar = !reveal.Checked;
        keyPanel.Controls.Add(keyBox); keyPanel.Controls.Add(reveal);
        layout.Controls.Add(keyPanel, 1, 1);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var cancel = new Button { Text = "キャンセル", AutoSize = true, DialogResult = DialogResult.Cancel };
        var save = new Button { Text = "保存", AutoSize = true };
        save.Click += (_, _) =>
        {
            if (!Uri.TryCreate(urlBox.Text.Trim(), UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            { MessageBox.Show(this, "API URLには有効なHTTPS URLを設定してください。", "入力エラー"); return; }
            Settings = new JevSettings { ApiUrl = urlBox.Text.Trim(), ApiKey = keyBox.Text.Trim() };
            DialogResult = DialogResult.OK;
        };
        testButton.Click += async (_, _) =>
        {
            testButton.Enabled = false; status.Text = "接続中...";
            try
            {
                await new JevApiService().TestConnectionAsync(new JevSettings { ApiUrl = urlBox.Text.Trim(), ApiKey = keyBox.Text.Trim() });
                status.Text = "Jev APIへの接続に成功しました。";
            }
            catch (Exception ex) { status.Text = "接続失敗"; MessageBox.Show(this, ex.Message, "接続テスト"); }
            finally { testButton.Enabled = true; }
        };
        buttons.Controls.Add(cancel); buttons.Controls.Add(save); buttons.Controls.Add(testButton);
        layout.Controls.Add(buttons, 1, 2);
        layout.Controls.Add(status, 1, 3);
        Controls.Add(layout);
        urlBox.Text = settings.ApiUrl; keyBox.Text = settings.ApiKey;
        AcceptButton = save; CancelButton = cancel;
    }
}
