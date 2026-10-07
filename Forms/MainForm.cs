using System.Globalization;
using GachaProbabilityTool.Models;
using GachaProbabilityTool.Services;

namespace GachaProbabilityTool.Forms;

public sealed class MainForm : Form
{
    private readonly StatisticsService statistics = new();
    private readonly ProjectFileService files = new();
    private readonly CsvProjectService csvFiles = new();
    private readonly SettingsService settingsStore = new();
    private readonly JevApiService jev = new();
    private readonly TextBox nameBox = new() { Dock = DockStyle.Fill };
    private readonly NumericUpDown drawsBox = new() { Minimum = 0, Maximum = int.MaxValue, ThousandsSeparator = true, Width = 130 };
    private readonly DataGridView categories = new() { Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, RowHeadersVisible = false };
    private readonly DataGridView results = new() { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, RowHeadersVisible = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
    private readonly TextBox details = new() { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical };
    private readonly TextBox jevResults = new() { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical };
    private readonly Label totals = new() { AutoSize = true, ForeColor = Color.DarkSlateGray };
    private readonly Label status = new() { AutoSize = true, Text = "準備完了" };
    private readonly Button jevButton = new() { Text = "Jev判定", AutoSize = true };
    private StatisticsReport? currentReport;
    private JevAnalysisResult? lastJev;
    private JevSettings settings = new();
    private string? currentPath;
    private bool dirty;
    private bool loading;

    public MainForm()
    {
        Text = "ガチャ確率検証ツール"; Width = 1120; Height = 850; MinimumSize = new Size(800, 650);
        StartPosition = FormStartPosition.CenterScreen;
        try { settings = settingsStore.Load(); }
        catch (Exception ex) { MessageBox.Show($"API設定を読み込めません: {ex.Message}", "設定エラー"); settings.ApiUrl = "https://api.typesafe.ai/v1/systemone"; }
        BuildUi();
        AddCategory();
        loading = false; dirty = false; UpdateTitle(); UpdateTotals();
        FormClosing += (_, e) => { if (!ConfirmDiscard()) e.Cancel = true; };
    }

    private void BuildUi()
    {
        var menu = new MenuStrip();
        var fileMenu = new ToolStripMenuItem("ファイル");
        fileMenu.DropDownItems.Add("新規", null, (_, _) => NewProject());
        fileMenu.DropDownItems.Add("開く", null, async (_, _) => await OpenAsync());
        fileMenu.DropDownItems.Add("上書き保存", null, async (_, _) => await SaveAsync(false));
        fileMenu.DropDownItems.Add("名前を付けて保存", null, async (_, _) => await SaveAsync(true));
        fileMenu.DropDownItems.Add(new ToolStripSeparator());
        fileMenu.DropDownItems.Add("CSVを読み込む", null, (_, _) => ImportCsv());
        fileMenu.DropDownItems.Add("CSVへ書き出す", null, (_, _) => ExportCsv());
        fileMenu.DropDownItems.Add("終了", null, (_, _) => Close());
        var configMenu = new ToolStripMenuItem("設定");
        configMenu.DropDownItems.Add("Jev API設定", null, (_, _) => EditSettings());
        menu.Items.Add(fileMenu); menu.Items.Add(configMenu);
        MainMenuStrip = menu; Controls.Add(menu);

        categories.Columns.Add(new DataGridViewTextBoxColumn { Name = "Name", HeaderText = "名称", FillWeight = 27 });
        categories.Columns.Add(new DataGridViewTextBoxColumn { Name = "Probability", HeaderText = "設定確率 (%)", FillWeight = 17 });
        categories.Columns.Add(new DataGridViewTextBoxColumn { Name = "Count", HeaderText = "排出数", FillWeight = 13 });
        categories.Columns.Add(new DataGridViewCheckBoxColumn { Name = "Wanted", HeaderText = "欲しい", FillWeight = 12 });
        categories.Columns.Add(new DataGridViewTextBoxColumn { Name = "Group", HeaderText = "グループ", FillWeight = 22 });
        categories.CellValueChanged += (_, _) => InputChanged();
        categories.RowsAdded += (_, _) => InputChanged();
        categories.RowsRemoved += (_, _) => InputChanged();
        categories.CurrentCellDirtyStateChanged += (_, _) => { if (categories.IsCurrentCellDirty) categories.CommitEdit(DataGridViewDataErrorContexts.Commit); };
        categories.DataError += (_, e) => { e.ThrowException = false; status.Text = "カテゴリの入力値を確認してください。"; };
        nameBox.TextChanged += (_, _) => InputChanged();
        drawsBox.ValueChanged += (_, _) => InputChanged();

        results.Columns.Add("Kind", "種別"); results.Columns.Add("Name", "名称");
        results.Columns.Add("Setting", "設定"); results.Columns.Add("Observed", "実測");
        results.Columns.Add("Expected", "期待数"); results.Columns.Add("Actual", "実績");
        results.Columns.Add("Tail", "片側確率"); results.Columns.Add("Evaluation", "評価");
        results.SelectionChanged += (_, _) => ShowDetails();

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), RowCount = 8, ColumnCount = 1 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 32));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 43));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 25));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
        var header = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        header.Controls.Add(new Label { Text = "ガチャ名", AutoSize = true, Margin = new Padding(0, 7, 6, 0) });
        nameBox.Width = 380; nameBox.Dock = DockStyle.None; header.Controls.Add(nameBox);
        header.Controls.Add(new Label { Text = "総ガチャ回数", AutoSize = true, Margin = new Padding(24, 7, 6, 0) });
        header.Controls.Add(drawsBox);
        root.Controls.Add(header, 0, 0);
        root.Controls.Add(new Label { Text = "排出カテゴリ", AutoSize = true, Font = new Font(Font, FontStyle.Bold) }, 0, 1);
        root.Controls.Add(categories, 0, 2);
        var rowButtons = new FlowLayoutPanel { Dock = DockStyle.Fill };
        var add = new Button { Text = "カテゴリ追加", AutoSize = true };
        add.Click += (_, _) => AddCategory();
        var remove = new Button { Text = "カテゴリ削除", AutoSize = true };
        remove.Click += (_, _) => { if (categories.CurrentRow is not null) categories.Rows.Remove(categories.CurrentRow); };
        rowButtons.Controls.Add(add); rowButtons.Controls.Add(remove); rowButtons.Controls.Add(totals);
        root.Controls.Add(rowButtons, 0, 3);
        var actionButtons = new FlowLayoutPanel { Dock = DockStyle.Fill };
        var calculate = new Button { Text = "確率計算", AutoSize = true };
        calculate.Click += (_, _) => Calculate();
        jevButton.Click += async (_, _) => await AnalyzeAsync();
        actionButtons.Controls.Add(calculate); actionButtons.Controls.Add(jevButton);
        root.Controls.Add(actionButtons, 0, 4);

        var statisticsPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
        statisticsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70));
        statisticsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        statisticsPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
        statisticsPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        statisticsPanel.Controls.Add(new Label { Text = "統計解析（二項分布による数学的確率）", AutoSize = true, Font = new Font(Font, FontStyle.Bold) }, 0, 0);
        statisticsPanel.Controls.Add(results, 0, 1); statisticsPanel.Controls.Add(details, 1, 1);
        root.Controls.Add(statisticsPanel, 0, 5);
        var aiPanel = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2 };
        aiPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
        aiPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        aiPanel.Controls.Add(new Label { Text = "Jev AI判定（Noul値。数学的確率ではありません）", AutoSize = true, Font = new Font(Font, FontStyle.Bold) }, 0, 0);
        aiPanel.Controls.Add(jevResults, 0, 1);
        root.Controls.Add(aiPanel, 0, 6);
        root.Controls.Add(status, 0, 7);
        Controls.Add(root); root.BringToFront();
    }

    private void AddCategory() => categories.Rows.Add("", "0", "0", false, "");

    private void InputChanged()
    {
        if (loading) return;
        dirty = true; currentReport = null; lastJev = null;
        results.Rows.Clear(); details.Clear(); jevResults.Clear();
        UpdateTotals(); UpdateTitle();
    }

    private void UpdateTotals()
    {
        double probability = 0; long count = 0; bool valid = true;
        foreach (DataGridViewRow row in categories.Rows)
        {
            valid &= double.TryParse(Convert.ToString(row.Cells["Probability"].Value), NumberStyles.Float, CultureInfo.CurrentCulture, out double p) && double.IsFinite(p);
            probability += p;
            valid &= int.TryParse(Convert.ToString(row.Cells["Count"].Value), out int k);
            count += k;
        }
        bool probabilityMatches = Math.Abs(probability - 100) < 1e-7;
        bool countMatches = count == (long)drawsBox.Value;
        totals.Text = valid ? $"   設定確率合計: {probability:F2}% {(probabilityMatches ? "" : "⚠ 100%ではありません")}   排出数合計: {count} / {drawsBox.Value:N0} {(countMatches ? "" : "⚠ 一致しません")}" : "   ⚠ 確率または排出数の入力値を確認してください";
        totals.ForeColor = valid && probabilityMatches && countMatches ? Color.DarkGreen : Color.DarkOrange;
    }

    private GachaProject ReadProject()
    {
        categories.EndEdit();
        var project = new GachaProject { GachaName = nameBox.Text.Trim(), TotalDraws = (int)drawsBox.Value, LastJevAnalysis = lastJev };
        foreach (DataGridViewRow row in categories.Rows)
        {
            string name = Convert.ToString(row.Cells["Name"].Value)?.Trim() ?? "";
            if (!double.TryParse(Convert.ToString(row.Cells["Probability"].Value), NumberStyles.Float, CultureInfo.CurrentCulture, out double probability))
                throw new ArgumentException($"「{name}」の設定確率を数値で入力してください。");
            if (!int.TryParse(Convert.ToString(row.Cells["Count"].Value), out int count))
                throw new ArgumentException($"「{name}」の排出数を整数で入力してください。");
            project.Categories.Add(new GachaCategory
            {
                Name = name, ProbabilityPercent = probability, ActualCount = count,
                Wanted = row.Cells["Wanted"].Value is true, GroupName = Convert.ToString(row.Cells["Group"].Value)?.Trim() ?? ""
            });
        }
        StatisticsService.Validate(project);
        return project;
    }

    private bool Calculate()
    {
        try
        {
            currentReport = statistics.Calculate(ReadProject());
            DisplayStatistics(); status.Text = "統計計算が完了しました。";
            return true;
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "入力エラー"); return false; }
    }

    private void DisplayStatistics()
    {
        if (currentReport is null) return;
        results.Rows.Clear();
        foreach (var stat in currentReport.Categories) AddResult("カテゴリ", stat);
        if (currentReport.Wanted is not null) AddResult("欲しい対象", currentReport.Wanted);
        foreach (var stat in currentReport.Groups) AddResult("グループ", stat);
        if (results.Rows.Count > 0) { results.Rows[0].Selected = true; ShowDetails(); }
    }

    private void AddResult(string kind, CategoryStatistics stat)
    {
        int row = results.Rows.Add(kind, stat.Name, $"{stat.Probability:P3}", $"{stat.ObservedProbability:P3}",
            $"{stat.ExpectedCount:F2}", stat.ActualCount, double.IsFinite(stat.TailProbability) ? $"{stat.TailProbability:P2}" : "算出不可", stat.Evaluation);
        results.Rows[row].Tag = stat;
    }

    private void ShowDetails()
    {
        if (results.CurrentRow?.Tag is not CategoryStatistics stat) return;
        string direction = stat.ActualCount < stat.ExpectedCount ? "この結果以下" : "この結果以上";
        details.Text = $"{stat.Name}\r\n\r\n設定確率: {stat.Probability:P3}\r\n実測確率: {stat.ObservedProbability:P3}\r\n総試行数: {drawsBox.Value:N0}回\r\n期待排出数: {stat.ExpectedCount:F2}回\r\n実際の排出数: {stat.ActualCount}回\r\n期待値との差: {stat.Difference:+0.00;-0.00;0.00}回\r\n期待値との差率: {(stat.DifferenceRate.HasValue ? stat.DifferenceRate.Value.ToString("P2") : "算出不可")}\r\n{direction}になる数学的確率: {(double.IsFinite(stat.TailProbability) ? stat.TailProbability.ToString("P2") : "算出不可")}\r\n統計評価: {stat.Evaluation}";
    }

    private async Task AnalyzeAsync()
    {
        if (currentReport is null && !Calculate()) return;
        try
        {
            var project = ReadProject();
            jevButton.Enabled = false; status.Text = "Jevで解析中...";
            lastJev = await jev.AnalyzeAsync(settings, project, currentReport!);
            dirty = true; UpdateTitle(); DisplayJev(); status.Text = "Jev判定が完了しました。";
        }
        catch (Exception ex) { status.Text = "Jev判定に失敗しました。"; MessageBox.Show(this, ex.Message, "Jev APIエラー"); }
        finally { jevButton.Enabled = true; }
    }

    private void DisplayJev()
    {
        if (lastJev is null) { jevResults.Clear(); return; }
        var labels = new Dictionary<string, string>
        {
            ["overallValid"] = "全体の排出結果は妥当", ["categoryBias"] = "特定カテゴリに偏りがある",
            ["wantedUnderperforming"] = "欲しい対象が下振れ", ["topGroupNormal"] = "グループ全体は通常範囲",
            ["randomVariance"] = "偶然の範囲として説明可能", ["needMoreSamples"] = "追加試行が必要"
        };
        jevResults.Text = $"判定日時: {lastJev.CalculatedAt:yyyy-MM-dd HH:mm}\r\n" +
            string.Join("\r\n", labels.Where(pair => lastJev.Scores.ContainsKey(pair.Key))
                .Select(pair => $"{pair.Value}: {lastJev.Scores[pair.Key]:P0}"));
    }

    private void EditSettings()
    {
        using var form = new SettingsForm(settings);
        if (form.ShowDialog(this) != DialogResult.OK) return;
        try { settingsStore.Save(form.Settings); settings = form.Settings; status.Text = "Jev API設定を保存しました。"; }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "設定保存エラー"); }
    }

    private bool ConfirmDiscard()
    {
        if (!dirty) return true;
        var answer = MessageBox.Show(this, "変更内容が保存されていません。保存しますか？", "未保存の変更", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
        if (answer == DialogResult.Cancel) return false;
        if (answer == DialogResult.No) return true;
        return SaveAsync(false).GetAwaiter().GetResult();
    }

    private void NewProject()
    {
        if (!ConfirmDiscard()) return;
        loading = true; nameBox.Clear(); drawsBox.Value = 0; categories.Rows.Clear(); AddCategory();
        currentPath = null; currentReport = null; lastJev = null; results.Rows.Clear(); details.Clear(); jevResults.Clear();
        loading = false; dirty = false; UpdateTotals(); UpdateTitle(); status.Text = "新規プロジェクト";
    }

    private async Task OpenAsync()
    {
        if (!ConfirmDiscard()) return;
        using var dialog = new OpenFileDialog { Filter = "ガチャデータ (*.gacha;*.json)|*.gacha;*.json|すべてのファイル (*.*)|*.*" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var project = await files.LoadAsync(dialog.FileName);
            LoadProject(project, dialog.FileName, false);
            status.Text = "ファイルを開きました。";
        }
        catch (Exception ex) { loading = false; MessageBox.Show(this, ex.Message, "読込エラー"); }
    }

    private void ImportCsv()
    {
        if (!ConfirmDiscard()) return;
        using var dialog = new OpenFileDialog { Filter = "CSV (*.csv)|*.csv" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            LoadProject(csvFiles.Import(dialog.FileName), null, true);
            status.Text = "CSVを読み込みました。JSON形式で保存すると編集内容を保持できます。";
        }
        catch (Exception ex) { loading = false; MessageBox.Show(this, ex.Message, "CSV読込エラー"); }
    }

    private void ExportCsv()
    {
        using var dialog = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", DefaultExt = "csv", AddExtension = true };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try { csvFiles.Export(dialog.FileName, ReadProject()); status.Text = "CSVを書き出しました。"; }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "CSV書出エラー"); }
    }

    private void LoadProject(GachaProject project, string? path, bool markDirty)
    {
        loading = true;
        try
        {
            nameBox.Text = project.GachaName; drawsBox.Value = project.TotalDraws;
            categories.Rows.Clear();
            foreach (var c in project.Categories) categories.Rows.Add(c.Name, c.ProbabilityPercent, c.ActualCount, c.Wanted, c.GroupName);
            currentPath = path; lastJev = project.LastJevAnalysis;
            currentReport = statistics.Calculate(project);
        }
        finally { loading = false; }
        dirty = markDirty; UpdateTitle(); UpdateTotals(); DisplayStatistics(); DisplayJev();
    }

    private async Task<bool> SaveAsync(bool saveAs)
    {
        string? path = currentPath;
        if (saveAs || path is null)
        {
            using var dialog = new SaveFileDialog { Filter = "ガチャデータ (*.gacha)|*.gacha|JSON (*.json)|*.json", DefaultExt = "gacha", AddExtension = true };
            if (dialog.ShowDialog(this) != DialogResult.OK) return false;
            path = dialog.FileName;
        }
        try
        {
            await files.SaveAsync(path, ReadProject());
            currentPath = path; dirty = false; UpdateTitle(); status.Text = "保存しました。"; return true;
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "保存エラー"); return false; }
    }

    private void UpdateTitle() => Text = $"{(currentPath is null ? "無題" : Path.GetFileName(currentPath))}{(dirty ? " *" : "")} - ガチャ確率検証ツール";
}
