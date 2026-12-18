using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32;

namespace TienIchCaiWinAdminLTE.Services;

public sealed record SystemHardwareInfo(
    string ComputerName,
    string UserName,
    string OsVersion,
    string Architecture,
    string CpuName,
    string RamTotal,
    string GpuSummary,
    string DiskSummary,
    string BiosMode,
    bool IsAdmin
);

public static class SystemCommandService
{
    public static bool IsAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var principal = new WindowsPrincipal(identity);
        return principal.IsInRole(WindowsBuiltInRole.Administrator);
    }

    public static async Task<(int ExitCode, string Output)> RunProcessAsync(
        string fileName,
        string arguments,
        Action<string>? onOutput = null,
        CancellationToken ct = default)
    {
        var sb = new StringBuilder();
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            },
            EnableRaisingEvents = true
        };

        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is null) return;
            string clean = StripAnsiAndControlCharacters(e.Data);
            if (string.IsNullOrWhiteSpace(clean)) return;
            sb.AppendLine(clean);
            onOutput?.Invoke(clean);
        };
        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is null) return;
            string clean = StripAnsiAndControlCharacters(e.Data);
            if (string.IsNullOrWhiteSpace(clean)) return;
            sb.AppendLine(clean);
            onOutput?.Invoke(clean);
        };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        await process.WaitForExitAsync(ct);
        return (process.ExitCode, sb.ToString());
    }

    private static string StripAnsiAndControlCharacters(string value)
    {
        value = System.Text.RegularExpressions.Regex.Replace(value, @"\u001B\[[0-?]*[ -/]*[@-~]", "");
        return value.Replace('\r', ' ').Replace('\n', ' ').Trim();
    }

    public static void LaunchShell(string fileName, string arguments = "", bool runAsAdmin = false)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                UseShellExecute = true
            };
            if (runAsAdmin && !IsAdministrator())
            {
                psi.Verb = "runas";
            }
            Process.Start(psi);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không thể mở: {ex.Message}", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;

        public static MemoryStatusEx Create() => new() { Length = (uint)Marshal.SizeOf<MemoryStatusEx>() };
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);

    public static async Task<SystemHardwareInfo> GetHardwareInfoAsync()
    {
        string cpu = ReadRegistryValue(
            Registry.LocalMachine,
            @"HARDWARE\DESCRIPTION\System\CentralProcessor\0",
            "ProcessorNameString") ?? "Không xác định";

        string osName = ReadRegistryValue(
            Registry.LocalMachine,
            @"SOFTWARE\Microsoft\Windows NT\CurrentVersion",
            "ProductName") ?? Environment.OSVersion.ToString();

        string displayVersion = ReadRegistryValue(
            Registry.LocalMachine,
            @"SOFTWARE\Microsoft\Windows NT\CurrentVersion",
            "DisplayVersion") ?? "";

        string build = ReadRegistryValue(
            Registry.LocalMachine,
            @"SOFTWARE\Microsoft\Windows NT\CurrentVersion",
            "CurrentBuildNumber") ?? "";

        if (int.TryParse(build, NumberStyles.Integer, CultureInfo.InvariantCulture, out int buildNumber)
            && buildNumber >= 22000)
        {
            osName = osName.Replace("Windows 10", "Windows 11", StringComparison.OrdinalIgnoreCase);
        }

        string osFull = string.IsNullOrEmpty(displayVersion)
            ? osName
            : $"{osName} {displayVersion} (Build {build})";

        string ram = GetPhysicalMemory();
        string gpu = "Đang kiểm tra...";

        try
        {
            var (exitCode, cimOut) = await RunProcessAsync(
                "powershell",
                "-NoProfile -Command \"$vc = Get-CimInstance Win32_VideoController; foreach ($g in $vc) { $vram = if ($g.AdapterRAM) { [math]::Round($g.AdapterRAM / 1GB, 1) } else { 'N/A' }; Write-Output ('{0} | VRAM: {1} GB | Driver: {2}' -f $g.Name, $vram, $g.DriverVersion) }\"");
            var gpuLines = cimOut.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
            gpu = exitCode == 0 && gpuLines.Length > 0
                ? string.Join(Environment.NewLine, gpuLines.Select(line => line.Trim()))
                : exitCode == 0
                    ? "Không tìm thấy bộ điều khiển đồ họa."
                    : $"Không đọc được thông tin GPU (mã {exitCode}): {cimOut.Trim()}";
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException)
        {
            gpu = $"Không đọc được thông tin GPU: {ex.Message}";
        }

        var drives = DriveInfo.GetDrives()
            .Where(d => d.IsReady && (d.DriveType == DriveType.Fixed || d.DriveType == DriveType.Removable))
            .Select(d => $"{d.Name.TrimEnd('\\')} ({d.TotalFreeSpace / (1024L * 1024 * 1024)} GB trống / {d.TotalSize / (1024L * 1024 * 1024)} GB)");

        string diskSummary = string.Join(" | ", drives);
        string biosMode = File.Exists(@"C:\Windows\System32\winload.efi") ? "UEFI / GPT" : "Legacy / MBR";

        return new SystemHardwareInfo(
            Environment.MachineName,
            Environment.UserName,
            osFull,
            Environment.Is64BitOperatingSystem ? "64-bit (x64)" : "32-bit (x86)",
            cpu.Trim(),
            ram,
            gpu,
            string.IsNullOrEmpty(diskSummary) ? "Không có ổ đĩa" : diskSummary,
            biosMode,
            IsAdministrator()
        );
    }

    public sealed record WifiCredential(string Ssid, string Password);

    public static async Task<IReadOnlyList<WifiCredential>> GetSavedWifiCredentialsAsync(Action<string>? onOutput = null)
    {
        var (profileExitCode, profileOutput) = await RunProcessAsync("netsh", "wlan show profiles", onOutput: null);
        if (profileExitCode != 0)
        {
            onOutput?.Invoke($"[LỖI] Không thể đọc danh sách Wifi (mã {profileExitCode}).");
            return [];
        }

        var ssids = new List<string>();
        bool userProfiles = false;
        foreach (string rawLine in profileOutput.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            string line = rawLine.Trim();
            if (line.Contains("User profiles", StringComparison.OrdinalIgnoreCase)
                || line.Contains("Profiles of users", StringComparison.OrdinalIgnoreCase)
                || line.Contains("Hồ sơ người dùng", StringComparison.OrdinalIgnoreCase))
            {
                userProfiles = true;
                continue;
            }

            if (!userProfiles)
                continue;

            int colon = line.IndexOf(':');
            if (colon <= 0)
                continue;

            string ssid = line[(colon + 1)..].Trim();
            if (ssid.Length == 0 || ssid.Equals("<None>", StringComparison.OrdinalIgnoreCase))
                continue;

            if (!ssids.Contains(ssid, StringComparer.OrdinalIgnoreCase))
                ssids.Add(ssid);
        }

        if (ssids.Count == 0)
        {
            foreach (string rawLine in profileOutput.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
            {
                string line = rawLine.Trim();
                if (!line.Contains("All User Profile", StringComparison.OrdinalIgnoreCase)
                    && !line.Contains("Current User Profile", StringComparison.OrdinalIgnoreCase))
                    continue;

                int colon = line.IndexOf(':');
                if (colon > 0)
                {
                    string ssid = line[(colon + 1)..].Trim();
                    if (ssid.Length > 0 && !ssids.Contains(ssid, StringComparer.OrdinalIgnoreCase))
                        ssids.Add(ssid);
                }
            }
        }

        var credentials = new List<WifiCredential>();
        foreach (string ssid in ssids)
        {
            string arguments = $"wlan show profile name=\"{ssid.Replace("\"", "\"\"")}\" key=clear";
            var (exitCode, detailOutput) = await RunProcessAsync("netsh", arguments, onOutput: null);
            string password = "Không có mật khẩu/mạng mở";
            if (exitCode == 0)
            {
                foreach (string rawLine in detailOutput.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
                {
                    string line = rawLine.Trim();
                    if (!line.Contains("Key Content", StringComparison.OrdinalIgnoreCase)
                        && !line.Contains("Nội dung khóa", StringComparison.OrdinalIgnoreCase)
                        && !line.Contains("Mật khẩu", StringComparison.OrdinalIgnoreCase))
                        continue;

                    int colon = line.IndexOf(':');
                    if (colon >= 0)
                    {
                        string value = line[(colon + 1)..].Trim();
                        if (value.Length > 0)
                            password = value;
                        break;
                    }
                }
            }
            credentials.Add(new WifiCredential(ssid, password));
        }

        onOutput?.Invoke($"[OK] Đã đọc {credentials.Count} cấu hình Wifi.");
        return credentials;
    }

    public static async Task BackupUserAndSoftwareFilesAsync(
        string destinationRoot,
        Action<string>? onOutput = null,
        ISet<string>? selectedFolders = null,
        ISet<string>? selectedSoftware = null,
        ISet<string>? selectedUserFolders = null,
        CancellationToken cancellationToken = default)
    {
        selectedFolders ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Desktop", "Documents", "Downloads", "Pictures", "Videos", "Music", "OneDrive"
        };
        selectedSoftware ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var userFolders = new Dictionary<string, string?>
        {
            ["Desktop"] = Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
            ["Documents"] = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            ["Downloads"] = GetKnownFolderPath(KnownFolder.Downloads),
            ["Pictures"] = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
            ["Videos"] = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
            ["Music"] = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),
            ["OneDrive"] = GetOneDriveFolder()
        };

        var foldersToBackup = selectedUserFolders is null
            ? userFolders
                .Where(x => selectedFolders.Contains(x.Key))
                .Select(x => (FolderName: x.Key, FolderPath: x.Value))
                .ToList()
            : selectedUserFolders
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(path => (
                    FolderName: Path.GetFileName(Path.TrimEndingDirectorySeparator(path)),
                    FolderPath: (string?)path))
                .ToList();

        int copiedFolders = 0;
        foreach (var (folderName, folderPath) in foldersToBackup)
        {
            if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
                continue;

            string destFolder = Path.Combine(destinationRoot, "UserFiles", folderName);
            if (IsSameOrChildPath(destFolder, folderPath))
            {
                onOutput?.Invoke($"[LƯU Ý] Bỏ qua {folderPath}: thư mục đích nằm bên trong thư mục nguồn.");
                continue;
            }

            int copied = await CopyDirectoryInAppAsync(folderPath, destFolder, onOutput, cancellationToken);
            if (copied > 0)
                copiedFolders++;
        }

        onOutput?.Invoke($"[OK] Đã sao lưu {copiedFolders} thư mục người dùng (bao gồm thư mục con).");

        var softwareDataRoots = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Zalo"] =
            [
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ZaloPC"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ZaloData"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ZaloPC")
            ],
            ["Chrome"] = [Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Google", "Chrome", "User Data")],
            ["Edge"] = [Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "Edge", "User Data")],
            ["Firefox"] = [Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Mozilla", "Firefox")],
            ["Discord"] = [Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "discord")],
            ["Teams"] = [Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Microsoft", "Teams")],
            ["Telegram"] = [Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Telegram Desktop")],
            ["Notion"] = [Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Notion")],
            ["Obsidian"] = [Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "obsidian")]
        };

        int copiedSoftwareFolders = 0;
        foreach (var software in softwareDataRoots.Where(x => selectedSoftware.Contains(x.Key)))
        {
            foreach (var sourceFolder in software.Value.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (!Directory.Exists(sourceFolder))
                    continue;

                string folderName = new DirectoryInfo(sourceFolder).Name;
                string relativeRoot = sourceFolder.Contains(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), StringComparison.OrdinalIgnoreCase)
                    ? "Roaming"
                    : "Local";
                string destFolder = Path.Combine(destinationRoot, "SoftwareData", software.Key, relativeRoot, folderName);

                int copied = await CopyDirectoryInAppAsync(sourceFolder, destFolder, onOutput, cancellationToken);
                if (copied > 0)
                    copiedSoftwareFolders++;
            }
        }

        var softwareExtensions = new HashSet<string>(
            [".exe", ".msi", ".msix", ".msixbundle", ".appx", ".appxbundle", ".zip", ".rar", ".7z", ".iso"],
            StringComparer.OrdinalIgnoreCase);

        int copiedInstallers = 0;
        foreach (var (folderName, folderPath) in foldersToBackup)
        {
            if (!selectedSoftware.Contains("Installers"))
                continue;
            if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
                continue;

            foreach (var file in Directory.EnumerateFiles(folderPath, "*", SearchOption.TopDirectoryOnly))
            {
                if (!softwareExtensions.Contains(Path.GetExtension(file)))
                    continue;

                try
                {
                    string destFile = Path.Combine(destinationRoot, "SoftwareFiles", folderName, Path.GetFileName(file));
                    Directory.CreateDirectory(Path.GetDirectoryName(destFile)!);
                    File.Copy(file, destFile, true);
                    copiedInstallers++;
                }
                catch (Exception ex)
                {
                    onOutput?.Invoke($"[LƯU Ý] Không sao lưu: {file} ({ex.Message})");
                }
            }
        }

        onOutput?.Invoke($"[OK] Đã sao lưu dữ liệu {copiedSoftwareFolders} phần mềm và {copiedInstallers} tệp cài đặt.");
    }

    public static async Task RestoreBackupAsync(
        string backupRoot,
        Action<string>? onOutput = null,
        ISet<string>? selectedFolders = null,
        ISet<string>? selectedSoftware = null)
    {
        selectedFolders ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        selectedSoftware ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (string sourceFolder in selectedFolders)
        {
            if (!Directory.Exists(sourceFolder))
                continue;

            string folderName = Path.GetFileName(Path.TrimEndingDirectorySeparator(sourceFolder));
            string sourceBackup = Path.Combine(backupRoot, "UserFiles", folderName);
            if (!Directory.Exists(sourceBackup))
                continue;

            int copied = await CopyDirectoryInAppAsync(sourceBackup, sourceFolder, onOutput);
            if (copied > 0)
                onOutput?.Invoke($"[OK] Đã khôi phục: {sourceFolder}");
        }

        var softwareRoots = GetSoftwareDataRoots();
        foreach (var software in softwareRoots.Where(x => selectedSoftware.Contains(x.Key)))
        {
            foreach (var sourceInfo in software.Value)
            {
                string relativeRoot = sourceInfo.IsRoaming ? "Roaming" : "Local";
                string softwareBackup = Path.Combine(backupRoot, "SoftwareData", software.Key, relativeRoot, sourceInfo.FolderName);
                if (!Directory.Exists(softwareBackup))
                    continue;

                int copied = await CopyDirectoryInAppAsync(softwareBackup, sourceInfo.Path, onOutput);
                if (copied > 0)
                    onOutput?.Invoke($"[OK] Đã khôi phục dữ liệu {software.Key}: {sourceInfo.Path}");
            }
        }
    }

    public static async Task MoveAppDataToDriveAsync(
        string targetRoot,
        ISet<string> selectedSoftware,
        Action<string>? onOutput = null)
    {
        if (!selectedSoftware.Any())
        {
            onOutput?.Invoke("[LƯU Ý] Chưa chọn phần mềm cần chuyển dữ liệu.");
            return;
        }

        foreach (var software in GetSoftwareDataRoots().Where(x => selectedSoftware.Contains(x.Key)))
        {
            foreach (var sourceInfo in software.Value)
            {
                if (!Directory.Exists(sourceInfo.Path))
                    continue;

                string relativeRoot = sourceInfo.IsRoaming ? "Roaming" : "Local";
                string targetFolder = Path.Combine(targetRoot, "AppData", software.Key, relativeRoot, sourceInfo.FolderName);
                if (IsSameOrChildPath(targetFolder, sourceInfo.Path) || IsSameOrChildPath(sourceInfo.Path, targetRoot))
                {
                    onOutput?.Invoke($"[LƯU Ý] Bỏ qua {sourceInfo.Path}: thư mục đích không hợp lệ.");
                    continue;
                }

                Directory.CreateDirectory(targetFolder);
                int copied = await CopyDirectoryInAppAsync(sourceInfo.Path, targetFolder, onOutput);
                if (copied == 0)
                {
                    onOutput?.Invoke($"[LỖI] Không sao chép được dữ liệu: {sourceInfo.Path}");
                    continue;
                }

                try
                {
                    Directory.Delete(sourceInfo.Path, true);
                }
                catch (Exception ex)
                {
                    onOutput?.Invoke($"[LỖI] Không thể xóa thư mục gốc {sourceInfo.Path}: {ex.Message}");
                    continue;
                }

                await RunProcessAsync(
                    "cmd",
                    $"/d /c mklink /J \"{sourceInfo.Path}\" \"{targetFolder}\"",
                    onOutput);
                onOutput?.Invoke($"[OK] Đã chuyển {sourceInfo.Path} -> {targetFolder}");
            }
        }
    }

    public static async Task<int> CopyDirectoryAsync(
        string sourceDirectory,
        string destinationDirectory,
        Action<string>? onOutput = null,
        CancellationToken cancellationToken = default)
    {
        return await CopyDirectoryInAppAsync(sourceDirectory, destinationDirectory, onOutput, cancellationToken);
    }

    private static async Task<int> CopyDirectoryInAppAsync(
        string sourceDirectory,
        string destinationDirectory,
        Action<string>? onOutput = null,
        CancellationToken cancellationToken = default)
    {
        int copiedFiles = 0;
        int skippedEntries = 0;
        try
        {
            Directory.CreateDirectory(destinationDirectory);
            string probeFile = Path.Combine(destinationDirectory, $".write-test-{Guid.NewGuid():N}.tmp");
            await File.WriteAllTextAsync(probeFile, "", cancellationToken);
            File.Delete(probeFile);

            var pendingDirectories = new Stack<string>();
            pendingDirectories.Push(sourceDirectory);
            while (pendingDirectories.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string currentDirectory = pendingDirectories.Pop();
                IEnumerable<string> entries;
                try
                {
                    entries = Directory.EnumerateFileSystemEntries(currentDirectory).ToArray();
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    skippedEntries++;
                    onOutput?.Invoke($"[LƯU Ý] Bỏ qua thư mục không truy cập được: {currentDirectory} ({ex.Message})");
                    continue;
                }

                foreach (string entry in entries)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    try
                    {
                        FileAttributes attributes = File.GetAttributes(entry);
                        if ((attributes & FileAttributes.ReparsePoint) != 0)
                        {
                            skippedEntries++;
                            continue;
                        }

                        if ((attributes & FileAttributes.Directory) != 0)
                        {
                            pendingDirectories.Push(entry);
                            continue;
                        }

                        string relativePath = Path.GetRelativePath(sourceDirectory, entry);
                        string destinationFile = Path.Combine(destinationDirectory, relativePath);
                        Directory.CreateDirectory(Path.GetDirectoryName(destinationFile)!);
                        await Task.Run(() => File.Copy(entry, destinationFile, true), cancellationToken);
                        copiedFiles++;
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
                    {
                        skippedEntries++;
                        onOutput?.Invoke($"[LƯU Ý] Bỏ qua mục không truy cập được: {entry} ({ex.Message})");
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            onOutput?.Invoke("[ĐÃ HỦY] Sao lưu đã dừng.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DirectoryNotFoundException)
        {
            onOutput?.Invoke($"[LỖI] Không ghi được vào thư mục đích {destinationDirectory}: {ex.Message}");
        }
        if (skippedEntries > 0)
            onOutput?.Invoke($"[LƯU Ý] Đã bỏ qua {skippedEntries} mục bị chặn hoặc là liên kết hệ thống.");
        onOutput?.Invoke($"[OK] Đã sao chép {copiedFiles} tệp từ {sourceDirectory}.");
        return copiedFiles;
    }

    private sealed record SoftwareDataLocation(string Path, string FolderName, bool IsRoaming);

    private static IReadOnlyDictionary<string, SoftwareDataLocation[]> GetSoftwareDataRoots()
    {
        string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        var result = new Dictionary<string, SoftwareDataLocation[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Zalo"] = ZaloLocations(roaming, local),
            ["Chrome"] = [LocalLocation(local, false, "Google", "Chrome", "User Data")],
            ["Edge"] = [LocalLocation(local, false, "Microsoft", "Edge", "User Data")],
            ["Firefox"] = [RoamingLocation(roaming, "Mozilla", "Firefox")],
            ["Discord"] = [RoamingLocation(roaming, "discord")],
            ["Teams"] = [RoamingLocation(roaming, "Microsoft", "Teams")],
            ["Telegram"] = [RoamingLocation(roaming, "Telegram Desktop")],
            ["Notion"] = [RoamingLocation(roaming, "Notion")],
            ["Obsidian"] = [RoamingLocation(roaming, "obsidian")]
        };
        return result;

        static SoftwareDataLocation[] ZaloLocations(string roamingRoot, string localRoot)
        {
            var locations = new List<SoftwareDataLocation>();
            foreach (string folderName in new[] { "ZaloPC", "ZaloData" })
            {
                string roamingPath = Path.Combine(roamingRoot, folderName);
                if (Directory.Exists(roamingPath))
                    locations.Add(new SoftwareDataLocation(roamingPath, folderName, true));
            }
            string localZalo = Path.Combine(localRoot, "ZaloPC");
            if (Directory.Exists(localZalo))
                locations.Add(new SoftwareDataLocation(localZalo, "ZaloPC", false));
            return locations.ToArray();
        }

        static SoftwareDataLocation RoamingLocation(string root, params string[] parts)
        {
            string path = parts.Aggregate(root, Path.Combine);
            return new SoftwareDataLocation(path, Path.GetFileName(path), true);
        }

        static SoftwareDataLocation LocalLocation(string root, bool isRoaming, params string[] parts)
        {
            string path = parts.Aggregate(root, Path.Combine);
            return new SoftwareDataLocation(path, Path.GetFileName(path), isRoaming);
        }
    }

    private static bool IsSameOrChildPath(string candidatePath, string parentPath)
    {
        string candidate = Path.GetFullPath(candidatePath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string parent = Path.GetFullPath(parentPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return candidate.Equals(parent, StringComparison.OrdinalIgnoreCase)
            || candidate.StartsWith(parent + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    private static string? GetOneDriveFolder()
    {
        foreach (var name in new[] { "OneDrive", "OneDriveCommercial", "OneDriveConsumer" })
        {
            string? path = Environment.GetEnvironmentVariable(name);
            if (!string.IsNullOrWhiteSpace(path) && Directory.Exists(path))
                return path;
        }

        string defaultOneDrive = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "OneDrive");
        return Directory.Exists(defaultOneDrive) ? defaultOneDrive : null;
    }

    private static class KnownFolder
    {
        public static readonly Guid Downloads = new("374DE290-123F-4565-9164-39C4925E467B");
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHGetKnownFolderPath(
        [MarshalAs(UnmanagedType.LPStruct)] Guid rfid,
        uint dwFlags,
        IntPtr hToken,
        out IntPtr pszPath);

    private static string? GetKnownFolderPath(Guid knownFolderId)
    {
        IntPtr path = IntPtr.Zero;
        try
        {
            int result = SHGetKnownFolderPath(knownFolderId, 0, IntPtr.Zero, out path);
            if (result == 0 && path != IntPtr.Zero)
                return Marshal.PtrToStringUni(path);
            return null;
        }
        finally
        {
            if (path != IntPtr.Zero)
                Marshal.FreeCoTaskMem(path);
        }
    }

    private static string GetPhysicalMemory()
    {
        try
        {
            var status = MemoryStatusEx.Create();
            if (GlobalMemoryStatusEx(ref status) && status.TotalPhysical > 0)
            {
                double ramGb = status.TotalPhysical / (1024d * 1024d * 1024d);
                return $"{ramGb:F1} GB";
            }
        }
        catch
        {
        }

        return "Không xác định";
    }

    public static (double TotalGb, double UsedGb, double AvailableGb, uint LoadPercent) GetMemoryUsageSnapshot()
    {
        try
        {
            var status = MemoryStatusEx.Create();
            if (GlobalMemoryStatusEx(ref status) && status.TotalPhysical > 0)
            {
                const double gb = 1024d * 1024d * 1024d;
                double total = status.TotalPhysical / gb;
                double avail = status.AvailablePhysical / gb;
                double used = Math.Max(0, total - avail);
                return (total, used, avail, status.MemoryLoad);
            }
        }
        catch
        {
        }

        return (0, 0, 0, 0);
    }

    public static (int ProcessCount, double FreedMb) OptimizeMemoryWorkingSets()
    {
        var before = GetMemoryUsageSnapshot();
        int count = 0;

        foreach (var proc in Process.GetProcesses())
        {
            try
            {
                if (proc.SessionId == 0) continue; // Bỏ qua tiến trình hệ thống cốt lõi
                if (EmptyWorkingSet(proc.Handle))
                    count++;
            }
            catch
            {
            }
            finally
            {
                proc.Dispose();
            }
        }

        GC.Collect();
        GC.WaitForPendingFinalizers();
        var after = GetMemoryUsageSnapshot();
        double freedMb = Math.Max(0, (after.AvailableGb - before.AvailableGb) * 1024d);
        return (count, freedMb);
    }

    public static bool EmptyRecycleBinSilent()
    {
        try
        {
            const uint SHERB_NOCONFIRMATION = 0x00000001;
            const uint SHERB_NOPROGRESSUI = 0x00000002;
            const uint SHERB_NOSOUND = 0x00000004;
            int hr = SHEmptyRecycleBin(IntPtr.Zero, null, SHERB_NOCONFIRMATION | SHERB_NOPROGRESSUI | SHERB_NOSOUND);
            return hr == 0;
        }
        catch
        {
            return false;
        }
    }

    [DllImport("psapi.dll", SetLastError = true)]
    private static extern bool EmptyWorkingSet(IntPtr hProcess);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHEmptyRecycleBin(IntPtr hwnd, string? pszRootPath, uint dwFlags);

    private static string? ReadRegistryValue(RegistryKey root, string subKey, string valueName)
    {
        try
        {
            using var key = root.OpenSubKey(subKey);
            return key?.GetValue(valueName)?.ToString();
        }
        catch
        {
            return null;
        }
    }
}
