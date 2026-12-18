using TienIchCaiWinAdminLTE.Services;
using TienIchCaiWinAdminLTE.Theme;

namespace TienIchCaiWinAdminLTE.Views;

public sealed record ToolActionButton(
    string Label,
    Color AccentColor,
    Func<Action<string>, Task> Handler,
    string Description = "",
    string Group = "Thao tác",
    string Glyph = "\uE8D4"
);

public sealed class ActionConsoleView : Panel
{
    private readonly TextBox _logBox;
    private readonly DataGridView _resultGrid;
    private readonly Label _statusLabel;
    private readonly List<string> _capturedLines = new();

    public ActionConsoleView(
        AdminLtePalette palette,
        string title,
        string description,
        IReadOnlyList<ToolActionButton> actions)
    {
        Dock = DockStyle.Fill;
        BackColor = palette.ContentBg;
        Padding = new Padding(0, 4, 0, 8);

        var topCard = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = palette.CardBg,
            Padding = new Padding(16)
        };

        var lblTitle = new Label
        {
            Dock = DockStyle.Top,
            Height = 28,
            Text = title,
            Font = new Font("Segoe UI Semibold", 11f, FontStyle.Regular),
            ForeColor = palette.TextPrimary
        };

        var lblDesc = new Label
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            MaximumSize = new Size(900, 0),
            Padding = new Padding(0, 2, 0, 10),
            Text = description,
            Font = new Font("Segoe UI", 9f),
            ForeColor = palette.TextSecondary
        };

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            BackColor = palette.CardBg
        };

        foreach (var act in actions)
        {
            var btn = new Button
            {
                Text = act.Label,
                AutoSize = true,
                Height = 36,
                Padding = new Padding(14, 0, 14, 0),
                Margin = new Padding(0, 0, 8, 8),
                FlatStyle = FlatStyle.Flat,
                BackColor = act.AccentColor,
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 9f, FontStyle.Regular),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += async (_, _) =>
            {
                btn.Enabled = false;
                _capturedLines.Clear();
                _logBox.Clear();
                _resultGrid.Rows.Clear();
                _resultGrid.Columns.Clear();
                _resultGrid.Visible = false;
                _logBox.Visible = true;
                _statusLabel.Text = $"Đang thực hiện: {act.Label}...";
                try
                {
                    await act.Handler(AppendLog);
                    RenderStructuredResult();
                    _statusLabel.Text = $"Hoàn tất: {act.Label}";
                }
                catch (Exception ex)
                {
                    AppendLog($"[LỖI] {ex.Message}");
                    _statusLabel.Text = "Có lỗi xảy ra. Xem chi tiết bên dưới.";
                }
                finally
                {
                    btn.Enabled = true;
                }
            };
            flow.Controls.Add(btn);
        }

        topCard.Controls.Add(flow);
        topCard.Controls.Add(lblDesc);
        topCard.Controls.Add(lblTitle);

        var logCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = palette.CardBg,
            Padding = new Padding(14, 10, 14, 14)
        };

        _statusLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 26,
            Text = "Sẵn sàng. Chọn một tác vụ ở trên để thực thi.",
            Font = new Font("Segoe UI Semibold", 9f, FontStyle.Regular),
            ForeColor = palette.TextSecondary
        };

        _resultGrid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            BackgroundColor = palette.IsDark ? Color.FromArgb(20, 23, 27) : Color.FromArgb(248, 249, 250),
            BorderStyle = BorderStyle.FixedSingle,
            Visible = false
        };
        _resultGrid.EnableHeadersVisualStyles = false;
        _resultGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        _resultGrid.ColumnHeadersHeight = 34;
        _resultGrid.ColumnHeadersDefaultCellStyle.BackColor = palette.CardBg;
        _resultGrid.ColumnHeadersDefaultCellStyle.ForeColor = palette.TextPrimary;
        _resultGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9f, FontStyle.Regular);
        _resultGrid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
        _resultGrid.DefaultCellStyle.Font = new Font("Segoe UI", 9f);
        _resultGrid.DefaultCellStyle.BackColor = palette.IsDark ? Color.FromArgb(20, 23, 27) : Color.White;
        _resultGrid.DefaultCellStyle.ForeColor = palette.TextPrimary;

        _logBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = palette.IsDark ? Color.FromArgb(20, 23, 27) : Color.FromArgb(248, 249, 250),
            ForeColor = palette.TextPrimary,
            Font = new Font("Consolas", 9.5f)
        };

        logCard.Controls.Add(_resultGrid);
        logCard.Controls.Add(_logBox);
        logCard.Controls.Add(_statusLabel);

        var spacer = new Panel { Dock = DockStyle.Top, Height = 12, BackColor = palette.ContentBg };

        Controls.Add(logCard);
        Controls.Add(spacer);
        Controls.Add(topCard);
    }

    public void AppendLog(string line)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => AppendLog(line));
            return;
        }
        _capturedLines.Add(line);
        _logBox.AppendText(line + Environment.NewLine);
    }

    private void RenderStructuredResult()
    {
        if (TryRenderRepeatingBlocks())
            return;

        var keyValueRows = new List<(string Key, string Value)>();
        foreach (string line in _capturedLines)
        {
            int colon = line.IndexOf(':');
            if (colon <= 0)
                continue;

            string key = line[..colon].Trim();
            string value = line[(colon + 1)..].Trim();
            if (key.Length > 0)
                keyValueRows.Add((key, value));
        }

        if (keyValueRows.Count < 4)
        {
            _resultGrid.Visible = false;
            _logBox.Visible = true;
            return;
        }

        _logBox.Visible = false;
        _resultGrid.Visible = true;
        _resultGrid.Columns.Clear();
        _resultGrid.Rows.Clear();
        _resultGrid.Columns.Add("Field", "Thuộc tính");
        _resultGrid.Columns.Add("Value", "Giá trị");
        _resultGrid.Columns[0].FillWeight = 35;
        _resultGrid.Columns[1].FillWeight = 65;

        foreach (var row in keyValueRows)
        {
            int index = _resultGrid.Rows.Add();
            _resultGrid.Rows[index].Cells[0].Value = row.Key;
            _resultGrid.Rows[index].Cells[1].Value = row.Value;
        }
    }

    private bool TryRenderRepeatingBlocks()
    {
        var records = new List<Dictionary<string, string>>();
        Dictionary<string, string>? current = null;

        foreach (string line in _capturedLines)
        {
            int colon = line.IndexOf(':');
            if (colon <= 0)
                continue;

            string key = line[..colon].Trim();
            string value = line[(colon + 1)..].Trim();
            if (key.Length == 0)
                continue;

            if (key.Equals("Published Name", StringComparison.OrdinalIgnoreCase))
            {
                current = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                records.Add(current);
            }

            if (current is null)
                continue;

            if (!current.TryAdd(key, value))
                current[key] = value;
        }

        if (records.Count < 2)
            return false;

        var orderedFields = new List<string>
        {
            "Published Name", "Original Name", "Provider Name", "Class Name",
            "Class GUID", "Driver Version", "Signer Name", "Extension ID",
            "WHCP Version", "Attributes"
        };

        foreach (var record in records)
        {
            foreach (string key in record.Keys)
            {
                if (!orderedFields.Contains(key, StringComparer.OrdinalIgnoreCase))
                    orderedFields.Add(key);
            }
        }

        _logBox.Visible = false;
        _resultGrid.Visible = true;
        _resultGrid.Columns.Clear();
        _resultGrid.Rows.Clear();

        foreach (string field in orderedFields)
        {
            _resultGrid.Columns.Add(field, field);
        }

        _resultGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;
        _resultGrid.AllowUserToResizeColumns = true;
        _resultGrid.ColumnHeadersHeight = 34;

        foreach (var record in records)
        {
            int rowIndex = _resultGrid.Rows.Add();
            foreach (string field in orderedFields)
            {
                int columnIndex = _resultGrid.Columns[field].Index;
                record.TryGetValue(field, out string? value);
                _resultGrid.Rows[rowIndex].Cells[columnIndex].Value = value ?? "";
            }
        }

        return true;
    }
}
