# Tiện ích hỗ trợ cài đặt Windows - Office (AdminLTE UI)

Ứng dụng desktop Windows (**v5.0.0.5**) viết bằng **C# / .NET 8 Windows Forms** với giao diện lấy cảm hứng từ **AdminLTE** (hỗ trợ Dark/Light theme, thanh bên thu gọn, tìm kiếm nhanh công cụ), tổng hợp các công cụ hỗ trợ cài đặt, tối ưu, sao lưu và kiểm tra phần cứng/hệ thống cho kỹ thuật viên và người dùng Windows 10/11.

---

## Tính năng chính

Ứng dụng gồm **30 công cụ** được chia thành **4 nhóm**:

### 1. Hệ thống (6 công cụ)
- **Check thông tin máy**: Hiển thị thông tin CPU, RAM, GPU, ổ cứng và biểu đồ theo dõi hiệu năng trực tiếp.
- **Thiết lập Windows**: Truy cập nhanh các mục cá nhân hóa trong Windows Settings và tinh chỉnh nhanh (hiện đuôi file & tệp ẩn, bật menu chuột phải kiểu Windows 10 trên Windows 11, bật gói nguồn High Performance, mở Control Panel, khởi động lại Explorer).
- **Thiết lập Office**: Kiểm tra phiên bản Office đã cài, mở Repair (Programs and Features), mở Word/Excel ở chế độ Safe Mode.
- **Thiết lập Máy in**: Quản lý, chia sẻ và hỗ trợ sửa lỗi máy in mạng.
- **Tắt Bitlocker**: Kiểm tra trạng thái mã hóa và tắt BitLocker ổ đĩa qua `manage-bde`.
- **Kích hoạt Win - Office**: Kiểm tra tình trạng bản quyền hợp pháp và mở trang nhập key bản quyền.

### 2. Sao lưu - Khôi phục (6 công cụ)
- **Sao lưu Wifi**: Xuất và khôi phục hồ sơ/mật khẩu Wi-Fi.
- **Sao lưu Driver**: Sao lưu toàn bộ driver hiện có trên máy.
- **Sao lưu Dữ liệu**: Sao lưu nhanh các thư mục dữ liệu người dùng (Desktop, Documents, v.v.).
- **Sao lưu Zalo**: Hỗ trợ lưu trữ dữ liệu Zalo.
- **Tạo WinPE Boot**: Hỗ trợ tạo USB cứu hộ và cài đặt Windows.
- **Fix lỗi Word / Excel**: Khắc phục lỗi khởi động Office (bao gồm sao lưu và reset mẫu `Normal.dotm`).

### 3. Cài đặt (7 công cụ)
- **Cài đặt phần mềm**: Cài đặt tự động các ứng dụng phổ biến qua **Winget**.
- **Bộ cài trên ổ đĩa**: Quét, chọn và mở trực tiếp các bộ cài có sẵn trên ổ cứng hoặc USB.
- **Cài đặt MS Office**: Hỗ trợ cài Microsoft 365 qua Winget hoặc triển khai Office LTSC bằng Office Tool Plus.
- **Cài Win tự động**: Tạo nhanh file `autounattend.xml` (hỗ trợ bỏ qua kiểm tra TPM/Secure Boot) để đặt vào USB cài Windows.
- **Kho App AVL**: Bộ phần mềm kỹ thuật, kiểm tra phần cứng và tạo USB Boot.
- **Kho App MH**: Bộ tiện ích kỹ thuật viên chọn lọc (Minh Hải).
- **Kho ISO Windows**: Liên kết tải bộ cài Windows 10/11 & LTSC chính thức từ Microsoft.

### 4. Tiện ích khác (11 công cụ)
- **Xóa rác máy tính**: Dọn dẹp `%TEMP%`, `C:\Windows\Temp` và mở Disk Cleanup (`cleanmgr`).
- **Quản lý File / Folder**: Phân tích dung lượng các thư mục gốc trên ổ `C:\` và mở nhanh File Explorer.
- **Bật / Tắt Update**: Quản lý Windows Update linh hoạt.
- **Nạp Sku Win/Office**: Hỗ trợ nạp chứng chỉ SKU hệ thống.
- **Check - Test**: Kiểm tra bàn phím, loa, màn hình và các thành phần phần cứng cơ bản.
- **Windows Defender**: Cấu hình nhanh trình bảo vệ Windows Defender.
- **Tăng tốc máy tính**: Dọn rác, giải phóng RAM, tối ưu hiệu năng và ứng dụng khởi động cùng hệ thống.
- **Phân vùng ổ cứng**: Quản lý phân vùng ổ đĩa (hỗ trợ tích hợp/mở MiniTool Partition Wizard).
- **Kho Driver IRST**: Liên kết tải driver Intel Rapid Storage Technology (VMD) & AMD NVMe khi cài Windows.
- **Thông tin Update**: Xem lịch sử và phiên bản cập nhật Windows.
- **Tối ưu hiệu năng**: Quản lý Power Plan, Startup và tệp tạm hệ thống.

---

## Yêu cầu hệ thống

- **Hệ điều hành**: Windows 10 hoặc Windows 11 (x64).
- **Quyền hạn**: Ứng dụng tự động yêu cầu chạy với quyền **Administrator** (`runas`) khi khởi động để thực thi các tác vụ hệ thống.
- **.NET Runtime (khi chạy bản build phụ thuộc framework)**: Cần cài [.NET 8.0 Desktop Runtime (x64)](https://dotnet.microsoft.com/download/dotnet/8.0).
- **Nếu máy chưa có .NET 8.0**:
  - **Cách 1 (Khuyên dùng)**: Sử dụng bản đóng gói **Self-Contained** (ví dụ trong thư mục `publish/Windows-x64-SelfContained/`), đã tích hợp sẵn .NET Runtime nên chạy trực tiếp không cần cài đặt thêm.
  - **Cách 2**: Cài nhanh .NET 8.0 Desktop Runtime qua `winget` hoặc từ trang chủ Microsoft:
    ```powershell
    winget install Microsoft.DotNet.DesktopRuntime.8
    ```
- **Môi trường phát triển (khi build từ mã nguồn)**: [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (Windows Desktop).

---

## Cấu trúc dự án

```text
TienIchCaiWinAdminLTE/
├── Controls/          # Các custom control giao diện (AdminControls.cs)
├── Data/              # Danh mục công cụ và kho ứng dụng (ToolCatalog.cs, AppCatalogData.cs)
├── Models/            # Mô hình dữ liệu (ToolItem.cs)
├── Services/          # Dịch vụ hệ thống, giám sát CPU/GPU, ổ đĩa, cấu hình người dùng
├── Theme/             # Bảng màu Dark / Light theo phong cách AdminLTE
├── Views/             # Giao diện chi tiết cho từng công cụ và ToolViewFactory
├── MainForm.cs        # Cửa sổ chính (Sidebar, Navbar, Search, Theme Toggle, Content)
├── Program.cs         # Điểm khởi chạy và kiểm tra nâng quyền Administrator
├── app.manifest       # Cấu hình manifest tương thích Windows 10/11 & DPI
└── TienIchCaiWinAdminLTE.csproj
```

---

## Hướng dẫn Build & Chạy

Mở terminal tại thư mục gốc của dự án và chạy:

```powershell
# Khôi phục & chạy trực tiếp
dotnet run

# Build bản Release
dotnet build -c Release

# Đóng gói publish (phụ thuộc .NET 8.0 trên máy đích)
dotnet publish -c Release

# Đóng gói Self-Contained (chạy trên máy chưa cài .NET 8.0)
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```
