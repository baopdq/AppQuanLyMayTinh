using TienIchCaiWinAdminLTE.Models;

namespace TienIchCaiWinAdminLTE.Data;

public static class ToolCatalog
{
    private static readonly Color Blue = Color.FromArgb(0, 123, 255);
    private static readonly Color Green = Color.FromArgb(40, 167, 69);
    private static readonly Color Amber = Color.FromArgb(243, 156, 18);
    private static readonly Color Cyan = Color.FromArgb(23, 162, 184);

    public static IReadOnlyList<ToolGroupInfo> Groups { get; } =
    [
        new(ToolCategory.System, "Hệ thống", "6", "\uE7F4", Blue),
        new(ToolCategory.BackupRestore, "Sao lưu - Khôi phục", "6", "\uE74E", Green),
        new(ToolCategory.Install, "Cài đặt", "7", "\uE7B8", Amber),
        new(ToolCategory.Utilities, "Tiện ích khác", "11", "\uE90F", Cyan)
    ];

    public static IReadOnlyList<ToolItem> Items { get; } =
    [
        // Hệ thống
        new("sys-info", "Check thông tin máy", "CPU, RAM, ổ cứng & cấu hình", "\uE946", ToolCategory.System, Blue),
        new("sys-win-setup", "Thiết lập Windows", "Tối ưu & cấu hình hệ điều hành", "\uE713", ToolCategory.System, Blue),
        new("sys-office-setup", "Thiết lập Office", "Tùy chỉnh & cấu hình MS Office", "\uE774", ToolCategory.System, Blue),
        new("sys-printer", "Thiết lập Máy in", "Chia sẻ & sửa lỗi máy in mạng", "\uE749", ToolCategory.System, Blue),
        new("sys-bitlocker", "Tắt Bitlocker", "Giải mã & tắt khóa ổ đĩa", "\uE83D", ToolCategory.System, Blue),
        new("sys-activate", "Kích hoạt Win - Office", "Kiểm tra & quản lý bản quyền", "\uE8D7", ToolCategory.System, Blue),

        // Sao lưu - Khôi phục
        new("bk-wifi", "Sao lưu Wifi", "Xuất & khôi phục mật khẩu Wifi", "\uE701", ToolCategory.BackupRestore, Green),
        new("bk-driver", "Sao lưu Driver", "Sao lưu toàn bộ driver hiện tại", "\uE977", ToolCategory.BackupRestore, Green),
        new("bk-data", "Sao lưu Dữ liệu", "Desktop, Documents & thư mục", "\uE74E", ToolCategory.BackupRestore, Green),
        new("bk-zalo", "Sao lưu Zalo", "Lưu trữ dữ liệu & tin nhắn Zalo", "\uE8B7", ToolCategory.BackupRestore, Green),
        new("bk-winpe", "Tạo WinPE Boot", "Tạo USB cứu hộ & cài Windows", "\uE88E", ToolCategory.BackupRestore, Green),
        new("bk-fix-office", "Fix lỗi Word / Excel", "Khắc phục lỗi khởi động Office", "\uE8A5", ToolCategory.BackupRestore, Green),

        // Cài đặt
        new("inst-apps", "Cài đặt phần mềm", "Bộ ứng dụng văn phòng cơ bản", "\uE90F", ToolCategory.Install, Amber),
        new("inst-local", "Bộ cài trên ổ đĩa", "Chọn và mở bộ cài có sẵn trên ổ cứng/USB", "\uE8B7", ToolCategory.Install, Amber),
        new("inst-office", "Cài đặt MS Office", "Cài đặt nhanh các phiên bản Office", "\uE821", ToolCategory.Install, Amber),
        new("inst-autowin", "Cài Win tự động", "Triển khai cài đặt Windows nhanh", "\uE945", ToolCategory.Install, Amber),
        new("inst-avl", "Kho App AVL", "Thư viện phần mềm chọn lọc AVL", "\uE71D", ToolCategory.Install, Amber),
        new("inst-mh", "Kho App MH", "Bộ phần mềm tổng hợp Minh Hải", "\uE8F1", ToolCategory.Install, Amber),
        new("inst-iso", "Kho ISO Windows", "Tải bộ cài Windows chính thức", "\uE958", ToolCategory.Install, Amber),

        // Tiện ích khác
        new("util-clean", "Xóa rác máy tính", "Dọn file tạm & giải phóng ổ đĩa", "\uE74D", ToolCategory.Utilities, Cyan),
        new("util-files", "Quản lý File / Folder", "Kiểm tra dung lượng & quản lý tệp", "\uE8B7", ToolCategory.Utilities, Cyan),
        new("util-update-toggle", "Bật / Tắt Update", "Quản lý Windows Update linh hoạt", "\uE895", ToolCategory.Utilities, Cyan),
        new("util-sku", "Nạp Sku Win/Office", "Nạp gói chứng chỉ SKU hệ thống", "\uE8A1", ToolCategory.Utilities, Cyan),
        new("util-check", "Check - Test", "Kiểm tra bàn phím, loa, màn hình", "\uE721", ToolCategory.Utilities, Cyan),
        new("util-defender", "Windows Defender", "Cấu hình nhanh trình bảo vệ", "\uEA18", ToolCategory.Utilities, Cyan),
        new("util-tumt", "Tăng tốc máy tính", "Dọn rác, giải phóng RAM, tối ưu hiệu năng & khởi động", "\uE9D9", ToolCategory.Utilities, Cyan),
        new("util-disk", "Phân vùng ổ cứng", "Chia, gộp & kiểm tra phân vùng", "\uEDA2", ToolCategory.Utilities, Cyan),
        new("util-irst", "Kho Driver IRST", "Driver Intel RST cho ổ cứng NVMe", "\uE945", ToolCategory.Utilities, Cyan),
        new("util-update-info", "Thông tin Update", "Xem lịch sử & phiên bản cập nhật", "\uE70F", ToolCategory.Utilities, Cyan),
        new("util-performance", "Tối ưu hiệu năng", "Quản lý power plan, startup & file tạm", "\uE945", ToolCategory.Utilities, Cyan)
    ];
}
