namespace TienIchCaiWinAdminLTE.Data;

public sealed record AppPackageItem(
    string Id,
    string Name,
    string Category,
    string Version,
    string WingetId,
    string Description,
    string StoreGroup // "general", "avl", "mh", "office", "iso", "irst"
);

public static class AppCatalogData
{
    public static IReadOnlyList<AppPackageItem> Packages { get; } =
    [
        // Cài đặt phần mềm (Cơ bản & Văn phòng)
        new("app-unikey", "UniKey 4.6 RC2", "Gõ tiếng Việt", "4.6", "UniKey.UniKey", "Bộ gõ tiếng Việt nhẹ, ổn định", "general"),
        new("app-winrar", "WinRAR", "Nén & giải nén", "Latest", "RARLab.WinRAR", "Giải nén file .rar, .zip, .7z", "general"),
        new("app-7zip", "7-Zip", "Nén & giải nén", "Latest", "7zip.7zip", "Phần mềm nén mã nguồn mở miễn phí", "general"),
        new("app-chrome", "Google Chrome", "Trình duyệt", "Latest", "Google.Chrome", "Trình duyệt web phổ biến", "general"),
        new("app-coccoc", "Cốc Cốc", "Trình duyệt", "Latest", "CocCoc.CocCoc", "Trình duyệt tối ưu cho người Việt", "general"),
        new("app-zalo", "Zalo PC", "Nhắn tin", "Latest", "VNGCorp.Zalo", "Ứng dụng nhắn tin & làm việc", "general"),
        new("app-telegram", "Telegram Desktop", "Nhắn tin", "Latest", "Telegram.TelegramDesktop", "Nhắn tin & gửi file dung lượng lớn", "general"),
        new("app-foxit", "Foxit PDF Reader", "Văn phòng", "Latest", "Foxit.FoxitReader", "Đọc & ghi chú file PDF nhẹ nhàng", "general"),
        new("app-vlc", "VLC Media Player", "Đa phương tiện", "Latest", "VideoLAN.VLC", "Trình phát video mọi định dạng", "general"),
        new("app-klite", "K-Lite Codec Pack", "Đa phương tiện", "Standard", "CodecGuide.K-LiteCodecPack.Standard", "Bộ codec & Media Player Classic", "general"),
        new("app-ultraviewer", "UltraViewer", "Điều khiển từ xa", "Latest", "DucFabulous.UltraViewer", "Hỗ trợ kỹ thuật từ xa phổ biến", "general"),
        new("app-anydesk", "AnyDesk", "Điều khiển từ xa", "Latest", "AnyDeskSoftwareGmbH.AnyDesk", "Kết nối máy tính từ xa tốc độ cao", "general"),
        new("app-vcredist", "VC++ Redistributable AIO", "Thư viện hệ thống", "2015-2022", "Microsoft.VCRedist.2015+.x64", "Thư viện C++ chạy game & phần mềm", "general"),
        new("app-dotnet8", ".NET 8 Desktop Runtime", "Thư viện hệ thống", "8.0", "Microsoft.DotNet.DesktopRuntime.8", "Môi trường chạy ứng dụng WinForms/WPF", "general"),

        // Kho App AVL (Kỹ thuật & Chẩn đoán)
        new("avl-rufus", "Rufus", "USB Boot", "Latest", "Rufus.Rufus", "Tạo USB cài Windows chuẩn UEFI/Legacy", "avl"),
        new("avl-ventoy", "Ventoy", "USB Boot", "Latest", "Ventoy.Ventoy", "Tạo USB Boot đa năng kéo thả ISO", "avl"),
        new("avl-cpuz", "CPU-Z", "Phần cứng", "Latest", "CPUID.CPU-Z", "Xem chi tiết CPU, Mainboard, RAM", "avl"),
        new("avl-gpuz", "GPU-Z", "Phần cứng", "Latest", "TechPowerUp.GPU-Z", "Kiểm tra thông số card đồ họa", "avl"),
        new("avl-hwmonitor", "HWMonitor", "Nhiệt độ", "Latest", "CPUID.HWMonitor", "Theo dõi nhiệt độ & điện áp", "avl"),
        new("avl-crystaldiskinfo", "CrystalDiskInfo", "Ổ cứng", "Latest", "CrystalDewWorld.CrystalDiskInfo", "Kiểm tra sức khỏe SSD / HDD", "avl"),
        new("avl-crystaldiskmark", "CrystalDiskMark", "Ổ cứng", "Latest", "CrystalDewWorld.CrystalDiskMark", "Đo tốc độ đọc/ghi ổ cứng", "avl"),
        new("avl-everything", "Everything Search", "Tiện ích", "Latest", "voidtools.Everything", "Tìm kiếm file tức thì", "avl"),
        new("avl-wiztree", "WizTree", "Ổ cứng", "Latest", "AntibodySoftware.WizTree", "Phân tích dung lượng thư mục siêu nhanh", "avl"),
        new("avl-revo", "Revo Uninstaller", "Gỡ cài đặt", "Free", "RevoUninstaller.RevoUninstaller", "Gỡ sạch phần mềm & registry rác", "avl"),

        // Kho App MH (Bộ công cụ kỹ thuật viên)
        new("mh-office-tool", "Office Tool Plus", "MS Office", "Latest", "Yerong.OfficeToolPlus", "Tải & cài đặt Office chính chủ Microsoft", "mh"),
        new("mh-powertoys", "Microsoft PowerToys", "Tối ưu Windows", "Latest", "Microsoft.PowerToys", "Bộ tiện ích nâng cao cho Windows 10/11", "mh"),
        new("mh-winscp", "WinSCP", "Truyền tải", "Latest", "WinSCP.WinSCP", "Quản lý file SFTP / FTP", "mh"),
        new("mh-notepadpp", "Notepad++", "Soạn thảo", "Latest", "Notepad++.Notepad++", "Trình soạn thảo mã & log nhanh", "mh"),
        new("mh-greenshot", "Greenshot", "Chụp màn hình", "Latest", "Greenshot.Greenshot", "Chụp ảnh màn hình nhẹ & tiện lợi", "mh"),
        new("mh-bleachbit", "BleachBit", "Dọn dẹp", "Latest", "BleachBit.BleachBit", "Dọn rác hệ thống mã nguồn mở", "mh"),

        // Cài đặt MS Office
        new("off-365", "Microsoft 365 Apps", "Office", "365", "Microsoft.Office", "Bộ ứng dụng Office 365 mới nhất", "office"),
        new("off-2021", "Office LTSC 2021", "Office", "2021", "Yerong.OfficeToolPlus", "Cài đặt qua Office Tool Plus (chọn LTSC 2021)", "office"),
        new("off-2019", "Office 2019 Pro Plus", "Office", "2019", "Yerong.OfficeToolPlus", "Cài đặt qua Office Tool Plus (chọn 2019)", "office"),
        new("off-2016", "Office 2016 Pro Plus", "Office", "2016", "Yerong.OfficeToolPlus", "Cài đặt qua Office Tool Plus (chọn 2016)", "office"),

        // Kho ISO Windows
        new("iso-win11-24h2", "Windows 11 24H2 (x64)", "ISO Chính chủ", "24H2", "https://www.microsoft.com/software-download/windows11", "Trang tải Media Creation Tool / ISO chính thức", "iso"),
        new("iso-win10-22h2", "Windows 10 22H2 (x64)", "ISO Chính chủ", "22H2", "https://www.microsoft.com/software-download/windows10", "Trang tải Windows 10 ISO chính thức", "iso"),
        new("iso-win10-ltsc", "Windows 10 IoT Enterprise LTSC", "ISO LTSC", "2021", "https://www.microsoft.com/en-us/evalcenter/evaluate-windows-10-enterprise", "Bản LTSC ổn định, ít cập nhật nền (Evaluation Center)", "iso"),
        new("iso-rufus-dl", "Rufus (Tạo USB từ ISO)", "Công cụ ghi ISO", "Latest", "https://rufus.ie/", "Tải Rufus chính thức để ghi file ISO ra USB", "iso"),

        // Kho Driver IRST
        new("irst-gen11-14", "Intel RST VMD Driver (Gen 11 - 14)", "Intel Core 11th-14th", "v19.x / v20.x", "https://www.intel.com/content/www/us/en/download/19512/intel-rapid-storage-technology-driver-installation-software-with-intel-optane-memory-10th-and-11th-gen-platforms.html", "Khắc phục lỗi không nhận ổ cứng SSD NVMe khi cài Win", "irst"),
        new("irst-gen10", "Intel RST Driver (Gen 8 - 10)", "Intel Core 8th-10th", "v17.x / v18.x", "https://www.intel.com/content/www/us/en/download-center/home.html", "Driver AHCI / RAID cho dòng máy Intel thế hệ 8-10", "irst"),
        new("irst-amd-nvme", "AMD RAID / NVMe Driver", "AMD Ryzen", "Latest", "https://www.amd.com/en/support", "Driver lưu trữ chính thức cho nền tảng AMD", "irst")
    ];
}
