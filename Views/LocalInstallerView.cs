using System.ComponentModel;
using System.Diagnostics;
using TienIchCaiWinAdminLTE.Services;
using TienIchCaiWinAdminLTE.Theme;

namespace TienIchCaiWinAdminLTE.Views;

public sealed class LocalInstallerView : Panel
{
    private static readonly string[] InstallerFolders =
    [
        "Hệ điều hành",
        "Phần mềm học tập",
        "Phần mềm hỗ trợ",
        "Phần mềm Trình duyệt",
        "Phần mềm văn phòng"
    ];

    private readonly DataGridView _grid;
    private readonly TextBox _searchBox;
    private readonly TextBox _logBox;
    private List<LocalInstallerItem> _items = [];
    private List<LocalInstallerItem> _filtered = [];

    public LocalInstallerView(AdminLtePalette palette)
    {
        Dock = DockStyle.Fill;
        BackColor = palette.ContentBg;

        var topCard = new Panel
        {
            Dock = DockStyle.Top,
            Height = 110,
            BackColor = palette.CardBg,
            Padding = new Padding(16, 10, 16, 10)
        };
        var title = new Label
        {
            Dock = DockStyle.Top,
            Height = 25,
            Text = "Bộ cài trên các ổ đĩa",
            Font = new Font("Segoe UI Semibold", 11f),
            ForeColor = palette.TextPrimary
        };
        var note = new Label
        {
            Dock = DockStyle.Top,
            Height = 22,
            Text = "Ẩn tệp crack/keygen; nhấp đúp bộ cài để chạy. ZIP/7Z/RAR/ISO cần giải nén hoặc mở thủ công.",
            Font = new Font("Segoe UI", 9f),
            ForeColor = palette.TextSecondary
        };
        var bar = new Panel { Dock = DockStyle.Bottom, Height = 34, BackColor = palette.CardBg };
        _searchBox = new TextBox
        {
            Width = 300,
            Location = new Point(0, 4),
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = palette.InputBg,
            ForeColor = palette.TextPrimary,
            Font = new Font("Segoe UI", 9.5f),
            PlaceholderText = "Lọc theo tên, thư mục hoặc đường dẫn..."
        };
        _searchBox.TextChanged += (_, _) => PopulateList();

        var openButton = new Button
        {
            Text = "Mở bộ cài đã chọn",
            AutoSize = true,
            Height = 32,
            Location = new Point(312, 1),
            Padding = new Padding(12, 0, 12, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = palette.Primary,
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 9f),
            Cursor = Cursors.Hand
        };
        openButton.FlatAppearance.BorderSize = 0;
        openButton.Click += (_, _) => OpenSelectedInstaller();

        var refreshButton = new Button
        {
            Text = "Quét lại",
            AutoSize = true,
            Height = 32,
            Location = new Point(478, 1),
            Padding = new Padding(10, 0, 10, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = palette.TileBg,
            ForeColor = palette.TextPrimary,
            Font = new Font("Segoe UI", 9f),
            Cursor = Cursors.Hand
        };
        refreshButton.FlatAppearance.BorderColor = palette.TileBorder;
        refreshButton.Click += (_, _) => LoadInstallers();

        bar.Controls.Add(_searchBox);
        bar.Controls.Add(openButton);
        bar.Controls.Add(refreshButton);
        topCard.Controls.Add(bar);
        topCard.Controls.Add(note);
        topCard.Controls.Add(title);

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 280,
            BackColor = palette.ContentBg
        };
        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoGenerateColumns = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BorderStyle = BorderStyle.None,
            BackColor = palette.CardBg,
            ForeColor = palette.TextPrimary,
            Font = new Font("Segoe UI", 9f),
            GridColor = palette.CardBorder,
            BackgroundColor = palette.CardBg,
            RowTemplate = { Height = 32 }
        };
        _grid.EnableHeadersVisualStyles = false;
        _grid.ColumnHeadersHeight = 36;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = palette.TileBg;
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = palette.TextPrimary;
        _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9f);
        _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = palette.TileBg;
        _grid.DefaultCellStyle.BackColor = palette.CardBg;
        _grid.DefaultCellStyle.ForeColor = palette.TextPrimary;
        _grid.DefaultCellStyle.SelectionBackColor = palette.Primary;
        _grid.DefaultCellStyle.SelectionForeColor = Color.White;
        foreach (string folder in InstallerFolders)
        {
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = folder,
                HeaderText = folder,
                FillWeight = 20,
                MinimumWidth = 150,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
        }
        _grid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex >= 0)
                OpenInstaller(_grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Tag as LocalInstallerItem, confirm: false);
        };
        _grid.CellToolTipTextNeeded += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex >= 0
                && _grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Tag is LocalInstallerItem item)
            {
                e.ToolTipText = item.FullPath;
            }
        };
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

        split.Panel1.Padding = new Padding(0, 10, 0, 4);
        split.Panel1.Controls.Add(_grid);
        split.Panel2.Padding = new Padding(0, 4, 0, 0);
        split.Panel2.Controls.Add(_logBox);
        Controls.Add(split);
        Controls.Add(topCard);

        LoadInstallers();
    }

    private void LoadInstallers()
    {
        try
        {
            _items = LocalInstallerCatalog.Discover().ToList();
            PopulateList();
            int visibleCount = _items.Count(item =>
                InstallerFolders.Contains(item.Category, StringComparer.OrdinalIgnoreCase));
            AppendLog(visibleCount == 0
                ? "[LƯU Ý] Không tìm thấy bộ cài trong 5 thư mục đang hiển thị."
                : $"[OK] Tìm thấy {visibleCount} tệp cài đặt hoặc gói lưu trữ trong 5 thư mục.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            AppendLog($"[LỖI] Không thể quét bộ cài: {ex.Message}");
        }
    }

    private void PopulateList()
    {
        string query = _searchBox.Text.Trim();
        _filtered = _items
            .Where(item =>
                InstallerFolders.Contains(item.Category, StringComparer.OrdinalIgnoreCase)
                && (string.IsNullOrEmpty(query)
                    || item.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
                    || item.Category.Contains(query, StringComparison.OrdinalIgnoreCase)
                    || item.FullPath.Contains(query, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        _grid.Rows.Clear();
        var itemsByFolder = InstallerFolders.ToDictionary(
            folder => folder,
            _ => new List<LocalInstallerItem>(),
            StringComparer.OrdinalIgnoreCase);
        foreach (var item in _filtered)
            itemsByFolder[item.Category].Add(item);

        int rowCount = itemsByFolder.Values.Max(items => items.Count);
        for (int row = 0; row < rowCount; row++)
        {
            int rowIndex = _grid.Rows.Add();
            for (int column = 0; column < InstallerFolders.Length; column++)
            {
                var folderItems = itemsByFolder[InstallerFolders[column]];
                if (row >= folderItems.Count)
                    continue;

                var item = folderItems[row];
                var cell = _grid.Rows[rowIndex].Cells[column];
                cell.Value = item.Name;
                cell.Tag = item;
            }
        }
    }

    private void OpenSelectedInstaller()
    {
        OpenInstaller(_grid.CurrentCell?.Tag as LocalInstallerItem, confirm: true);
    }

    private void OpenInstaller(LocalInstallerItem? item, bool confirm)
    {
        if (item is null)
        {
            MessageBox.Show(this, "Vui lòng chọn một bộ cài.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (confirm && MessageBox.Show(
                this,
                $"Mở tệp sau?\n\n{item.FullPath}\n\nChỉ tiếp tục nếu bạn tin cậy tệp này và có quyền sử dụng phần mềm.",
                "Xác nhận mở bộ cài",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning) != DialogResult.Yes)
        {
            AppendLog($"[ĐÃ HỦY] {item.FullPath}");
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = item.FullPath,
                UseShellExecute = true
            });
            AppendLog($">>> Đã mở: {item.FullPath}");
            if (item.IsArchive)
                AppendLog("[LƯU Ý] Đây là gói lưu trữ/ISO; cần giải nén hoặc mở thủ công rồi quét lại thư mục.");
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or FileNotFoundException or IOException)
        {
            AppendLog($"[LỖI] Không thể mở {item.FullPath}: {ex.Message}");
            MessageBox.Show(this, ex.Message, "Không thể mở bộ cài", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void AppendLog(string line)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => AppendLog(line));
            return;
        }

        _logBox.AppendText(line + Environment.NewLine);
    }

}
