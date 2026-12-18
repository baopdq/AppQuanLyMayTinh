using System.Text.RegularExpressions;
using TienIchCaiWinAdminLTE.Services;
using TienIchCaiWinAdminLTE.Theme;

namespace TienIchCaiWinAdminLTE.Views;

public sealed class PerformanceOptimizationView : Panel
{
    private sealed record PowerPlan(string Guid, string Name, bool IsActive)
    {
        public override string ToString() => IsActive ? $"{Name} (đang dùng)" : Name;
    }

    private readonly ComboBox _powerPlans = new();
    private readonly TextBox _logBox = new();
    private readonly Button _applyPowerPlanButton;
    private List<FileInfo> _oldTempFiles = [];
    private long _oldTempSize;

    public PerformanceOptimizationView(AdminLtePalette palette)
    {
        Dock = DockStyle.Fill;
        BackColor = palette.ContentBg;
        Padding = new Padding(0, 4, 0, 8);

        var card = new Panel
        {
            Dock = DockStyle.Top,
            Height = 190,
            BackColor = palette.CardBg,
            Padding = new Padding(16)
        };

        var title = new Label
        {
            Dock = DockStyle.Top,
            Height = 28,
            Text = "Tối ưu hiệu năng",
            Font = new Font("Segoe UI Semibold", 11f),
            ForeColor = palette.TextPrimary
        };

        var description = new Label
        {
            Dock = DockStyle.Top,
            Height = 42,
            Text = "Các thao tác đều có xác nhận. Chỉ quét file tạm của người dùng cũ hơn 7 ngày; không tắt Defender, Windows Update hoặc dịch vụ hệ thống.",
            Font = new Font("Segoe UI", 9f),
            ForeColor = palette.TextSecondary
        };

        var powerRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 42,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = palette.CardBg,
            Padding = new Padding(0, 4, 0, 0)
        };

        var powerLabel = new Label
        {
            Text = "Chế độ nguồn:",
            AutoSize = true,
            ForeColor = palette.TextSecondary,
            Padding = new Padding(0, 7, 8, 0)
        };
        _powerPlans.DropDownStyle = ComboBoxStyle.DropDownList;
        _powerPlans.Width = 280;
        _powerPlans.Font = new Font("Segoe UI", 9f);
        _applyPowerPlanButton = CreateButton("Áp dụng chế độ đã chọn", palette.Warning);
        _applyPowerPlanButton.Click += async (_, _) => await ApplySelectedPowerPlanAsync();
        var refreshPlansButton = CreateButton("Tải lại", palette.Info);
        refreshPlansButton.Click += async (_, _) => await LoadPowerPlansAsync();
        powerRow.Controls.Add(powerLabel);
        powerRow.Controls.Add(_powerPlans);
        powerRow.Controls.Add(_applyPowerPlanButton);
        powerRow.Controls.Add(refreshPlansButton);

        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 46,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            BackColor = palette.CardBg,
            Padding = new Padding(0, 4, 0, 0)
        };

        var startupButton = CreateButton("Quản lý ứng dụng khởi động", palette.Primary);
        startupButton.Click += (_, _) => SystemCommandService.LaunchShell("ms-settings:startupapps");
        var scanButton = CreateButton("Quét file tạm cũ", palette.Success);
        scanButton.Click += async (_, _) => await ScanTempFilesAsync();
        var cleanupButton = CreateButton("Xóa file đã quét", palette.Danger);
        cleanupButton.Click += async (_, _) => await DeleteScannedTempFilesAsync();
        actions.Controls.Add(startupButton);
        actions.Controls.Add(scanButton);
        actions.Controls.Add(cleanupButton);

        card.Controls.Add(actions);
        card.Controls.Add(powerRow);
        card.Controls.Add(description);
        card.Controls.Add(title);

        _logBox.Dock = DockStyle.Fill;
        _logBox.Multiline = true;
        _logBox.ReadOnly = true;
        _logBox.ScrollBars = ScrollBars.Vertical;
        _logBox.BorderStyle = BorderStyle.FixedSingle;
        _logBox.Font = new Font("Consolas", 9f);
        _logBox.BackColor = palette.IsDark ? Color.FromArgb(20, 23, 27) : Color.FromArgb(248, 249, 250);
        _logBox.ForeColor = palette.TextPrimary;

        var logCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = palette.CardBg,
            Padding = new Padding(16)
        };
        logCard.Controls.Add(_logBox);

        Controls.Add(logCard);
        Controls.Add(card);
        _ = LoadPowerPlansAsync();
    }

    private Button CreateButton(string text, Color color)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            Height = 34,
            Margin = new Padding(0, 0, 8, 4),
            Padding = new Padding(10, 0, 10, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = color,
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 9f),
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private async Task LoadPowerPlansAsync()
    {
        var (exitCode, output) = await SystemCommandService.RunProcessAsync("powercfg", "/list", AppendLog);
        if (exitCode != 0)
        {
            AppendLog($"[LỖI] Không thể đọc power plan (mã {exitCode}).");
            return;
        }

        var plans = new List<PowerPlan>();
        foreach (Match match in Regex.Matches(
            output,
            @"(?<guid>[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})\s+\((?<name>[^)]+)\)(?<active>\s+\*)?"))
        {
            plans.Add(new PowerPlan(
                match.Groups["guid"].Value,
                match.Groups["name"].Value.Trim(),
                match.Groups["active"].Success));
        }

        _powerPlans.Items.Clear();
        foreach (var plan in plans)
            _powerPlans.Items.Add(plan);

        if (plans.Count > 0)
            _powerPlans.SelectedIndex = Math.Max(0, plans.FindIndex(plan => plan.IsActive));
        else
            AppendLog("[LƯU Ý] Không tìm thấy power plan nào trên máy.");
    }

    private async Task ApplySelectedPowerPlanAsync()
    {
        if (_powerPlans.SelectedItem is not PowerPlan plan)
        {
            AppendLog("[LƯU Ý] Hãy chọn một chế độ nguồn trước.");
            return;
        }

        if (MessageBox.Show(
            $"Áp dụng chế độ \"{plan.Name}\"? Chế độ hiệu năng cao có thể tăng điện năng tiêu thụ và giảm thời lượng pin.",
            "Xác nhận chế độ nguồn",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        var (exitCode, output) = await SystemCommandService.RunProcessAsync(
            "powercfg",
            $"/setactive {plan.Guid}",
            AppendLog);
        if (exitCode == 0)
            AppendLog($"[OK] Đã áp dụng chế độ nguồn: {plan.Name}.");
        else
            AppendLog($"[LỖI] Không thể áp dụng chế độ nguồn (mã {exitCode}).");
        if (!string.IsNullOrWhiteSpace(output))
            AppendLog(output.Trim());
        await LoadPowerPlansAsync();
    }

    private async Task ScanTempFilesAsync()
    {
        string tempPath = Path.GetFullPath(Path.GetTempPath());
        var cutoff = DateTime.UtcNow.AddDays(-7);
        AppendLog($"[>>>] Đang quét file trong {tempPath} có ngày sửa đổi trước {cutoff.ToLocalTime():dd/MM/yyyy}...");

        (_oldTempFiles, _oldTempSize) = await Task.Run(() => FindOldTempFiles(tempPath, cutoff));
        AppendLog($"[OK] Tìm thấy {_oldTempFiles.Count} file cũ, tổng dung lượng {FormatBytes(_oldTempSize)}.");
        AppendLog("Chỉ các file được liệt kê ở kết quả quét mới được xóa; thư mục và file mới hơn 7 ngày được giữ nguyên.");
    }

    private async Task DeleteScannedTempFilesAsync()
    {
        if (_oldTempFiles.Count == 0)
        {
            AppendLog("[LƯU Ý] Chưa có file nào được quét. Hãy quét trước khi xóa.");
            return;
        }

        if (MessageBox.Show(
            $"Xóa {_oldTempFiles.Count} file tạm cũ đã quét ({FormatBytes(_oldTempSize)})? File đang được sử dụng sẽ được giữ lại.",
            "Xác nhận dọn file tạm",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        var (deleted, skipped) = await Task.Run(() =>
        {
            int deletedCount = 0;
            int skippedCount = 0;
            foreach (var file in _oldTempFiles)
            {
                try
                {
                    if (File.Exists(file.FullName))
                    {
                        File.Delete(file.FullName);
                        deletedCount++;
                    }
                }
                catch (IOException) { skippedCount++; }
                catch (UnauthorizedAccessException) { skippedCount++; }
            }
            return (deletedCount, skippedCount);
        });

        AppendLog($"[OK] Đã xóa {deleted} file; bỏ qua {skipped} file đang dùng hoặc không đủ quyền.");
        _oldTempFiles = [];
        _oldTempSize = 0;
    }

    private static (List<FileInfo> Files, long TotalBytes) FindOldTempFiles(string root, DateTime cutoffUtc)
    {
        var files = new List<FileInfo>();
        long totalBytes = 0;
        var pendingDirectories = new Stack<string>();
        pendingDirectories.Push(root);

        while (pendingDirectories.Count > 0)
        {
            string directory = pendingDirectories.Pop();
            IEnumerable<string> entries;
            try
            {
                entries = Directory.EnumerateFileSystemEntries(directory).ToArray();
            }
            catch (IOException) { continue; }
            catch (UnauthorizedAccessException) { continue; }

            foreach (string entry in entries)
            {
                try
                {
                    var attributes = File.GetAttributes(entry);
                    if ((attributes & FileAttributes.ReparsePoint) != 0)
                        continue;

                    if ((attributes & FileAttributes.Directory) != 0)
                    {
                        pendingDirectories.Push(entry);
                        continue;
                    }

                    var file = new FileInfo(entry);
                    if (file.LastWriteTimeUtc <= cutoffUtc)
                    {
                        files.Add(file);
                        totalBytes += file.Length;
                    }
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        return (files, totalBytes);
    }

    private static string FormatBytes(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double size = bytes;
        int unit = 0;
        while (size >= 1024 && unit < units.Length - 1)
        {
            size /= 1024;
            unit++;
        }
        return $"{size:0.##} {units[unit]}";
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
