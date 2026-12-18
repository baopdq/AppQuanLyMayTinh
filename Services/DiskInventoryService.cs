using System.Text;
using System.Text.Json;

namespace TienIchCaiWinAdminLTE.Services;

public sealed class DiskInventory
{
    public int Number { get; set; }
    public string Name { get; set; } = "";
    public string SerialNumber { get; set; } = "";
    public string BusType { get; set; } = "";
    public string PartitionStyle { get; set; } = "";
    public string HealthStatus { get; set; } = "";
    public string OperationalStatus { get; set; } = "";
    public long SizeBytes { get; set; }
    public long LargestFreeExtentBytes { get; set; }
    public long LogicalSectorSize { get; set; }
    public long PhysicalSectorSize { get; set; }
    public bool IsBoot { get; set; }
    public bool IsSystem { get; set; }
    public bool IsOffline { get; set; }
    public bool IsReadOnly { get; set; }
    public List<DiskPartitionInventory> Partitions { get; set; } = [];
}

public sealed class DiskPartitionInventory
{
    public int DiskNumber { get; set; }
    public int PartitionNumber { get; set; }
    public string DriveLetter { get; set; } = "";
    public string Label { get; set; } = "";
    public string FileSystem { get; set; } = "";
    public string PartitionType { get; set; } = "";
    public string Status { get; set; } = "";
    public long SizeBytes { get; set; }
    public long OffsetBytes { get; set; }
    public long? FreeBytes { get; set; }
    public long AllocationUnitSize { get; set; }
    public string VolumeHealth { get; set; } = "";
    public string VolumeStatus { get; set; } = "";
    public string AccessPaths { get; set; } = "";
    public bool IsBoot { get; set; }
    public bool IsSystem { get; set; }
    public bool IsHidden { get; set; }
    public bool IsReadOnly { get; set; }

    public long? UsedBytes => FreeBytes.HasValue
        ? Math.Max(0, SizeBytes - FreeBytes.Value)
        : null;

    public double? UsedPercent => FreeBytes.HasValue && SizeBytes > 0
        ? Math.Clamp((double)UsedBytes!.Value / SizeBytes * 100, 0, 100)
        : null;
}

public sealed class DiskInventoryResponse
{
    public List<DiskInventory> Disks { get; set; } = [];
}

public static class DiskInventoryService
{
    private const string QueryScript = """
        $ErrorActionPreference = 'Stop'
        $ProgressPreference = 'SilentlyContinue'
        [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
        $disks = @(Get-Disk | Sort-Object Number | ForEach-Object {
            $disk = $_
            $partitions = @(Get-Partition -DiskNumber $disk.Number -ErrorAction SilentlyContinue |
                Sort-Object PartitionNumber | ForEach-Object {
                    $partition = $_
                    $volume = Get-Volume -Partition $partition -ErrorAction SilentlyContinue | Select-Object -First 1
                    [pscustomobject]@{
                        DiskNumber = [int]$partition.DiskNumber
                        PartitionNumber = [int]$partition.PartitionNumber
                        DriveLetter = if ($partition.DriveLetter) { [string]$partition.DriveLetter } else { '' }
                        Label = if ($volume) { [string]$volume.FileSystemLabel } else { '' }
                        FileSystem = if ($volume) { [string]$volume.FileSystem } else { '' }
                        PartitionType = [string]$partition.Type
                        Status = (@($partition.OperationalStatus) -join ', ')
                        SizeBytes = [long]$partition.Size
                        OffsetBytes = [long]$partition.Offset
                        FreeBytes = if ($volume) { [long]$volume.SizeRemaining } else { $null }
                        AllocationUnitSize = if ($volume) { [long]$volume.AllocationUnitSize } else { [long]0 }
                        VolumeHealth = if ($volume) { [string]$volume.HealthStatus } else { '' }
                        VolumeStatus = if ($volume) { (@($volume.OperationalStatus) -join ', ') } else { '' }
                        AccessPaths = (@($partition.AccessPaths) -join '; ')
                        IsBoot = [bool]$partition.IsBoot
                        IsSystem = [bool]$partition.IsSystem
                        IsHidden = [bool]$partition.IsHidden
                        IsReadOnly = [bool]$partition.IsReadOnly
                    }
                })

            [pscustomobject]@{
                Number = [int]$disk.Number
                Name = [string]$disk.FriendlyName
                SerialNumber = ([string]$disk.SerialNumber).Trim()
                BusType = [string]$disk.BusType
                PartitionStyle = [string]$disk.PartitionStyle
                HealthStatus = [string]$disk.HealthStatus
                OperationalStatus = (@($disk.OperationalStatus) -join ', ')
                SizeBytes = [long]$disk.Size
                LargestFreeExtentBytes = [long]$disk.LargestFreeExtent
                LogicalSectorSize = [long]$disk.LogicalSectorSize
                PhysicalSectorSize = [long]$disk.PhysicalSectorSize
                IsBoot = [bool]$disk.IsBoot
                IsSystem = [bool]$disk.IsSystem
                IsOffline = [bool]$disk.IsOffline
                IsReadOnly = [bool]$disk.IsReadOnly
                Partitions = $partitions
            }
        })

        ConvertTo-Json -InputObject ([pscustomobject]@{ Disks = $disks }) -Depth 7 -Compress
        """;

    public static async Task<DiskInventoryResponse> GetInventoryAsync(CancellationToken cancellationToken = default)
    {
        string encodedScript = Convert.ToBase64String(Encoding.Unicode.GetBytes(QueryScript));
        var (exitCode, output) = await SystemCommandService.RunProcessAsync(
            "powershell",
            $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand {encodedScript}",
            ct: cancellationToken);

        if (exitCode != 0)
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(output)
                ? $"PowerShell exited with code {exitCode}."
                : output.Trim());

        try
        {
            return JsonSerializer.Deserialize<DiskInventoryResponse>(
                       output,
                       new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                   ?? throw new InvalidDataException("PowerShell returned empty disk inventory data.");
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"Could not parse disk inventory data: {ex.Message}", ex);
        }
    }
}
