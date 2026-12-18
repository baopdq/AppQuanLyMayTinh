using System.ComponentModel;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;

namespace TienIchCaiWinAdminLTE.Services;

public sealed record SystemPerformanceSample(
    double? CpuPercent,
    double? MemoryPercent,
    double? UsedMemoryGb,
    double? TotalMemoryGb,
    double? ReceiveMegabitsPerSecond,
    double? SendMegabitsPerSecond,
    IReadOnlyList<DrivePerformanceSample> Drives,
    IReadOnlyList<GpuPerformanceSample> Gpus
);

public sealed record DrivePerformanceSample(
    string Name,
    double ActivityPercent,
    double FreeGb,
    double TotalGb
);

public sealed class SystemPerformanceMonitor : IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    private struct SystemFileTime
    {
        public uint LowDateTime;
        public uint HighDateTime;

        public readonly ulong ToUInt64() => ((ulong)HighDateTime << 32) | LowDateTime;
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

    private readonly record struct NetworkTotals(ulong Received, ulong Sent);

    private static readonly double BytesPerGigabyte = 1024d * 1024 * 1024;
    private readonly Stopwatch _networkSampleClock = Stopwatch.StartNew();
    private bool _hasCpuBaseline;
    private ulong _lastIdleTime;
    private ulong _lastKernelTime;
    private ulong _lastUserTime;
    private NetworkTotals? _lastNetworkTotals;
    private readonly GpuPerformanceMonitor _gpuMonitor = new();
    private IntPtr _diskQuery;
    private IntPtr _diskCounter;
    private bool _diskMonitorAvailable;

    public string? GpuError => _gpuMonitor.Error;

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemTimes(
        out SystemFileTime idleTime,
        out SystemFileTime kernelTime,
        out SystemFileTime userTime);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);

    [StructLayout(LayoutKind.Sequential)]
    private struct PdhCounterValue
    {
        public uint Status;
        public double DoubleValue;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PdhCounterValueItem
    {
        public IntPtr Name;
        public PdhCounterValue Value;
    }

    private const uint PdhMoreData = 0x800007D2;
    private const uint PdhFormatDouble = 0x00000200;
    private const uint PdhValidData = 0;
    private const uint PdhNewData = 1;

    [DllImport("pdh.dll", EntryPoint = "PdhOpenQueryW", PreserveSig = true)]
    private static extern uint PdhOpenQuery(IntPtr dataSource, UIntPtr userData, out IntPtr query);

    [DllImport("pdh.dll", EntryPoint = "PdhAddEnglishCounterW", CharSet = CharSet.Unicode, PreserveSig = true)]
    private static extern uint PdhAddEnglishCounter(
        IntPtr query,
        string counterPath,
        UIntPtr userData,
        out IntPtr counter);

    [DllImport("pdh.dll", EntryPoint = "PdhCollectQueryData", PreserveSig = true)]
    private static extern uint PdhCollectQueryData(IntPtr query);

    [DllImport("pdh.dll", EntryPoint = "PdhGetFormattedCounterArrayW", CharSet = CharSet.Unicode, PreserveSig = true)]
    private static extern uint PdhGetFormattedCounterArray(
        IntPtr counter,
        uint format,
        ref uint bufferSize,
        out uint itemCount,
        IntPtr items);

    [DllImport("pdh.dll", EntryPoint = "PdhCloseQuery", PreserveSig = true)]
    private static extern uint PdhCloseQuery(IntPtr query);

    public SystemPerformanceMonitor()
    {
        InitializeDiskMonitor();
    }

    public SystemPerformanceSample Capture()
    {
        double? cpuPercent = ReadCpuPercent();
        var (memoryPercent, usedMemoryGb, totalMemoryGb) = ReadMemoryUsage();
        var (receiveMbps, sendMbps) = ReadNetworkRates();
        IReadOnlyList<DrivePerformanceSample> drives = ReadDriveUsage();
        IReadOnlyList<GpuPerformanceSample> gpus = _gpuMonitor.Capture();

        return new SystemPerformanceSample(
            cpuPercent,
            memoryPercent,
            usedMemoryGb,
            totalMemoryGb,
            receiveMbps,
            sendMbps,
            drives,
            gpus);
    }

    public void Dispose()
    {
        _gpuMonitor.Dispose();
        CloseDiskQuery();
        GC.SuppressFinalize(this);
    }

    private double? ReadCpuPercent()
    {
        if (!GetSystemTimes(out var idle, out var kernel, out var user))
            throw new Win32Exception(Marshal.GetLastWin32Error());

        ulong idleValue = idle.ToUInt64();
        ulong kernelValue = kernel.ToUInt64();
        ulong userValue = user.ToUInt64();

        if (!_hasCpuBaseline)
        {
            SaveCpuBaseline(idleValue, kernelValue, userValue);
            return null;
        }

        ulong idleDelta = idleValue - _lastIdleTime;
        ulong kernelDelta = kernelValue - _lastKernelTime;
        ulong userDelta = userValue - _lastUserTime;
        SaveCpuBaseline(idleValue, kernelValue, userValue);

        ulong totalDelta = kernelDelta + userDelta;
        if (totalDelta == 0)
            return null;

        ulong busyDelta = totalDelta > idleDelta ? totalDelta - idleDelta : 0;
        return Math.Clamp(busyDelta * 100d / totalDelta, 0d, 100d);
    }

    private void SaveCpuBaseline(ulong idle, ulong kernel, ulong user)
    {
        _lastIdleTime = idle;
        _lastKernelTime = kernel;
        _lastUserTime = user;
        _hasCpuBaseline = true;
    }

    private static (double? Percent, double? UsedGb, double? TotalGb) ReadMemoryUsage()
    {
        var status = MemoryStatusEx.Create();
        if (!GlobalMemoryStatusEx(ref status))
            throw new Win32Exception(Marshal.GetLastWin32Error());
        if (status.TotalPhysical == 0)
            return (null, null, null);

        ulong usedBytes = status.TotalPhysical - status.AvailablePhysical;
        return (
            Math.Clamp(usedBytes * 100d / status.TotalPhysical, 0d, 100d),
            usedBytes / BytesPerGigabyte,
            status.TotalPhysical / BytesPerGigabyte);
    }

    private (double? ReceiveMbps, double? SendMbps) ReadNetworkRates()
    {
        NetworkTotals? currentTotals = ReadNetworkTotals();
        double elapsedSeconds = _networkSampleClock.Elapsed.TotalSeconds;
        _networkSampleClock.Restart();

        if (currentTotals is null)
        {
            _lastNetworkTotals = null;
            return (null, null);
        }

        NetworkTotals current = currentTotals.Value;
        NetworkTotals? previous = _lastNetworkTotals;
        _lastNetworkTotals = current;
        if (previous is null || elapsedSeconds <= 0)
            return (null, null);

        if (current.Received < previous.Value.Received || current.Sent < previous.Value.Sent)
            return (null, null);

        double receiveMbps = (current.Received - previous.Value.Received) * 8d / 1_000_000d / elapsedSeconds;
        double sendMbps = (current.Sent - previous.Value.Sent) * 8d / 1_000_000d / elapsedSeconds;
        return (receiveMbps, sendMbps);
    }

    private static NetworkTotals? ReadNetworkTotals()
    {
        try
        {
            ulong received = 0;
            ulong sent = 0;
            foreach (NetworkInterface networkInterface in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (networkInterface.OperationalStatus != OperationalStatus.Up
                    || networkInterface.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                {
                    continue;
                }

                IPInterfaceStatistics statistics = networkInterface.GetIPStatistics();
                received += (ulong)statistics.BytesReceived;
                sent += (ulong)statistics.BytesSent;
            }

            return new NetworkTotals(received, sent);
        }
        catch (NetworkInformationException)
        {
            return null;
        }
    }

    private IReadOnlyList<DrivePerformanceSample> ReadDriveUsage()
    {
        var drives = new List<DrivePerformanceSample>();
        Dictionary<string, double> activityByDrive = ReadDiskActivity();
        foreach (DriveInfo drive in DriveInfo.GetDrives())
        {
            if (!drive.IsReady
                || (drive.DriveType != DriveType.Fixed && drive.DriveType != DriveType.Removable))
            {
                continue;
            }

            long totalBytes = drive.TotalSize;
            if (totalBytes <= 0)
                continue;

            long freeBytes = drive.AvailableFreeSpace;
            double activityPercent = activityByDrive.TryGetValue(drive.Name.TrimEnd('\\'), out double activity)
                ? Math.Clamp(activity, 0d, 100d)
                : 0d;
            drives.Add(new DrivePerformanceSample(
                drive.Name.TrimEnd('\\'),
                activityPercent,
                freeBytes / BytesPerGigabyte,
                totalBytes / BytesPerGigabyte));
        }

        return drives.OrderBy(drive => drive.Name, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private void InitializeDiskMonitor()
    {
        try
        {
            uint status = PdhOpenQuery(IntPtr.Zero, UIntPtr.Zero, out _diskQuery);
            if (status != 0)
                return;

            status = PdhAddEnglishCounter(
                _diskQuery,
                @"\LogicalDisk(*)\% Disk Time",
                UIntPtr.Zero,
                out _diskCounter);
            if (status != 0)
            {
                CloseDiskQuery();
                return;
            }

            status = PdhCollectQueryData(_diskQuery);
            _diskMonitorAvailable = status == 0;
        }
        catch (DllNotFoundException)
        {
            _diskMonitorAvailable = false;
            CloseDiskQuery();
        }
        catch (EntryPointNotFoundException)
        {
            _diskMonitorAvailable = false;
            CloseDiskQuery();
        }
    }

    private Dictionary<string, double> ReadDiskActivity()
    {
        var result = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        if (!_diskMonitorAvailable)
            return result;

        try
        {
            if (PdhCollectQueryData(_diskQuery) != 0)
                return result;

            uint bufferSize = 0;
            uint itemCount;
            uint status = PdhGetFormattedCounterArray(
                _diskCounter,
                PdhFormatDouble,
                ref bufferSize,
                out itemCount,
                IntPtr.Zero);
            if (status != PdhMoreData || bufferSize == 0)
                return result;

            IntPtr buffer = Marshal.AllocHGlobal(checked((int)bufferSize));
            try
            {
                status = PdhGetFormattedCounterArray(
                    _diskCounter,
                    PdhFormatDouble,
                    ref bufferSize,
                    out itemCount,
                    buffer);
                if (status != 0)
                    return result;

                int itemSize = Marshal.SizeOf<PdhCounterValueItem>();
                for (uint i = 0; i < itemCount; i++)
                {
                    IntPtr itemAddress = IntPtr.Add(buffer, checked((int)i * itemSize));
                    var item = Marshal.PtrToStructure<PdhCounterValueItem>(itemAddress);
                    if (item.Value.Status is not (PdhValidData or PdhNewData)
                        || !double.IsFinite(item.Value.DoubleValue))
                    {
                        continue;
                    }

                    string instanceName = (Marshal.PtrToStringUni(item.Name) ?? string.Empty).Trim();
                    if (instanceName.Length == 2 && instanceName[1] == ':')
                    {
                        result[instanceName] = item.Value.DoubleValue;
                    }
                }
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
        catch (InvalidOperationException)
        {
            // Keep the remaining metrics available if the disk counter cannot be read.
        }

        return result;
    }

    private void CloseDiskQuery()
    {
        if (_diskQuery != IntPtr.Zero)
        {
            PdhCloseQuery(_diskQuery);
            _diskQuery = IntPtr.Zero;
            _diskCounter = IntPtr.Zero;
        }
        _diskMonitorAvailable = false;
    }
}
