using System.Text.Json;

namespace TienIchCaiWinAdminLTE.Services;

public sealed class AppSettings
{
    public bool IsDark { get; set; } = true;
    public bool IsSidebarCollapsed { get; set; }
    public int ActiveCategory { get; set; }
    public int WindowWidth { get; set; } = 1080;
    public int WindowHeight { get; set; } = 720;
    public bool IsWindowMaximized { get; set; }
    public string SearchText { get; set; } = "";
    public string PrinterName { get; set; } = "";
    public string PrinterIp { get; set; } = "";
    public string PrinterDriver { get; set; } = "";
    public DateTime LastUpdatedUtc { get; set; } = DateTime.UtcNow;
}

public static class AppSettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private static readonly string LocalDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "TienIchCaiWinAdminLTE");

    private static readonly string LocalSettingsPath = Path.Combine(LocalDirectory, "settings.json");

    private static readonly List<string> AccountPaths = BuildAccountPaths();

    public static AppSettings Load()
    {
        var candidates = new[] { LocalSettingsPath }.Concat(AccountPaths).Distinct(StringComparer.OrdinalIgnoreCase);
        AppSettings? newest = null;

        foreach (var path in candidates)
        {
            var settings = Read(path);
            if (settings is null) continue;
            if (newest is null || settings.LastUpdatedUtc > newest.LastUpdatedUtc)
                newest = settings;
        }

        return newest ?? new AppSettings();
    }

    public static void Save(AppSettings settings)
    {
        settings.LastUpdatedUtc = DateTime.UtcNow;
        string json = JsonSerializer.Serialize(settings, JsonOptions);

        Directory.CreateDirectory(LocalDirectory);
        File.WriteAllText(LocalSettingsPath, json);

        foreach (var path in AccountPaths)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, json);
            }
            catch
            {
            }
        }
    }

    public static bool Export(string filePath)
    {
        try
        {
            var settings = Load();
            settings.LastUpdatedUtc = DateTime.UtcNow;
            File.WriteAllText(filePath, JsonSerializer.Serialize(settings, JsonOptions));
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static AppSettings? Import(string filePath)
    {
        var settings = Read(filePath);
        if (settings is null) return null;

        settings.LastUpdatedUtc = DateTime.UtcNow;
        Save(settings);
        return settings;
    }

    private static AppSettings? Read(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), JsonOptions);
        }
        catch
        {
            return null;
        }
    }

    private static List<string> BuildAccountPaths()
    {
        var paths = new List<string>();

        foreach (var environmentName in new[] { "OneDrive", "OneDriveCommercial", "OneDriveConsumer" })
        {
            string? root = Environment.GetEnvironmentVariable(environmentName);
            if (!string.IsNullOrWhiteSpace(root))
            {
                paths.Add(Path.Combine(root, "TienIchCaiWinAdminLTE", "settings.json"));
            }
        }

        return paths;
    }
}
