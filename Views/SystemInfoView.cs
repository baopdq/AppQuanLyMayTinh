using TienIchCaiWinAdminLTE.Services;
using TienIchCaiWinAdminLTE.Theme;

namespace TienIchCaiWinAdminLTE.Views;

public sealed class SystemInfoView : Panel
{
    private readonly AdminLtePalette _palette;
    private readonly TableLayoutPanel _infoGrid;
    private readonly Label _lblStatus;
    private readonly Label _lblPerformanceStatus;
    private readonly LiveMetricChart _cpuChart;
    private readonly LiveMetricChart _memoryChart;
    private readonly LiveMetricChart _networkChart;
    private readonly TableLayoutPanel _performanceGrid;
    private readonly Dictionary<string, LiveMetricChart> _driveCharts = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, LiveMetricChart> _gpuCharts = new(StringComparer.OrdinalIgnoreCase);
    private readonly SystemPerformanceMonitor _performanceMonitor = new();
    private readonly System.Windows.Forms.Timer _performanceTimer;

    public SystemInfoView(AdminLtePalette palette)
    {
        _palette = palette;
        Dock = DockStyle.Fill;
        AutoScroll = true;
        Padding = new Padding(0, 4, 0, 12);
        BackColor = palette.ContentBg;

        var card = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = palette.CardBg,
            Padding = new Padding(18)
        };

        var header = new Label
        {
            Dock = DockStyle.Top,
            Height = 36,
            Text = "Thông số phần cứng & Hệ điều hành",
            Font = new Font("Segoe UI Semibold", 11f, FontStyle.Regular),
            ForeColor = palette.TextPrimary
        };

        _lblStatus = new Label
        {
            Dock = DockStyle.Top,
            Height = 24,
            Text = "Đang quét thông tin hệ thống...",
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = palette.TextSecondary
        };

        _lblPerformanceStatus = new Label
        {
            Dock = DockStyle.Top,
            Height = 22,
            Text = "Đang khởi tạo biểu đồ hiệu năng...",
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = palette.TextSecondary
        };

        var performanceTitle = new Label
        {
            Dock = DockStyle.Top,
            Height = 28,
            Text = "Hiệu năng thời gian thực",
            Font = new Font("Segoe UI Semibold", 10f),
            ForeColor = palette.TextPrimary
        };

        _performanceGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 480,
            ColumnCount = 2,
            RowCount = 2,
            BackColor = palette.CardBg,
            Padding = new Padding(0, 2, 0, 6)
        };
        _performanceGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _performanceGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _performanceGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        _performanceGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        _cpuChart = new LiveMetricChart(palette, "CPU", palette.Primary);
        _memoryChart = new LiveMetricChart(palette, "Bộ nhớ", palette.Success);
        _networkChart = new LiveMetricChart(palette, "Mạng • tổng Mbps", palette.Info, null);
        _performanceGrid.Controls.Add(_cpuChart, 0, 0);
        _performanceGrid.Controls.Add(_memoryChart, 1, 0);
        _performanceGrid.Controls.Add(_networkChart, 0, 1);

        _infoGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            BackColor = palette.CardBg,
            Margin = new Padding(0, 8, 0, 12)
        };
        _infoGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
        _infoGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var actionsBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 46,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 8, 0, 0),
            BackColor = palette.CardBg
        };

        actionsBar.Controls.Add(CreateBtn("Làm mới", palette.Primary, async () => await LoadInfoAsync()));
        actionsBar.Controls.Add(CreateBtn("Mở dxdiag", palette.Info, () => SystemCommandService.LaunchShell("dxdiag")));
        actionsBar.Controls.Add(CreateBtn("Mở msinfo32", palette.Info, () => SystemCommandService.LaunchShell("msinfo32")));
        actionsBar.Controls.Add(CreateBtn("Device Manager", palette.Success, () => SystemCommandService.LaunchShell("devmgmt.msc")));

        card.Controls.Add(actionsBar);
        card.Controls.Add(_infoGrid);
        card.Controls.Add(_performanceGrid);
        card.Controls.Add(performanceTitle);
        card.Controls.Add(_lblPerformanceStatus);
        card.Controls.Add(_lblStatus);
        card.Controls.Add(header);
        Controls.Add(card);

        _performanceTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        _performanceTimer.Tick += (_, _) => UpdatePerformanceCharts();
        _performanceTimer.Start();
        Disposed += (_, _) =>
        {
            _performanceTimer.Dispose();
            _performanceMonitor.Dispose();
        };
        UpdatePerformanceCharts();
        _ = LoadInfoAsync();
    }

    private Button CreateBtn(string text, Color bg, Action onClick)
    {
        var btn = new Button
        {
            Text = text,
            AutoSize = true,
            Height = 34,
            Padding = new Padding(12, 0, 12, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = bg,
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 9f, FontStyle.Regular),
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 0, 8, 0)
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.Click += (_, _) => onClick();
        return btn;
    }

    private async Task LoadInfoAsync()
    {
        _lblStatus.Text = "Đang đọc thông tin hệ thống...";
        var info = await SystemCommandService.GetHardwareInfoAsync();

        _infoGrid.SuspendLayout();
        _infoGrid.Controls.Clear();
        _infoGrid.RowStyles.Clear();

        var rows = new (string Key, string Value)[]
        {
            ("Tên máy tính", info.ComputerName),
            ("Người dùng", info.UserName),
            ("Quyền hiện tại", info.IsAdmin ? "Administrator (Đầy đủ quyền)" : "Standard User (Một số tác vụ cần Run as Admin)"),
            ("Hệ điều hành", info.OsVersion),
            ("Kiến trúc", info.Architecture),
            ("Chuẩn Boot", info.BiosMode),
            ("Vi xử lý (CPU)", info.CpuName),
            ("Bộ nhớ (RAM)", info.RamTotal),
            ("Card đồ họa (tất cả GPU)", info.GpuSummary),
            ("Ổ đĩa cứng", info.DiskSummary)
        };

        _infoGrid.RowCount = rows.Length;
        for (int i = 0; i < rows.Length; i++)
        {
            _infoGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var k = new Label
            {
                Text = rows[i].Key,
                AutoSize = true,
                Padding = new Padding(4, 6, 8, 6),
                Font = new Font("Segoe UI Semibold", 9f, FontStyle.Regular),
                ForeColor = _palette.TextSecondary
            };
            var v = new Label
            {
                Text = rows[i].Value,
                AutoSize = true,
                MaximumSize = new Size(700, 0),
                Padding = new Padding(4, 6, 4, 6),
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = _palette.TextPrimary
            };
            _infoGrid.Controls.Add(k, 0, i);
            _infoGrid.Controls.Add(v, 1, i);
        }

        _infoGrid.ResumeLayout(true);
        _lblStatus.Text = "Đã cập nhật thông tin phần cứng & hệ điều hành.";
    }

    private void UpdatePerformanceCharts()
    {
        try
        {
            SystemPerformanceSample sample = _performanceMonitor.Capture();
            _cpuChart.AddSample(
                sample.CpuPercent,
                sample.CpuPercent is double cpu ? $"{cpu:F0}%" : "Đang lấy mẫu...");
            _memoryChart.AddSample(
                sample.MemoryPercent,
                sample.MemoryPercent is double memoryPercent
                    && sample.UsedMemoryGb is double usedMemory
                    && sample.TotalMemoryGb is double totalMemory
                    ? $"{memoryPercent:F0}%  •  {usedMemory:F1}/{totalMemory:F1} GB"
                    : "Không khả dụng");

            double? totalNetworkMbps = null;
            string networkText = "Đang lấy mẫu...";
            if (sample.ReceiveMegabitsPerSecond is double receiveMbps
                && sample.SendMegabitsPerSecond is double sendMbps)
            {
                totalNetworkMbps = receiveMbps + sendMbps;
                networkText = $"↓ {receiveMbps:F1}  ↑ {sendMbps:F1} Mbps";
            }
            _networkChart.AddSample(totalNetworkMbps, networkText);

            EnsureMetricCharts(sample.Gpus, sample.Drives);
            foreach (GpuPerformanceSample gpu in sample.Gpus)
            {
                if (_gpuCharts.TryGetValue(gpu.Id, out LiveMetricChart? chart))
                {
                    chart.AddSample(
                        gpu.UsagePercent,
                        gpu.UsagePercent is double usage ? $"{usage:F0}%" : gpu.Error ?? "Đang lấy mẫu...");
                }
            }

            foreach (DrivePerformanceSample drive in sample.Drives)
            {
                if (_driveCharts.TryGetValue(drive.Name, out LiveMetricChart? chart))
                {
                    chart.AddSample(
                        drive.ActivityPercent,
                        $"{drive.ActivityPercent:F0}% đang làm việc");
                }
            }

            _lblPerformanceStatus.Text =
                $"Đang cập nhật mỗi giây • {sample.Gpus.Count} GPU • {sample.Drives.Count} ổ • biểu đồ giữ tối đa 60 mẫu."
                + (_performanceMonitor.GpuError is null ? string.Empty : $" GPU: {_performanceMonitor.GpuError}");
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or UnauthorizedAccessException)
        {
            _lblPerformanceStatus.Text = $"Không thể đọc số liệu hiệu năng: {ex.Message}";
        }
    }

    private void EnsureMetricCharts(
        IReadOnlyList<GpuPerformanceSample> gpus,
        IReadOnlyList<DrivePerformanceSample> drives)
    {
        string[] requestedGpus = gpus
            .Select(gpu => gpu.Id)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(id => id, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        string[] requestedDrives = drives
            .Select(drive => drive.Name)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (requestedGpus.SequenceEqual(
                _gpuCharts.Keys.OrderBy(id => id, StringComparer.OrdinalIgnoreCase),
                StringComparer.OrdinalIgnoreCase)
            && requestedDrives.SequenceEqual(
                _driveCharts.Keys.OrderBy(name => name, StringComparer.OrdinalIgnoreCase),
                StringComparer.OrdinalIgnoreCase))
        {
            return;
        }

        _performanceGrid.SuspendLayout();
        foreach (LiveMetricChart chart in _driveCharts.Values)
            chart.Dispose();
        foreach (LiveMetricChart chart in _gpuCharts.Values)
            chart.Dispose();
        _driveCharts.Clear();
        _gpuCharts.Clear();
        _performanceGrid.Controls.Clear();

        var charts = new List<LiveMetricChart> { _cpuChart, _memoryChart, _networkChart };
        Color[] driveColors = [_palette.Warning, _palette.Info, _palette.Primary, _palette.Success];
        Color[] gpuColors = [_palette.Danger, _palette.Primary, _palette.Info, _palette.Warning];
        for (int i = 0; i < gpus.Count; i++)
        {
            GpuPerformanceSample gpu = gpus[i];
            var chart = new LiveMetricChart(
                _palette,
                $"GPU • {gpu.Name}",
                gpuColors[i % gpuColors.Length]);
            _gpuCharts.Add(gpu.Id, chart);
            charts.Add(chart);
        }

        for (int i = 0; i < requestedDrives.Length; i++)
        {
            string driveName = requestedDrives[i];
            var chart = new LiveMetricChart(
                _palette,
                $"Ổ {driveName} • hoạt động",
                driveColors[i % driveColors.Length]);
            _driveCharts.Add(driveName, chart);
            charts.Add(chart);
        }

        int rowCount = (charts.Count + 1) / 2;
        _performanceGrid.RowCount = rowCount;
        _performanceGrid.Height = rowCount * 240;
        _performanceGrid.RowStyles.Clear();
        for (int row = 0; row < rowCount; row++)
            _performanceGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / rowCount));

        for (int i = 0; i < charts.Count; i++)
            _performanceGrid.Controls.Add(charts[i], i % 2, i / 2);

        _performanceGrid.ResumeLayout(true);
    }
}
