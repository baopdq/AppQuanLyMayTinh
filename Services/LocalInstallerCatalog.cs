namespace TienIchCaiWinAdminLTE.Services;

public sealed record LocalInstallerItem(string Name, string Category, string FullPath)
{
    public string DisplayName => $"{Category} | {Name} ({Path.GetPathRoot(FullPath)})";
    public bool IsArchive =>
        Path.GetExtension(FullPath).Equals(".zip", StringComparison.OrdinalIgnoreCase)
        || Path.GetExtension(FullPath).Equals(".7z", StringComparison.OrdinalIgnoreCase)
        || Path.GetExtension(FullPath).Equals(".rar", StringComparison.OrdinalIgnoreCase)
        || Path.GetExtension(FullPath).Equals(".iso", StringComparison.OrdinalIgnoreCase);
}

public static class LocalInstallerCatalog
{
    private static readonly string[] SourceFolders =
    [
        "Driver và phần mềm cài driver",
        "Hệ điều hành",
        "Phần mềm học tập",
        "Phần mềm hỗ trợ",
        "Phần mềm Trình duyệt",
        "Phần mềm văn phòng"
    ];

    private static readonly string[] SupportedExtensions =
    [
        ".exe", ".msi", ".msix", ".msixbundle", ".appx", ".appxbundle",
        ".zip", ".7z", ".rar", ".iso"
    ];

    private static readonly string[] ExcludedPathMarkers =
    [
        "crack", "keygen", "medicine", "ssq", "xforce", "solidsquad",
        "thuoc", "activator", "pr0teus", "qthang.net", "patch.exe",
        "file kich hoat"
    ];

    private static readonly Dictionary<string, (string Folder, string File)> PreferredInstallers =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["Google.Chrome"] = ("Phần mềm Trình duyệt", "ChromeSetup.exe"),
            ["CocCoc.CocCoc"] = ("Phần mềm Trình duyệt", "CocCocSetup.exe")
        };

    public static IReadOnlyList<LocalInstallerItem> Discover()
    {
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.ReparsePoint,
            MaxRecursionDepth = 5
        };
        var items = new List<LocalInstallerItem>();

        foreach (var drive in GetCandidateDrives())
        {
            foreach (string sourceFolder in SourceFolders)
            {
                string folderPath = Path.Combine(drive.RootDirectory.FullName, sourceFolder);
                if (!Directory.Exists(folderPath))
                    continue;

                foreach (string filePath in Directory.EnumerateFiles(folderPath, "*", options))
                {
                    if (!SupportedExtensions.Contains(Path.GetExtension(filePath), StringComparer.OrdinalIgnoreCase)
                        || IsExcluded(filePath)
                        || Path.GetFileName(filePath).StartsWith("unins", StringComparison.OrdinalIgnoreCase)
                        || Path.GetFileName(filePath).StartsWith("uninst", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    items.Add(new LocalInstallerItem(
                        Path.GetFileName(filePath),
                        sourceFolder,
                        filePath));
                }
            }
        }

        return items
            .OrderBy(item => item.Category, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
    }

    public static string? FindPreferredInstaller(string packageId)
    {
        if (!PreferredInstallers.TryGetValue(packageId, out var installer))
            return null;

        foreach (var drive in GetCandidateDrives())
        {
            string path = Path.Combine(drive.RootDirectory.FullName, installer.Folder, installer.File);
            if (File.Exists(path) && !IsExcluded(path))
                return path;
        }

        return null;
    }

    private static IEnumerable<DriveInfo> GetCandidateDrives()
    {
        string? appDrive = Path.GetPathRoot(AppContext.BaseDirectory);
        return DriveInfo.GetDrives()
            .Where(drive =>
                drive.IsReady
                && drive.DriveType is DriveType.Fixed or DriveType.Removable)
            .OrderByDescending(drive => string.Equals(
                drive.RootDirectory.FullName,
                appDrive,
                StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsExcluded(string path) =>
        ExcludedPathMarkers.Any(marker => path.Contains(marker, StringComparison.OrdinalIgnoreCase));
}
