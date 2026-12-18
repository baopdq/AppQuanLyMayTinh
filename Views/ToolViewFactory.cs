using Microsoft.Win32;
using TienIchCaiWinAdminLTE.Models;
using TienIchCaiWinAdminLTE.Services;
using TienIchCaiWinAdminLTE.Theme;

namespace TienIchCaiWinAdminLTE.Views;

public static class ToolViewFactory
{
    public static Control CreateView(ToolItem item, AdminLtePalette palette)
    {
        return item.Id switch
        {
            "sys-info" => new SystemInfoView(palette),
            "util-check" => new CheckTestView(palette),
            "util-performance" => new PerformanceOptimizationView(palette),
            "util-tumt" => new PcSpeedupView(palette),

            "inst-apps" => new AppInstallerView(palette, "general", "Cài đặt phần mềm phổ biến", "Chọn các ứng dụng cần thiết để cài đặt tự động qua Winget."),
            "inst-local" => new LocalInstallerView(palette),
            "inst-office" => new AppInstallerView(palette, "office", "Cài đặt MS Office", "Microsoft 365 cài qua Winget; Office LTSC triển khai bằng Office Tool Plus và cần giấy phép phù hợp."),
            "inst-avl" => new AppInstallerView(palette, "avl", "Kho App AVL", "Bộ phần mềm kỹ thuật, test phần cứng và tạo USB Boot."),
            "inst-mh" => new AppInstallerView(palette, "mh", "Kho App MH", "Bộ tiện ích kỹ thuật viên chọn lọc (Minh Hải)."),
            "inst-iso" => new AppInstallerView(palette, "iso", "Kho ISO Windows", "Liên kết tải bộ cài Windows 10/11 & LTSC chính thức từ Microsoft."),
            "util-irst" => new AppInstallerView(palette, "irst", "Kho Driver IRST", "Tải driver Intel Rapid Storage Technology (VMD) & AMD NVMe khi cài Windows."),

            "sys-win-setup" => new WindowsSettingsView(
                palette,
                [
                    OpenWindowsSettingsAction("Cá nhân hóa", palette.Primary, "ms-settings:personalization", "Mở trang tổng quan gồm nền, màu sắc, chủ đề và các mục khác.", "\uE771"),
                    OpenWindowsSettingsAction("Nền", palette.Info, "ms-settings:personalization-background", "Chọn hình nền, trình chiếu và cách hiển thị.", "\uE91B"),
                    OpenWindowsSettingsAction("Màu sắc", palette.Info, "ms-settings:colors", "Chọn chế độ sáng/tối, màu nhấn và hiệu ứng trong suốt.", "\uE790"),
                    OpenWindowsSettingsAction("Chủ đề", palette.Info, "ms-settings:themes", "Quản lý chủ đề, âm thanh và con trỏ chuột.", "\uE771"),
                    OpenWindowsSettingsAction("Chiếu sáng Động", palette.Info, "ms-settings:personalization-lighting", "Cấu hình ánh sáng cho thiết bị tương thích.", "\uE706"),
                    OpenWindowsSettingsAction("Màn hình khóa", palette.Info, "ms-settings:lockscreen", "Chọn hình nền và ứng dụng hiển thị trên màn hình khóa.", "\uE72E"),
                    OpenWindowsSettingsAction("Giao diện nhập văn bản", palette.Info, "ms-settings:typing", "Cấu hình bàn phím, gợi ý văn bản và nhập liệu.", "\uE765"),
                    OpenWindowsSettingsAction("Bắt đầu", palette.Info, "ms-settings:personalization-start", "Tùy chỉnh bố cục và các mục trong menu Bắt đầu.", "\uE80F"),
                    OpenWindowsSettingsAction("Thanh tác vụ", palette.Info, "ms-settings:taskbar", "Tùy chỉnh căn lề, biểu tượng và hành vi thanh tác vụ.", "\uE7F4"),
                    OpenWindowsSettingsAction("Phông chữ", palette.Info, "ms-settings:fonts", "Xem và quản lý phông chữ đã cài đặt.", "\uE8D2"),
                    OpenWindowsSettingsAction("Sử dụng thiết bị", palette.Info, "ms-settings:personalization-deviceusage", "Chọn mục đích sử dụng để cá nhân hóa trải nghiệm Windows.", "\uE7F4"),
                    new("Hiện đuôi file & file ẩn", palette.Primary, async log =>
                    {
                        await SystemCommandService.RunProcessAsync("reg", @"add HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced /v HideFileExt /t REG_DWORD /d 0 /f", log);
                        await SystemCommandService.RunProcessAsync("reg", @"add HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced /v Hidden /t REG_DWORD /d 1 /f", log);
                        log("[OK] Đã bật hiển thị đuôi file và tệp ẩn.");
                    }, "Bật hiển thị phần mở rộng và các tệp ẩn trong File Explorer.", "Cấu hình nhanh", "\uE8A5"),
                    new("Menu chuột phải Win 10 (cho Win 11)", palette.Info, async log =>
                    {
                        await SystemCommandService.RunProcessAsync("reg", @"add HKCU\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32 /f /ve", log);
                        log("[OK] Đã kích hoạt menu chuột phải cổ điển (khởi động lại Explorer để áp dụng).");
                    }, "Bật menu chuột phải cổ điển; cần khởi động lại Explorer để áp dụng.", "Cấu hình nhanh", "\uE712"),
                    new("Bật gói High Performance", palette.Success, async log =>
                    {
                        await SystemCommandService.RunProcessAsync("powercfg", "/setactive 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c", log);
                    }, "Chuyển sang chế độ nguồn hiệu năng cao.", "Cấu hình nhanh", "\uE945"),
                    new("Mở Control Panel", palette.Warning, async log =>
                    {
                        SystemCommandService.LaunchShell("control");
                        await Task.CompletedTask;
                    }, "Mở Control Panel cổ điển của Windows.", "Cấu hình nhanh", "\uE713"),
                    new("Khởi động lại Explorer", palette.Danger, async log =>
                    {
                        await SystemCommandService.RunProcessAsync("cmd", "/c taskkill /f /im explorer.exe && start explorer.exe", log);
                    }, "Khởi động lại tiến trình File Explorer để áp dụng một số thay đổi.", "Cấu hình nhanh", "\uE8B7")
                ]),

            "sys-office-setup" => new ActionConsoleView(
                palette,
                "Thiết lập Office",
                "Kiểm tra phiên bản Office đã cài và mở nhanh các công cụ sửa lỗi.",
                [
                    new("Kiểm tra phiên bản Office", palette.Primary, async log =>
                    {
                        await SystemCommandService.RunProcessAsync("powershell", "-NoProfile -Command \"Get-ItemProperty HKLM:\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\* | Where-Object {$_.DisplayName -like '*Office*' -or $_.DisplayName -like '*Microsoft 365*'} | Select-Object DisplayName, DisplayVersion | Format-Table -AutoSize\"", log);
                    }),
                    new("Mở Programs and Features (Repair Office)", palette.Info, async log =>
                    {
                        SystemCommandService.LaunchShell("appwiz.cpl");
                        await Task.CompletedTask;
                    }),
                    new("Mở Word Safe Mode", palette.Success, async log =>
                    {
                        SystemCommandService.LaunchShell("winword", "/safe");
                        await Task.CompletedTask;
                    }),
                    new("Mở Excel Safe Mode", palette.Success, async log =>
                    {
                        SystemCommandService.LaunchShell("excel", "/safe");
                        await Task.CompletedTask;
                    })
                ]),

            "sys-printer" => new PrinterManagerView(palette),

            "sys-bitlocker" => new ActionConsoleView(
                palette,
                "Tắt Bitlocker",
                "Kiểm tra trạng thái mã hóa BitLocker và tắt mã hóa ổ đĩa (cần quyền Administrator).",
                [
                    new("Kiểm tra trạng thái BitLocker", palette.Primary, async log =>
                    {
                        await SystemCommandService.RunProcessAsync("manage-bde", "-status", log);
                    }),
                    new("Tắt BitLocker ổ C:", palette.Danger, async log =>
                    {
                        await SystemCommandService.RunProcessAsync("manage-bde", "-off C:", log);
                    }),
                    new("Mở BitLocker Control Panel", palette.Info, async log =>
                    {
                        SystemCommandService.LaunchShell("control", "/name Microsoft.BitLockerDriveEncryption");
                        await Task.CompletedTask;
                    })
                ]),

            "sys-activate" => new ActionConsoleView(
                palette,
                "Kích hoạt Win - Office (Bản quyền hợp pháp)",
                "Kiểm tra tình trạng bản quyền Windows / Office chính chủ và mở trang nhập key bản quyền.",
                [
                    new("Kiểm tra bản quyền Windows", palette.Primary, async log =>
                    {
                        await SystemCommandService.RunProcessAsync("cscript", "//nologo C:\\Windows\\System32\\slmgr.vbs /xpr", log);
                        await SystemCommandService.RunProcessAsync("cscript", "//nologo C:\\Windows\\System32\\slmgr.vbs /dli", log);
                    }),
                    new("Mở Settings > Activation", palette.Success, async log =>
                    {
                        SystemCommandService.LaunchShell("ms-settings:activation");
                        await Task.CompletedTask;
                    }),
                    new("Kiểm tra bản quyền Office", palette.Info, async log =>
                    {
                        await SystemCommandService.RunProcessAsync("powershell", "-NoProfile -Command \"Get-ChildItem 'C:\\Program Files\\Microsoft Office\\Office*' -Filter ospp.vbs -Recurse -ErrorAction SilentlyContinue | ForEach-Object { cscript //nologo $_.FullName /dstatus }\"", log);
                    })
                ]),

            "bk-wifi" => new ActionConsoleView(
                palette,
                "Sao lưu Wifi",
                "Xem danh sách Wifi đã lưu kèm mật khẩu và xuất toàn bộ cấu hình Wifi ra thư mục.",
                [
                    new("Xem danh sách Wifi đã lưu", palette.Primary, async log =>
                    {
                        var wifiProfiles = await SystemCommandService.GetSavedWifiCredentialsAsync(log);
                        if (wifiProfiles.Count == 0)
                        {
                            log("Không tìm thấy cấu hình Wifi người dùng đã lưu.");
                            return;
                        }

                        int ssidWidth = Math.Max(4, wifiProfiles.Max(x => x.Ssid.Length));
                        log($"{"SSID".PadRight(ssidWidth)}  |  Mật khẩu");
                        log(new string('-', ssidWidth + 14));
                        foreach (var wifi in wifiProfiles)
                        {
                            log($"{wifi.Ssid.PadRight(ssidWidth)}  |  {wifi.Password}");
                        }
                    }),
                    new("Xuất toàn bộ Wifi + Mật khẩu ra thư mục...", palette.Success, async log =>
                    {
                        using var fbd = new FolderBrowserDialog { Description = "Chọn thư mục lưu file cấu hình Wifi" };
                        if (fbd.ShowDialog() == DialogResult.OK)
                        {
                            await SystemCommandService.RunProcessAsync("netsh", $"wlan export profile key=clear folder=\"{fbd.SelectedPath}\"", log);
                            log($"[OK] Đã xuất cấu hình Wifi vào: {fbd.SelectedPath}");
                        }
                    })
                ]),

            "bk-driver" => new ActionConsoleView(
                palette,
                "Sao lưu Driver",
                "Xuất toàn bộ driver bên thứ 3 đang cài trên máy bằng DISM (cần quyền Administrator).",
                [
                    new("Liệt kê Driver bên thứ 3", palette.Info, async log =>
                    {
                        await SystemCommandService.RunProcessAsync("pnputil", "/enum-drivers", log);
                    }),
                    new("Sao lưu Driver ra thư mục...", palette.Success, async log =>
                    {
                        using var fbd = new FolderBrowserDialog { Description = "Chọn thư mục lưu Driver backup" };
                        if (fbd.ShowDialog() == DialogResult.OK)
                        {
                            await SystemCommandService.RunProcessAsync("dism", $"/online /export-driver /destination:\"{fbd.SelectedPath}\"", log);
                        }
                    })
                ]),

            "bk-data" => new BackupDataView(palette),

            "bk-zalo" => new ActionConsoleView(
                palette,
                "Sao lưu Zalo",
                "Kiểm tra thư mục dữ liệu ZaloPC và sao lưu sang thư mục an toàn.",
                [
                    new("Kiểm tra thư mục ZaloPC", palette.Primary, async log =>
                    {
                        string localZalo = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ZaloPC");
                        string roamingZalo = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ZaloData");
                        log($"LocalAppData\\ZaloPC: {(Directory.Exists(localZalo) ? "Tìm thấy" : "Không có")}");
                        log($"AppData\\ZaloData: {(Directory.Exists(roamingZalo) ? "Tìm thấy" : "Không có")}");
                        await Task.CompletedTask;
                    }),
                    new("Sao lưu ZaloPC ra thư mục...", palette.Success, async log =>
                    {
                        string localZalo = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ZaloPC");
                        if (!Directory.Exists(localZalo))
                        {
                            log("[LƯU Ý] Không tìm thấy thư mục ZaloPC trên máy này.");
                            return;
                        }
                        using var fbd = new FolderBrowserDialog { Description = "Chọn thư mục lưu backup ZaloPC" };
                        if (fbd.ShowDialog() == DialogResult.OK)
                        {
                            string dest = Path.Combine(fbd.SelectedPath, $"ZaloPC_Backup_{DateTime.Now:yyyyMMdd_HHmm}");
                            await SystemCommandService.CopyDirectoryAsync(localZalo, dest, log);
                            log($"[OK] Đã sao lưu ZaloPC tới: {dest}");
                        }
                    })
                ]),

            "bk-winpe" => new ActionConsoleView(
                palette,
                "Tạo WinPE Boot",
                "Kiểm tra USB đang cắm và mở công cụ tạo USB Boot chuẩn UEFI/Legacy.",
                [
                    new("Liệt kê USB đang kết nối", palette.Primary, async log =>
                    {
                        await SystemCommandService.RunProcessAsync("powershell", "-NoProfile -Command \"Get-Disk | Where-Object {$_.BusType -eq 'USB'} | Select-Object Number, FriendlyName, @{N='Size(GB)';E={[math]::Round($_.Size/1GB,1)}}, PartitionStyle | Format-Table -AutoSize\"", log);
                    }),
                    new("Tải Rufus (Tạo USB Boot)", palette.Info, async log =>
                    {
                        SystemCommandService.LaunchShell("https://rufus.ie/");
                        await Task.CompletedTask;
                    }),
                    new("Tải Ventoy (USB Boot đa năng)", palette.Info, async log =>
                    {
                        SystemCommandService.LaunchShell("https://www.ventoy.net/");
                        await Task.CompletedTask;
                    })
                ]),

            "bk-fix-office" => new ActionConsoleView(
                palette,
                "Fix lỗi Word / Excel",
                "Đóng các tiến trình Office bị treo, dọn file khóa tạm và reset mẫu Normal.dotm.",
                [
                    new("Đóng tiến trình Word / Excel bị treo", palette.Warning, async log =>
                    {
                        await SystemCommandService.RunProcessAsync("cmd", "/c taskkill /f /im winword.exe & taskkill /f /im excel.exe", log);
                    }),
                    new("Reset file mẫu Normal.dotm (Word)", palette.Primary, async log =>
                    {
                        string tpl = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Templates\Normal.dotm");
                        if (File.Exists(tpl))
                        {
                            string bak = tpl + $".bak_{DateTime.Now:yyyyMMddHHmmss}";
                            File.Move(tpl, bak);
                            log($"[OK] Đã sao lưu & reset Normal.dotm -> {bak}");
                        }
                        else
                        {
                            log("Không tìm thấy Normal.dotm (Word sẽ tự tạo mới khi mở).");
                        }
                        await Task.CompletedTask;
                    })
                ]),

            "inst-autowin" => new ActionConsoleView(
                palette,
                "Cài Win tự động",
                "Tạo nhanh file cấu hình autounattend.xml (bỏ qua kiểm tra TPM/RAM & màn hình OOBE) để đặt vào USB cài Win.",
                [
                    new("Tạo file autounattend.xml...", palette.Success, async log =>
                    {
                        using var sfd = new SaveFileDialog { FileName = "autounattend.xml", Filter = "XML files (*.xml)|*.xml" };
                        if (sfd.ShowDialog() != DialogResult.OK) return;

                        string xml = """
<?xml version="1.0" encoding="utf-8"?>
<unattend xmlns="urn:schemas-microsoft-com:unattend">
  <settings pass="windowsPE">
    <component name="Microsoft-Windows-Setup" processorArchitecture="amd64" publicKeyToken="31bf3856ad364e35" language="neutral" versionScope="nonSxS">
      <RunSynchronous>
        <RunSynchronousCommand wcm:action="add" xmlns:wcm="http://schemas.microsoft.com/WMIConfig/2002/State">
          <Order>1</Order>
          <Path>reg add HKLM\SYSTEM\Setup\LabConfig /v BypassTPMCheck /t REG_DWORD /d 1 /f</Path>
        </RunSynchronousCommand>
        <RunSynchronousCommand wcm:action="add" xmlns:wcm="http://schemas.microsoft.com/WMIConfig/2002/State">
          <Order>2</Order>
          <Path>reg add HKLM\SYSTEM\Setup\LabConfig /v BypassSecureBootCheck /t REG_DWORD /d 1 /f</Path>
        </RunSynchronousCommand>
      </RunSynchronous>
    </component>
  </settings>
</unattend>
""";
                        await File.WriteAllTextAsync(sfd.FileName, xml);
                        log($"[OK] Đã tạo {sfd.FileName}. Hãy chép file này vào thư mục gốc của USB cài Windows.");
                    }),
                    new("Mở Disk Management", palette.Info, async log =>
                    {
                        SystemCommandService.LaunchShell("diskmgmt.msc");
                        await Task.CompletedTask;
                    })
                ]),

            "util-clean" => new ActionConsoleView(
                palette,
                "Xóa rác máy tính",
                "Dọn dẹp file tạm (%TEMP%), Windows Temp, Prefetch và mở Disk Cleanup.",
                [
                    new("Quét & Dọn %TEMP% người dùng", palette.Primary, async log =>
                    {
                        string temp = Path.GetTempPath();
                        int deleted = 0;
                        foreach (var file in Directory.EnumerateFiles(temp, "*", SearchOption.TopDirectoryOnly))
                        {
                            try { File.Delete(file); deleted++; } catch { }
                        }
                        foreach (var dir in Directory.EnumerateDirectories(temp))
                        {
                            try { Directory.Delete(dir, true); deleted++; } catch { }
                        }
                        log($"[OK] Đã dọn {deleted} mục trong {temp}");
                        await Task.CompletedTask;
                    }),
                    new("Dọn C:\\Windows\\Temp (Admin)", palette.Warning, async log =>
                    {
                        await SystemCommandService.RunProcessAsync("cmd", "/c del /q /f /s C:\\Windows\\Temp\\* 2>nul", log);
                    }),
                    new("Mở Disk Cleanup (cleanmgr)", palette.Info, async log =>
                    {
                        SystemCommandService.LaunchShell("cleanmgr");
                        await Task.CompletedTask;
                    })
                ]),

            "util-files" => new ActionConsoleView(
                palette,
                "Quản lý File / Folder",
                "Kiểm tra các thư mục chiếm dung lượng lớn trong ổ C: và mở nhanh công cụ quản lý.",
                [
                    new("Phân tích dung lượng thư mục gốc C:\\", palette.Primary, async log =>
                    {
                        await SystemCommandService.RunProcessAsync("powershell", "-NoProfile -Command \"Get-ChildItem C:\\ -Directory -ErrorAction SilentlyContinue | ForEach-Object { $s = (Get-ChildItem $_.FullName -Recurse -File -ErrorAction SilentlyContinue | Measure-Object -Property Length -Sum).Sum; [PSCustomObject]@{Folder=$_.Name; 'Size(GB)'=[math]::Round($s/1GB,2)} } | Sort-Object 'Size(GB)' -Descending | Format-Table -AutoSize\"", log);
                    }),
                    new("Mở File Explorer", palette.Info, async log =>
                    {
                        SystemCommandService.LaunchShell("explorer.exe");
                        await Task.CompletedTask;
                    })
                ]),

            "util-update-toggle" => new ActionConsoleView(
                palette,
                "Bật / Tắt Windows Update",
                "Kiểm tra trạng thái dịch vụ Windows Update (wuauserv) và bật/tắt nhanh.",
                [
                    new("Kiểm tra trạng thái Update", palette.Info, async log =>
                    {
                        await SystemCommandService.RunProcessAsync("sc", "query wuauserv", log);
                    }),
                    new("Tạm dừng / Tắt Windows Update", palette.Danger, async log =>
                    {
                        await SystemCommandService.RunProcessAsync("cmd", "/c net stop wuauserv & sc config wuauserv start= disabled", log);
                    }),
                    new("Bật lại Windows Update", palette.Success, async log =>
                    {
                        await SystemCommandService.RunProcessAsync("cmd", "/c sc config wuauserv start= demand & net start wuauserv", log);
                    }),
                    new("Mở Settings > Windows Update", palette.Primary, async log =>
                    {
                        SystemCommandService.LaunchShell("ms-settings:windowsupdate");
                        await Task.CompletedTask;
                    })
                ]),

            "util-sku" => new ActionConsoleView(
                palette,
                "Nạp Sku Win/Office",
                "Kiểm tra thư mục chứng chỉ SKU của Windows / Office trên hệ thống.",
                [
                    new("Liệt kê SKU Windows hiện có", palette.Primary, async log =>
                    {
                        string skuDir = @"C:\Windows\System32\spp\tokens\skus";
                        if (Directory.Exists(skuDir))
                        {
                            foreach (var d in Directory.GetDirectories(skuDir))
                                log("SKU: " + Path.GetFileName(d));
                        }
                        await Task.CompletedTask;
                    }),
                    new("Mở thư mục SKU", palette.Info, async log =>
                    {
                        SystemCommandService.LaunchShell("explorer.exe", @"C:\Windows\System32\spp\tokens\skus");
                        await Task.CompletedTask;
                    })
                ]),

            "util-defender" => new ActionConsoleView(
                palette,
                "Windows Defender",
                "Kiểm tra trạng thái bảo vệ thời gian thực và chạy quét nhanh Windows Security.",
                [
                    new("Kiểm tra trạng thái Defender", palette.Primary, async log =>
                    {
                        await SystemCommandService.RunProcessAsync("powershell", "-NoProfile -Command \"Get-MpComputerStatus | Select-Object AntivirusEnabled, RealTimeProtectionEnabled, AntivirusSignatureLastUpdated | Format-List\"", log);
                    }),
                    new("Chạy Quick Scan ngay", palette.Success, async log =>
                    {
                        await SystemCommandService.RunProcessAsync("powershell", "-NoProfile -Command \"Start-MpScan -ScanType QuickScan\"", log);
                        log("[OK] Đã hoàn tất Quick Scan.");
                    }),
                    new("Mở Windows Security", palette.Info, async log =>
                    {
                        SystemCommandService.LaunchShell("windowsdefender:");
                        await Task.CompletedTask;
                    })
                ]),

            "util-disk" => new DiskManagementView(
                palette,
                [
                    new("Partition Management", palette.Warning, async log =>
                        await EnsureMiniToolAsync(log, "Partition Management")),
                    new("Disk Clone", palette.Warning, async log =>
                        await EnsureMiniToolAsync(log, "Disk Clone")),
                    new("Partition Recovery", palette.Warning, async log =>
                        await EnsureMiniToolAsync(log, "Partition Recovery")),
                    new("Data Recovery", palette.Warning, async log =>
                        await EnsureMiniToolAsync(log, "Data Recovery")),
                    new("Space Analyzer", palette.Warning, async log =>
                        await EnsureMiniToolAsync(log, "Space Analyzer")),
                    new("Duplicate Cleaner", palette.Warning, async log =>
                        await EnsureMiniToolAsync(log, "Duplicate Cleaner")),
                    new("Bootable Media", palette.Warning, async log =>
                        await EnsureMiniToolAsync(log, "Bootable Media"))
                ]),

            "util-update-info" => new ActionConsoleView(
                palette,
                "Thông tin Update",
                "Xem lịch sử các bản vá (KB) đã cài đặt trên Windows.",
                [
                    new("Liệt kê các bản Update đã cài (Get-HotFix)", palette.Primary, async log =>
                    {
                        await SystemCommandService.RunProcessAsync("powershell", "-NoProfile -Command \"Get-HotFix | Sort-Object InstalledOn -Descending | Select-Object -First 20 HotFixID, Description, InstalledOn | Format-Table -AutoSize\"", log);
                    }),
                    new("Mở Lịch sử Update trong Settings", palette.Info, async log =>
                    {
                        SystemCommandService.LaunchShell("ms-settings:windowsupdate-history");
                        await Task.CompletedTask;
                    })
                ]),

            _ => new ActionConsoleView(palette, item.Title, item.Subtitle, [])
        };
    }

    private static async Task EnsureMiniToolAsync(Action<string> log, string feature)
    {
        string? installed = FindMiniToolExecutable();
        if (installed is null)
        {
            var winget = await SystemCommandService.RunProcessAsync(
                "winget",
                "install --id MiniTool.PartitionWizard.Free -e --accept-source-agreements --accept-package-agreements",
                log);
            if (winget.ExitCode == 0)
            {
                await Task.Delay(1500);
                installed = FindMiniToolExecutable();
            }
            else
            {
                log("[LƯU Ý] Winget không cài đặt được MiniTool. Mở trang chính thức để tải bộ cài.");
                SystemCommandService.LaunchShell("https://www.minitool.com/partition-manager/partition-wizard-home.html");
                return;
            }
        }

        if (installed is null)
        {
            log("[LƯU Ý] MiniTool đã cài đặt nhưng không tìm thấy executable tại vị trí mặc định.");
            SystemCommandService.LaunchShell("https://www.minitool.com/");
            return;
        }

        SystemCommandService.LaunchShell(installed, "", true);
        log($"[OK] Đã mở MiniTool cho chức năng: {feature}");
    }

    private static string? FindMiniToolExecutable()
    {
        var candidates = new List<string>();

        foreach (var registryView in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, registryView);
                foreach (var uninstallKey in new[]
                {
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                    @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
                })
                {
                    using var key = baseKey.OpenSubKey(uninstallKey);
                    if (key is null)
                        continue;

                    foreach (var subName in key.GetSubKeyNames())
                    {
                        using var subKey = key.OpenSubKey(subName);
                        string? displayName = subKey?.GetValue("DisplayName")?.ToString();
                        if (displayName is null || !displayName.Contains("MiniTool", StringComparison.OrdinalIgnoreCase))
                            continue;

                        string? displayIcon = subKey?.GetValue("DisplayIcon")?.ToString();
                        if (!string.IsNullOrWhiteSpace(displayIcon))
                        {
                            string icon = displayIcon.Trim().Trim('"');
                            if (icon.Contains(",")) icon = icon[..icon.IndexOf(',')].Trim();
                            candidates.Add(icon);
                        }

                        string? installLocation = subKey?.GetValue("InstallLocation")?.ToString();
                        if (!string.IsNullOrWhiteSpace(installLocation))
                            candidates.Add(Path.Combine(installLocation, "partitionwizard.exe"));
                    }
                }

            }
            catch
            {
            }
        }

        foreach (var root in new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs")
        })
        {
            if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
                continue;

            try
            {
                foreach (var exe in Directory.EnumerateFiles(root, "partitionwizard.exe", SearchOption.AllDirectories)
                    .Where(path => path.Contains("MiniTool", StringComparison.OrdinalIgnoreCase)))
                {
                    candidates.Add(exe);
                }
            }
            catch
            {
            }
        }

        return candidates
            .Where(File.Exists)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(path => path.Contains("MiniTool Partition Wizard 14", StringComparison.OrdinalIgnoreCase))
            .FirstOrDefault();
    }

    private static ToolActionButton OpenWindowsSettingsAction(
        string label,
        Color accentColor,
        string settingsUri,
        string description,
        string glyph)
    {
        return new ToolActionButton(label, accentColor, _ =>
        {
            SystemCommandService.LaunchShell(settingsUri);
            return Task.CompletedTask;
        }, description, "Cá nhân hóa", glyph);
    }
}
