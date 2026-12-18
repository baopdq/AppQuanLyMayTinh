using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using TienIchCaiWinAdminLTE.Services;
using TienIchCaiWinAdminLTE.Theme;

namespace TienIchCaiWinAdminLTE.Views;

public sealed class PcSpeedupView : Panel
{
    private sealed record CleanupCategory(
        string Id,
        string Name,
        string Description,
        bool DefaultChecked,
        Func<string[]> GetPaths,
        bool IsRecycleBin = false);

    private sealed record SystemTweakItem(
        string Id,
        string Name,
        string Description,
        bool DefaultChecked);

    private sealed record StartupEntry(
        string Name,
        string Command,
        RegistryKey Root,
        string SubKey,
        string ScopeLabel)
    {
        public override string ToString() => $"[{ScopeLabel}] {Name} — {Command}";
    }

    private readonly AdminLtePalette _palette;
    private readonly Label _ramStatusLabel;
    private readonly TextBox _logBox;
    private readonly CheckedListBox _cleanupList;
    private readonly CheckedListBox _tweakList;
    private readonly ListBox _startupList;
    private readonly Button _btnOneClick;
    private readonly Button _btnFreeRam;
    private readonly Button _btnGameBoost;
    private readonly Button _btnScanJunk;
    private readonly Button _btnCleanJunk;
    private readonly Button _btnApplyTweaks;

    private readonly List<CleanupCategory> _cleanupCategories;
    private readonly List<SystemTweakItem> _tweakItems;
    private readonly Dictionary<string, (long Bytes, int Files)> _scanResults = new();
    private List<StartupEntry> _startupEntries = [];

    public PcSpeedupView(AdminLtePalette palette)
    {
        _palette = palette;
        Dock = DockStyle.Fill;
        BackColor = palette.ContentBg;

        _cleanupCategories = BuildCleanupCategories();
        _tweakItems = BuildSystemTweaks();

        var topCard = new Panel
        {
            Dock = DockStyle.Top,
            Height = 132,
            BackColor = palette.CardBg,
            Padding = new Padding(16, 12, 16, 10)
        };

        var lblTitle = new Label
        {
            Dock = DockStyle.Top,
            Height = 26,
            Text = "Tăng tốc & Tối ưu máy tính toàn diện",
            Font = new Font("Segoe UI Semibold", 11f),
            ForeColor = palette.TextPrimary
        };

        var lblSub = new Label
        {
            Dock = DockStyle.Top,
            Height = 22,
            Text = "Tích hợp đầy đủ: Dọn rác sâu, Giải phóng RAM, Chế độ Game Boost, Tối ưu hệ thống & Quản lý khởi động.",
            Font = new Font("Segoe UI", 9f),
            ForeColor = palette.TextSecondary
        };

        _ramStatusLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 22,
            Font = new Font("Segoe UI Semibold", 9f),
            ForeColor = palette.Info
        };

        var quickBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 40,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = palette.CardBg,
            Padding = new Padding(0, 6, 0, 0)
        };

        _btnOneClick = CreateButton("Tối ưu 1-Click", palette.Success);
        _btnOneClick.Click += async (_, _) => await RunOneClickOptimizeAsync();

        _btnFreeRam = CreateButton("Giải phóng RAM", palette.Primary);
        _btnFreeRam.Click += (_, _) => RunFreeRam();

        _btnGameBoost = CreateButton("Chế độ Game Boost", palette.Warning);
        _btnGameBoost.Click += async (_, _) => await RunGameBoostAsync();

        var btnDiskCleanup = CreateButton("Disk Cleanup", palette.Info);
        btnDiskCleanup.Click += (_, _) =>
        {
            AppendLog(">>> Mở Disk Cleanup (cleanmgr)...");
            SystemCommandService.LaunchShell("cleanmgr");
        };

        var btnOptimizeDrives = CreateButton("Tối ưu ổ đĩa", palette.Info);
        btnOptimizeDrives.Click += (_, _) =>
        {
            AppendLog(">>> Mở Optimize Drives (dfrgui)...");
            SystemCommandService.LaunchShell("dfrgui");
        };

        quickBar.Controls.Add(_btnOneClick);
        quickBar.Controls.Add(_btnFreeRam);
        quickBar.Controls.Add(_btnGameBoost);
        quickBar.Controls.Add(btnDiskCleanup);
        quickBar.Controls.Add(btnOptimizeDrives);

        topCard.Controls.Add(quickBar);
        topCard.Controls.Add(_ramStatusLabel);
        topCard.Controls.Add(lblSub);
        topCard.Controls.Add(lblTitle);

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 285,
            BackColor = palette.ContentBg
        };

        var tabs = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9.5f)
        };

        var tabClean = new TabPage("1. Dọn rác & Cache") { BackColor = palette.CardBg, Padding = new Padding(8) };
        var cleanBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 38,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = palette.CardBg
        };
        _btnScanJunk = CreateButton("Quét dung lượng rác", palette.Info);
        _btnScanJunk.Click += async (_, _) => await ScanJunkAsync();
        _btnCleanJunk = CreateButton("Dọn dẹp mục đã chọn", palette.Danger);
        _btnCleanJunk.Click += async (_, _) => await CleanSelectedJunkAsync();
        _cleanupList = CreateCheckedListBox(palette);
        var btnCleanSelectAll = CreateButton("Chọn / Bỏ tất cả", palette.TileBg, palette.TextPrimary);
        btnCleanSelectAll.Click += (_, _) => ToggleAll(_cleanupList);
        cleanBar.Controls.Add(_btnScanJunk);
        cleanBar.Controls.Add(_btnCleanJunk);
        cleanBar.Controls.Add(btnCleanSelectAll);

        PopulateCleanupList();
        tabClean.Controls.Add(_cleanupList);
        tabClean.Controls.Add(cleanBar);

        var tabTweak = new TabPage("2. Tối ưu hệ thống & Mạng") { BackColor = palette.CardBg, Padding = new Padding(8) };
        var tweakBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 38,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = palette.CardBg
        };
        _btnApplyTweaks = CreateButton("Áp dụng mục đã chọn", palette.Primary);
        _btnApplyTweaks.Click += async (_, _) => await ApplySelectedTweaksAsync();
        _tweakList = CreateCheckedListBox(palette);
        var btnTweakSelectAll = CreateButton("Chọn / Bỏ tất cả", palette.TileBg, palette.TextPrimary);
        btnTweakSelectAll.Click += (_, _) => ToggleAll(_tweakList);
        tweakBar.Controls.Add(_btnApplyTweaks);
        tweakBar.Controls.Add(btnTweakSelectAll);

        for (int i = 0; i < _tweakItems.Count; i++)
        {
            var t = _tweakItems[i];
            _tweakList.Items.Add($"{t.Name} — {t.Description}", t.DefaultChecked);
        }
        tabTweak.Controls.Add(_tweakList);
        tabTweak.Controls.Add(tweakBar);

        var tabStartup = new TabPage("3. Ứng dụng khởi động") { BackColor = palette.CardBg, Padding = new Padding(8) };
        var startupBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 38,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = palette.CardBg
        };
        var btnRefreshStartup = CreateButton("Tải lại danh sách", palette.Info);
        btnRefreshStartup.Click += (_, _) => LoadStartupEntries();
        var btnRemoveStartup = CreateButton("Gỡ mục đang chọn", palette.Danger);
        btnRemoveStartup.Click += (_, _) => RemoveSelectedStartupEntry();
        var btnOpenStartupSettings = CreateButton("Mở Windows Startup Apps", palette.Primary);
        btnOpenStartupSettings.Click += (_, _) => SystemCommandService.LaunchShell("ms-settings:startupapps");
        startupBar.Controls.Add(btnRefreshStartup);
        startupBar.Controls.Add(btnRemoveStartup);
        startupBar.Controls.Add(btnOpenStartupSettings);

        _startupList = new ListBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = palette.CardBg,
            ForeColor = palette.TextPrimary,
            Font = new Font("Segoe UI", 9.5f),
            IntegralHeight = false
        };
        tabStartup.Controls.Add(_startupList);
        tabStartup.Controls.Add(startupBar);

        tabs.TabPages.Add(tabClean);
        tabs.TabPages.Add(tabTweak);
        tabs.TabPages.Add(tabStartup);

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
            Text = "Sẵn sàng. Bạn có thể bấm 'Tối ưu 1-Click' hoặc chọn từng mục trong các tab ở trên." + Environment.NewLine
        };

        split.Panel1.Padding = new Padding(0, 8, 0, 4);
        split.Panel1.Controls.Add(tabs);
        split.Panel2.Padding = new Padding(0, 4, 0, 0);
        split.Panel2.Controls.Add(_logBox);

        Controls.Add(split);
        Controls.Add(topCard);

        RefreshRamStatusLabel();
        LoadStartupEntries();
    }

    private static CheckedListBox CreateCheckedListBox(AdminLtePalette palette) => new()
    {
        Dock = DockStyle.Fill,
        CheckOnClick = true,
        BorderStyle = BorderStyle.FixedSingle,
        BackColor = palette.CardBg,
        ForeColor = palette.TextPrimary,
        Font = new Font("Segoe UI", 9.5f),
        IntegralHeight = false
    };

    private Button CreateButton(string text, Color backColor, Color? foreColor = null)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            Height = 32,
            Margin = new Padding(0, 0, 8, 0),
            Padding = new Padding(10, 0, 10, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = backColor,
            ForeColor = foreColor ?? Color.White,
            Font = new Font("Segoe UI Semibold", 9f),
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = foreColor.HasValue ? 1 : 0;
        if (foreColor.HasValue)
            button.FlatAppearance.BorderColor = _palette.TileBorder;
        return button;
    }

    private static void ToggleAll(CheckedListBox list)
    {
        bool anyUnchecked = false;
        for (int i = 0; i < list.Items.Count; i++)
        {
            if (!list.GetItemChecked(i))
            {
                anyUnchecked = true;
                break;
            }
        }
        for (int i = 0; i < list.Items.Count; i++)
            list.SetItemChecked(i, anyUnchecked);
    }

    private void RefreshRamStatusLabel()
    {
        var (total, used, avail, load) = SystemCommandService.GetMemoryUsageSnapshot();
        _ramStatusLabel.Text = total > 0
            ? $"RAM hiện tại: Đang dùng {used:F1} / {total:F1} GB ({load}%) — Còn trống {avail:F1} GB"
            : "RAM hiện tại: Không xác định";
    }

    private static List<CleanupCategory> BuildCleanupCategories()
    {
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return
        [
            new("user-temp", "File tạm người dùng (%TEMP%)", "Xóa file tạm ứng dụng của người dùng hiện tại", true,
                () => [Path.GetTempPath()]),
            new("win-temp", "File tạm Windows (C:\\Windows\\Temp)", "Xóa file tạm hệ thống Windows", true,
                () => [@"C:\Windows\Temp"]),
            new("browser-cache", "Bộ nhớ đệm trình duyệt (Chrome / Edge / Cốc Cốc)", "Chỉ xóa Cache, giữ nguyên mật khẩu & lịch sử", true,
                () =>
                [
                    Path.Combine(localAppData, @"Google\Chrome\User Data\Default\Cache"),
                    Path.Combine(localAppData, @"Google\Chrome\User Data\Default\Code Cache"),
                    Path.Combine(localAppData, @"Microsoft\Edge\User Data\Default\Cache"),
                    Path.Combine(localAppData, @"Microsoft\Edge\User Data\Default\Code Cache"),
                    Path.Combine(localAppData, @"CocCoc\Browser\User Data\Default\Cache"),
                    Path.Combine(localAppData, @"CocCoc\Browser\User Data\Default\Code Cache")
                ]),
            new("thumb-cache", "Thumbnail Cache (Explorer)", "Xóa bộ nhớ đệm hình thu nhỏ", true,
                () => [Path.Combine(localAppData, @"Microsoft\Windows\Explorer")]),
            new("wer-reports", "Báo cáo lỗi Windows (WER)", "Xóa file log lỗi hệ thống đã lưu", true,
                () =>
                [
                    @"C:\ProgramData\Microsoft\Windows\WER\ReportQueue",
                    @"C:\ProgramData\Microsoft\Windows\WER\ReportArchive"
                ]),
            new("wu-cache", "Cache tải về Windows Update", "Xóa gói cài đặt update đã tải trong SoftwareDistribution\\Download", false,
                () => [@"C:\Windows\SoftwareDistribution\Download"]),
            new("prefetch", "Windows Prefetch", "Xóa dữ liệu nạp trước (chỉ nên dọn khi máy chạy lâu ngày)", false,
                () => [@"C:\Windows\Prefetch"]),
            new("recycle-bin", "Thùng rác (Recycle Bin)", "Dọn sạch toàn bộ tệp trong Thùng rác", true,
                Array.Empty<string>, IsRecycleBin: true)
        ];
    }

    private static List<SystemTweakItem> BuildSystemTweaks() =>
    [
        new("power-auto", "Tối ưu gói nguồn theo phần cứng", "Bật Balanced cho máy yếu/RAM <= 8GB, High Performance cho máy mạnh", true),
        new("visual-fx", "Giảm hiệu ứng đồ họa nặng", "Tắt Transparency & tối ưu Visual Effects để Windows phản hồi nhanh hơn", true),
        new("sysmain-auto", "Tối ưu dịch vụ SysMain (Superfetch)", "Tắt SysMain nếu phát hiện HDD (tránh 100% Disk), bật nếu dùng SSD", true),
        new("flush-dns", "Làm mới DNS Cache (ipconfig /flushdns)", "Xóa cache phân giải tên miền cũ giúp mạng ổn định hơn", true),
        new("optimize-c", "Tối ưu / TRIM ổ đĩa C: (defrag C: /O)", "Tự động TRIM (SSD) hoặc chống phân mảnh (HDD) cho ổ hệ thống", false),
        new("winsock-reset", "Đặt lại Winsock (netsh winsock reset)", "Khắc phục lỗi mạng chậm hoặc xung đột socket (cần khởi động lại)", false)
    ];

    private void PopulateCleanupList()
    {
        var checkedStates = new bool[_cleanupCategories.Count];
        bool hasExisting = _cleanupList.Items.Count == _cleanupCategories.Count;
        for (int i = 0; i < _cleanupCategories.Count; i++)
        {
            checkedStates[i] = hasExisting
                ? _cleanupList.GetItemChecked(i)
                : _cleanupCategories[i].DefaultChecked;
        }

        _cleanupList.Items.Clear();
        for (int i = 0; i < _cleanupCategories.Count; i++)
        {
            var cat = _cleanupCategories[i];
            string sizeInfo = _scanResults.TryGetValue(cat.Id, out var res)
                ? $" [{FormatBytes(res.Bytes)} • {res.Files} tệp]"
                : string.Empty;
            _cleanupList.Items.Add($"{cat.Name}{sizeInfo} — {cat.Description}", checkedStates[i]);
        }
    }

    private void RunFreeRam()
    {
        AppendLog(">>> Đang giải phóng RAM (Working Set Trim + GC)...");
        var (count, freedMb) = SystemCommandService.OptimizeMemoryWorkingSets();
        RefreshRamStatusLabel();
        AppendLog($"[OK] Đã tối ưu {count} tiến trình, giải phóng khoảng {freedMb:F1} MB RAM.");
    }

    private async Task RunGameBoostAsync()
    {
        AppendLog(">>> Đang kích hoạt Chế độ Game Boost (Giải phóng RAM + High Performance + Flush DNS)...");
        SetButtonsEnabled(false);
        try
        {
            RunFreeRam();
            await ActivatePowerPlanAsync("High performance", "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");
            await SystemCommandService.RunProcessAsync("ipconfig", "/flushdns", AppendLog);
            AppendLog("[OK] Chế độ Game Boost đã sẵn sàng.");
        }
        finally
        {
            SetButtonsEnabled(true);
        }
    }

    private async Task RunOneClickOptimizeAsync()
    {
        var confirm = MessageBox.Show(
            this,
            "Chạy Tối ưu 1-Click?\n\nHệ thống sẽ:\n1. Giải phóng RAM\n2. Dọn các mục rác mặc định (Temp, Cache trình duyệt, WER, Thùng rác)\n3. Tối ưu gói nguồn, hiệu ứng đồ họa & Flush DNS",
            "Xác nhận Tối ưu 1-Click",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);
        if (confirm != DialogResult.Yes) return;

        SetButtonsEnabled(false);
        try
        {
            RunFreeRam();
            await CleanCategoriesAsync(_cleanupCategories.Where(c => c.DefaultChecked).ToList());
            await ApplyTweaksAsync(_tweakItems.Where(t => t.DefaultChecked).ToList());
            AppendLog("[HOÀN TẤT] Đã xong quy trình Tối ưu 1-Click!");
        }
        finally
        {
            SetButtonsEnabled(true);
        }
    }

    private async Task ScanJunkAsync()
    {
        SetButtonsEnabled(false);
        AppendLog(">>> Đang quét dung lượng file rác...");
        try
        {
            var results = await Task.Run(() =>
            {
                var dict = new Dictionary<string, (long Bytes, int Files)>();
                foreach (var cat in _cleanupCategories)
                {
                    if (cat.IsRecycleBin)
                    {
                        dict[cat.Id] = (0, 0);
                        continue;
                    }

                    long totalBytes = 0;
                    int totalFiles = 0;
                    foreach (var dir in cat.GetPaths())
                    {
                        if (!Directory.Exists(dir)) continue;
                        string pattern = cat.Id == "thumb-cache" ? "thumbcache_*.db" : "*";
                        var option = cat.Id == "thumb-cache" ? SearchOption.TopDirectoryOnly : SearchOption.AllDirectories;
                        try
                        {
                            foreach (var file in Directory.EnumerateFiles(dir, pattern, option))
                            {
                                try
                                {
                                    totalBytes += new FileInfo(file).Length;
                                    totalFiles++;
                                }
                                catch { }
                            }
                        }
                        catch { }
                    }
                    dict[cat.Id] = (totalBytes, totalFiles);
                }
                return dict;
            });

            _scanResults.Clear();
            foreach (var kv in results)
                _scanResults[kv.Key] = kv.Value;

            PopulateCleanupList();
            long grandTotal = results.Values.Sum(v => v.Bytes);
            int grandFiles = results.Values.Sum(v => v.Files);
            AppendLog($"[QUÉT XONG] Phát hiện {FormatBytes(grandTotal)} ({grandFiles} tệp) có thể dọn dẹp.");
        }
        finally
        {
            SetButtonsEnabled(true);
        }
    }

    private async Task CleanSelectedJunkAsync()
    {
        var selected = new List<CleanupCategory>();
        for (int i = 0; i < _cleanupList.CheckedIndices.Count; i++)
        {
            int idx = _cleanupList.CheckedIndices[i];
            if (idx >= 0 && idx < _cleanupCategories.Count)
                selected.Add(_cleanupCategories[idx]);
        }

        if (selected.Count == 0)
        {
            MessageBox.Show(this, "Vui lòng tích chọn ít nhất một mục để dọn.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var confirm = MessageBox.Show(
            this,
            $"Xác nhận dọn dẹp {selected.Count} mục đã chọn?",
            "Xác nhận dọn rác",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);
        if (confirm != DialogResult.Yes) return;

        SetButtonsEnabled(false);
        try
        {
            await CleanCategoriesAsync(selected);
        }
        finally
        {
            SetButtonsEnabled(true);
        }
    }

    private async Task CleanCategoriesAsync(List<CleanupCategory> categories)
    {
        long freedBytes = 0;
        int deletedFiles = 0;

        await Task.Run(() =>
        {
            foreach (var cat in categories)
            {
                if (cat.IsRecycleBin)
                {
                    bool ok = SystemCommandService.EmptyRecycleBinSilent();
                    AppendLog(ok ? " -> Đã dọn sạch Thùng rác." : " -> Thùng rác trống hoặc không thể dọn.");
                    continue;
                }

                long catBytes = 0;
                int catFiles = 0;
                foreach (var dir in cat.GetPaths())
                {
                    if (!Directory.Exists(dir)) continue;
                    string pattern = cat.Id == "thumb-cache" ? "thumbcache_*.db" : "*";
                    var option = cat.Id == "thumb-cache" ? SearchOption.TopDirectoryOnly : SearchOption.AllDirectories;

                    try
                    {
                        foreach (var file in Directory.EnumerateFiles(dir, pattern, option))
                        {
                            try
                            {
                                var fi = new FileInfo(file);
                                long len = fi.Length;
                                fi.Delete();
                                catBytes += len;
                                catFiles++;
                            }
                            catch { }
                        }

                        if (cat.Id != "thumb-cache")
                        {
                            foreach (var subDir in Directory.EnumerateDirectories(dir))
                            {
                                try { Directory.Delete(subDir, recursive: true); } catch { }
                            }
                        }
                    }
                    catch { }
                }

                freedBytes += catBytes;
                deletedFiles += catFiles;
                _scanResults[cat.Id] = (0, 0);
                AppendLog($" -> {cat.Name}: đã xóa {catFiles} tệp ({FormatBytes(catBytes)}).");
            }
        });

        PopulateCleanupList();
        AppendLog($"[OK] Đã dọn dẹp xong: {deletedFiles} tệp, giải phóng {FormatBytes(freedBytes)}.");
    }

    private async Task ApplySelectedTweaksAsync()
    {
        var selected = new List<SystemTweakItem>();
        for (int i = 0; i < _tweakList.CheckedIndices.Count; i++)
        {
            int idx = _tweakList.CheckedIndices[i];
            if (idx >= 0 && idx < _tweakItems.Count)
                selected.Add(_tweakItems[idx]);
        }

        if (selected.Count == 0)
        {
            MessageBox.Show(this, "Vui lòng tích chọn ít nhất một mục tối ưu.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var confirm = MessageBox.Show(
            this,
            $"Áp dụng {selected.Count} tùy chỉnh tối ưu hệ thống?",
            "Xác nhận tối ưu",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);
        if (confirm != DialogResult.Yes) return;

        SetButtonsEnabled(false);
        try
        {
            await ApplyTweaksAsync(selected);
        }
        finally
        {
            SetButtonsEnabled(true);
        }
    }

    private async Task ApplyTweaksAsync(List<SystemTweakItem> tweaks)
    {
        var (totalRam, _, _, _) = SystemCommandService.GetMemoryUsageSnapshot();
        int cpuThreads = Environment.ProcessorCount;
        bool isLowSpec = (totalRam > 0 && totalRam <= 8.5) || cpuThreads <= 4;

        foreach (var tweak in tweaks)
        {
            switch (tweak.Id)
            {
                case "power-auto":
                    if (isLowSpec)
                        await ActivatePowerPlanAsync("Balanced", "381b4222-f694-41f0-9685-ff5bb260df2e");
                    else
                        await ActivatePowerPlanAsync("High performance", "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");
                    break;

                case "visual-fx":
                    try
                    {
                        using (var k1 = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                            k1.SetValue("EnableTransparency", 0, RegistryValueKind.DWord);
                        using (var k2 = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects"))
                            k2.SetValue("VisualFXSetting", 2, RegistryValueKind.DWord);
                        AppendLog("[OK] Đã tắt hiệu ứng trong suốt & tối ưu Visual Effects.");
                    }
                    catch (Exception ex)
                    {
                        AppendLog($"[LỖI] Không thể chỉnh hiệu ứng đồ họa: {ex.Message}");
                    }
                    break;

                case "sysmain-auto":
                    AppendLog(">>> Đang kiểm tra loại ổ đĩa để cấu hình SysMain...");
                    await SystemCommandService.RunProcessAsync(
                        "powershell",
                        "-NoProfile -Command \"$d = Get-PhysicalDisk | Select-Object -First 1; if ($d.MediaType -eq 'HDD') { Stop-Service SysMain -Force -ErrorAction SilentlyContinue; Set-Service SysMain -StartupType Disabled -ErrorAction SilentlyContinue; Write-Output 'Phat hien HDD: Da tat SysMain chong 100% Disk.' } else { Set-Service SysMain -StartupType Automatic -ErrorAction SilentlyContinue; Start-Service SysMain -ErrorAction SilentlyContinue; Write-Output 'Phat hien SSD/NVMe: Da bat SysMain de mo app nhanh.' }\"",
                        AppendLog);
                    break;

                case "flush-dns":
                    await SystemCommandService.RunProcessAsync("ipconfig", "/flushdns", AppendLog);
                    break;

                case "optimize-c":
                    AppendLog(">>> Đang tối ưu / TRIM ổ đĩa C:...");
                    await SystemCommandService.RunProcessAsync("defrag", "C: /O", AppendLog);
                    break;

                case "winsock-reset":
                    await SystemCommandService.RunProcessAsync("netsh", "winsock reset", AppendLog);
                    break;
            }
        }
    }

    private async Task ActivatePowerPlanAsync(string preferredName, string fallbackGuid)
    {
        var (code, output) = await SystemCommandService.RunProcessAsync("powercfg", "/list");
        string guidToUse = fallbackGuid;
        if (code == 0)
        {
            foreach (Match m in Regex.Matches(
                output,
                @"(?<guid>[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})\s+\((?<name>[^)]+)\)"))
            {
                if (m.Groups["name"].Value.Contains(preferredName, StringComparison.OrdinalIgnoreCase))
                {
                    guidToUse = m.Groups["guid"].Value;
                    break;
                }
            }
        }
        var (setCode, _) = await SystemCommandService.RunProcessAsync("powercfg", $"/setactive {guidToUse}", AppendLog);
        if (setCode == 0)
            AppendLog($"[OK] Đã chuyển chế độ nguồn sang {preferredName} ({guidToUse}).");
    }

    private void LoadStartupEntries()
    {
        _startupEntries = [];
        ReadRunKey(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Run", "HKCU");
        ReadRunKey(Registry.LocalMachine, @"Software\Microsoft\Windows\CurrentVersion\Run", "HKLM");

        _startupList.Items.Clear();
        foreach (var entry in _startupEntries)
            _startupList.Items.Add(entry);
    }

    private void ReadRunKey(RegistryKey root, string subKey, string scope)
    {
        try
        {
            using var key = root.OpenSubKey(subKey, writable: false);
            if (key is null) return;
            foreach (var name in key.GetValueNames())
            {
                if (string.IsNullOrWhiteSpace(name)) continue;
                string cmd = key.GetValue(name)?.ToString() ?? string.Empty;
                _startupEntries.Add(new StartupEntry(name, cmd, root, subKey, scope));
            }
        }
        catch { }
    }

    private void RemoveSelectedStartupEntry()
    {
        int idx = _startupList.SelectedIndex;
        if (idx < 0 || idx >= _startupEntries.Count)
        {
            MessageBox.Show(this, "Vui lòng chọn một mục khởi động trong danh sách.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var entry = _startupEntries[idx];
        var confirm = MessageBox.Show(
            this,
            $"Gỡ '{entry.Name}' khỏi danh sách khởi động cùng Windows?\n\n{entry.Command}",
            "Xác nhận gỡ khởi động",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);
        if (confirm != DialogResult.Yes) return;

        try
        {
            using var key = entry.Root.OpenSubKey(entry.SubKey, writable: true);
            key?.DeleteValue(entry.Name, throwOnMissingValue: false);
            AppendLog($"[OK] Đã gỡ '{entry.Name}' khỏi [{entry.ScopeLabel}] Run.");
            LoadStartupEntries();
        }
        catch (Exception ex)
        {
            AppendLog($"[LỖI] Không thể gỡ '{entry.Name}' (có thể cần quyền Administrator): {ex.Message}");
        }
    }

    private void SetButtonsEnabled(bool enabled)
    {
        _btnOneClick.Enabled = enabled;
        _btnFreeRam.Enabled = enabled;
        _btnGameBoost.Enabled = enabled;
        _btnScanJunk.Enabled = enabled;
        _btnCleanJunk.Enabled = enabled;
        _btnApplyTweaks.Enabled = enabled;
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes >= 1024L * 1024 * 1024) return $"{bytes / (1024d * 1024 * 1024):F2} GB";
        if (bytes >= 1024L * 1024) return $"{bytes / (1024d * 1024):F1} MB";
        if (bytes >= 1024L) return $"{bytes / 1024d:F0} KB";
        return $"{bytes} B";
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
