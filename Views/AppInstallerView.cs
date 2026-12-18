using TienIchCaiWinAdminLTE.Data;
using TienIchCaiWinAdminLTE.Services;
using TienIchCaiWinAdminLTE.Theme;

namespace TienIchCaiWinAdminLTE.Views;

public sealed class AppInstallerView : Panel
{
    private readonly AdminLtePalette _palette;
    private readonly List<AppPackageItem> _items;
    private readonly bool _isUrlStore;
    private readonly CheckedListBox _listBox;
    private readonly TextBox _logBox;
    private readonly TextBox _searchBox;
    private readonly Button _btnInstall;
    private List<AppPackageItem> _filtered = new();

    public AppInstallerView(AdminLtePalette palette, string storeGroup, string title, string subtitle)
    {
        _palette = palette;
        _isUrlStore = storeGroup is "iso" or "irst";
        _items = AppCatalogData.Packages.Where(p => p.StoreGroup == storeGroup).ToList();

        Dock = DockStyle.Fill;
        BackColor = palette.ContentBg;

        var topCard = new Panel
        {
            Dock = DockStyle.Top,
            Height = 98,
            BackColor = palette.CardBg,
            Padding = new Padding(16, 12, 16, 12)
        };

        var lblTitle = new Label
        {
            Dock = DockStyle.Top,
            Height = 26,
            Text = title,
            Font = new Font("Segoe UI Semibold", 11f, FontStyle.Regular),
            ForeColor = palette.TextPrimary
        };

        var lblSub = new Label
        {
            Dock = DockStyle.Top,
            Height = 22,
            Text = subtitle,
            Font = new Font("Segoe UI", 9f),
            ForeColor = palette.TextSecondary
        };

        var bar = new Panel { Dock = DockStyle.Bottom, Height = 34, BackColor = palette.CardBg };

        _searchBox = new TextBox
        {
            Width = 260,
            Location = new Point(0, 4),
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = palette.InputBg,
            ForeColor = palette.TextPrimary,
            Font = new Font("Segoe UI", 9.5f),
            PlaceholderText = "Lọc nhanh ứng dụng..."
        };
        _searchBox.TextChanged += (_, _) => PopulateList();

        _btnInstall = new Button
        {
            Text = _isUrlStore
                ? "Mở trang tải đã chọn"
                : storeGroup == "office"
                    ? "Cài Office đã chọn"
                    : "Cài đặt đã chọn (Winget)",
            AutoSize = true,
            Height = 32,
            Location = new Point(272, 1),
            Padding = new Padding(12, 0, 12, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = palette.Primary,
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 9f, FontStyle.Regular),
            Cursor = Cursors.Hand
        };
        _btnInstall.FlatAppearance.BorderSize = 0;
        _btnInstall.Click += async (_, _) => await ExecuteSelectedAsync();

        var btnSelectAll = new Button
        {
            Text = "Chọn tất cả",
            AutoSize = true,
            Height = 32,
            Location = new Point(468, 1),
            Padding = new Padding(10, 0, 10, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = palette.TileBg,
            ForeColor = palette.TextPrimary,
            Font = new Font("Segoe UI", 9f),
            Cursor = Cursors.Hand
        };
        btnSelectAll.FlatAppearance.BorderColor = palette.TileBorder;
        btnSelectAll.Click += (_, _) =>
        {
            bool anyUnchecked = false;
            for (int i = 0; i < _listBox.Items.Count; i++)
                if (!_listBox.GetItemChecked(i)) { anyUnchecked = true; break; }
            for (int i = 0; i < _listBox.Items.Count; i++)
                _listBox.SetItemChecked(i, anyUnchecked);
        };

        bar.Controls.Add(_searchBox);
        bar.Controls.Add(_btnInstall);
        bar.Controls.Add(btnSelectAll);

        topCard.Controls.Add(bar);
        topCard.Controls.Add(lblSub);
        topCard.Controls.Add(lblTitle);

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 280,
            BackColor = palette.ContentBg
        };

        _listBox = new CheckedListBox
        {
            Dock = DockStyle.Fill,
            CheckOnClick = true,
            BorderStyle = BorderStyle.None,
            BackColor = palette.CardBg,
            ForeColor = palette.TextPrimary,
            Font = new Font("Segoe UI", 10f),
            IntegralHeight = false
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
            Font = new Font("Consolas", 9.5f),
            Text = _isUrlStore
                ? "Chọn gói ISO/Driver ở trên rồi nhấn 'Mở trang tải đã chọn' để mở trang tải chính thức." + Environment.NewLine
                : storeGroup == "office"
                    ? "Microsoft 365 cài qua Winget. Office LTSC cần cài Office Tool Plus trước, sau đó chọn phiên bản trong công cụ." + Environment.NewLine
                    : "Chọn các phần mềm cần cài đặt ở trên rồi nhấn 'Cài đặt đã chọn (Winget)'." + Environment.NewLine
        };

        split.Panel1.Padding = new Padding(0, 10, 0, 4);
        split.Panel1.Controls.Add(_listBox);
        split.Panel2.Padding = new Padding(0, 4, 0, 0);
        split.Panel2.Controls.Add(_logBox);

        Controls.Add(split);
        Controls.Add(topCard);

        PopulateList();
    }

    private void PopulateList()
    {
        string q = _searchBox.Text.Trim();
        _filtered = _items
            .Where(i => string.IsNullOrEmpty(q) ||
                        i.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                        i.Category.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                        i.Description.Contains(q, StringComparison.OrdinalIgnoreCase))
            .ToList();

        _listBox.Items.Clear();
        foreach (var item in _filtered)
        {
            _listBox.Items.Add($"{item.Name}  [{item.Category} • {item.Version}] — {item.Description}");
        }
    }

    private async Task ExecuteSelectedAsync()
    {
        var selected = new List<AppPackageItem>();
        for (int i = 0; i < _listBox.CheckedIndices.Count; i++)
        {
            int idx = _listBox.CheckedIndices[i];
            if (idx >= 0 && idx < _filtered.Count)
            {
                selected.Add(_filtered[idx]);
            }
        }

        if (selected.Count == 0)
        {
            MessageBox.Show(this, "Vui lòng tích chọn ít nhất một mục.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        bool installingOfficeTool = selected.Any(item =>
            string.Equals(item.WingetId, "Yerong.OfficeToolPlus", StringComparison.OrdinalIgnoreCase));
        if (installingOfficeTool && SystemCommandService.IsAdministrator())
        {
            const string message = "Office Tool Plus được cài theo phạm vi người dùng. Hãy đóng ứng dụng này rồi mở lại bình thường, không chọn “Run as administrator”, sau đó thử lại.";
            AppendLog($"[LỖI] {message}");
            MessageBox.Show(this, message, "Không thể cài Office Tool Plus khi đang chạy quyền Administrator", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_isUrlStore)
        {
            foreach (var item in selected)
            {
                AppendLog($">>> Mở liên kết chính thức: {item.Name} -> {item.WingetId}");
                SystemCommandService.LaunchShell(item.WingetId);
            }
            return;
        }

        _btnInstall.Enabled = false;
        try
        {
            foreach (var item in selected)
            {
                string? localInstaller = LocalInstallerCatalog.FindPreferredInstaller(item.WingetId);
                if (localInstaller is not null)
                {
                    var confirmLocal = MessageBox.Show(
                        this,
                        $"Mở bộ cài có sẵn trên ổ đĩa?\n\n{localInstaller}\n\nChỉ tiếp tục nếu bạn tin cậy tệp này và có quyền sử dụng phần mềm.",
                        "Xác nhận mở bộ cài cục bộ",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning);
                    if (confirmLocal == DialogResult.Yes)
                    {
                        AppendLog($">>> Mở bộ cài cục bộ: {localInstaller}");
                        SystemCommandService.LaunchShell(localInstaller);
                    }
                    else
                    {
                        AppendLog($"[ĐÃ HỦY] Không mở bộ cài cục bộ cho {item.Name}.");
                    }
                    continue;
                }

                AppendLog($">>> Đang cài đặt: {item.Name} ({item.WingetId})...");
                string scopeArgument = string.Equals(
                    item.WingetId,
                    "Yerong.OfficeToolPlus",
                    StringComparison.OrdinalIgnoreCase)
                    ? "--scope user "
                    : string.Empty;
                var (code, _) = await SystemCommandService.RunProcessAsync(
                    "winget",
                    $"install --id {item.WingetId} -e {scopeArgument}--accept-package-agreements --accept-source-agreements",
                    AppendLog);
                if (code == 0)
                {
                    AppendLog($"[OK] Đã cài đặt xong {item.Name}.");
                    if (string.Equals(item.WingetId, "Yerong.OfficeToolPlus", StringComparison.OrdinalIgnoreCase))
                        AppendLog("[BƯỚC TIẾP] Đây là công cụ triển khai Office, chưa phải bộ Office. Mở Office Tool Plus, chọn phiên bản cần cài và dùng giấy phép hợp lệ.");
                }
                else
                {
                    AppendLog($"[LƯU Ý] {item.Name} kết thúc với mã {code}.");
                }
            }
        }
        finally
        {
            _btnInstall.Enabled = true;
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
