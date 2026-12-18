using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace TienIchCaiWinAdminLTE.Services;

public sealed record GpuPerformanceSample(
    string Id,
    string Name,
    double? UsagePercent,
    string? Error
);

public sealed class GpuPerformanceMonitor : IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Luid
    {
        public uint LowPart;
        public int HighPart;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DxgiAdapterDescription
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string Description;
        public Luid AdapterLuid;
        public uint VendorId;
        public uint DeviceId;
        public uint SubSystemId;
        public uint Revision;
        public UIntPtr DedicatedVideoMemory;
        public UIntPtr SharedSystemMemory;
        public uint Flags;
    }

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

    private sealed record GpuAdapter(string Id, string Name);

    [ComImport]
    [Guid("770aae78-f26f-4dba-a829-253c83d1b387")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDXGIFactory1
    {
        [PreserveSig]
        int SetPrivateData(ref Guid name, uint dataSize, IntPtr data);

        [PreserveSig]
        int SetPrivateDataInterface(ref Guid name, IntPtr unknown);

        [PreserveSig]
        int GetPrivateData(ref Guid name, ref uint dataSize, IntPtr data);

        [PreserveSig]
        int GetParent(ref Guid interfaceId, out IntPtr parent);

        [PreserveSig]
        int EnumAdapters(uint adapter, out IntPtr result);

        [PreserveSig]
        int MakeWindowAssociation(IntPtr windowHandle, uint flags);

        [PreserveSig]
        int GetWindowAssociation(out IntPtr windowHandle);

        [PreserveSig]
        int CreateSwapChain(IntPtr device, IntPtr description, out IntPtr swapChain);

        [PreserveSig]
        int CreateSoftwareAdapter(IntPtr module, out IntPtr adapter);

        [PreserveSig]
        int EnumAdapters1(uint adapter, out IDXGIAdapter1 result);

        [PreserveSig]
        [return: MarshalAs(UnmanagedType.Bool)]
        bool IsCurrent();
    }

    [ComImport]
    [Guid("29038f61-3839-4626-91fd-086879011a05")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDXGIAdapter1
    {
        [PreserveSig]
        int SetPrivateData(ref Guid name, uint dataSize, IntPtr data);

        [PreserveSig]
        int SetPrivateDataInterface(ref Guid name, IntPtr unknown);

        [PreserveSig]
        int GetPrivateData(ref Guid name, ref uint dataSize, IntPtr data);

        [PreserveSig]
        int GetParent(ref Guid interfaceId, out IntPtr parent);

        [PreserveSig]
        int EnumOutputs(uint output, out IntPtr result);

        [PreserveSig]
        int GetDesc(out DxgiAdapterDescription description);

        [PreserveSig]
        int CheckInterfaceSupport(ref Guid interfaceId, out long driverVersion);

        [PreserveSig]
        int GetDesc1(out DxgiAdapterDescription description);
    }

    private const uint PdhMoreData = 0x800007D2;
    private const uint PdhFormatDouble = 0x00000200;
    private const uint PdhValidData = 0;
    private const uint PdhNewData = 1;
    private const uint DxgiAdapterFlagRemote = 1;
    private const uint DxgiAdapterFlagSoftware = 2;
    private const int DxgiErrorNotFound = unchecked((int)0x887A0002);

    private static readonly Regex EngineInstancePattern = new(
        @"(?<adapter>luid_0x[0-9a-f]+_0x[0-9a-f]+_phys_\d+)_eng_\d+_engtype_(?<engine>.+)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly IReadOnlyList<GpuAdapter> _adapters;
    private IntPtr _query;
    private IntPtr _counter;
    private string? _error;

    [DllImport("dxgi.dll", EntryPoint = "CreateDXGIFactory1", PreserveSig = true)]
    private static extern int CreateDXGIFactory1(ref Guid interfaceId, out IDXGIFactory1 factory);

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

    public GpuPerformanceMonitor()
    {
        IReadOnlyList<GpuAdapter> adapters = [];
        try
        {
            adapters = EnumerateAdapters();
            _adapters = adapters;
            if (adapters.Count == 0)
            {
                _error = "DXGI không tìm thấy GPU phần cứng.";
                return;
            }

            InitializeCounter();
        }
        catch (Exception ex) when (
            ex is COMException
            or InvalidOperationException
            or DllNotFoundException
            or EntryPointNotFoundException)
        {
            _adapters = adapters;
            _error = $"Không khởi tạo được bộ đo GPU: {ex.Message}";
            CloseQuery();
        }
    }

    public string? Error => _error;

    public IReadOnlyList<GpuPerformanceSample> Capture()
    {
        if (_error is not null)
            return CreateUnavailableSamples(_error);

        try
        {
            EnsurePdhSuccess(PdhCollectQueryData(_query), "lấy mẫu GPU");
            Dictionary<string, double> usageByAdapter = ReadAdapterUsage();
            return _adapters
                .Select(adapter => new GpuPerformanceSample(
                    adapter.Id,
                    adapter.Name,
                    usageByAdapter.TryGetValue(adapter.Id, out double usage)
                        ? Math.Clamp(usage, 0d, 100d)
                        : 0d,
                    null))
                .ToArray();
        }
        catch (InvalidOperationException ex)
        {
            _error = ex.Message;
            return CreateUnavailableSamples(_error);
        }
    }

    public void Dispose()
    {
        CloseQuery();
        GC.SuppressFinalize(this);
    }

    private void InitializeCounter()
    {
        EnsurePdhSuccess(PdhOpenQuery(IntPtr.Zero, UIntPtr.Zero, out _query), "mở GPU performance query");
        EnsurePdhSuccess(
            PdhAddEnglishCounter(
                _query,
                @"\GPU Engine(*)\Utilization Percentage",
                UIntPtr.Zero,
                out _counter),
            "thêm GPU engine counter");
        EnsurePdhSuccess(PdhCollectQueryData(_query), "khởi tạo GPU engine counter");
    }

    private Dictionary<string, double> ReadAdapterUsage()
    {
        var bufferSize = 0u;
        uint itemCount;
        uint status = PdhGetFormattedCounterArray(
            _counter,
            PdhFormatDouble,
            ref bufferSize,
            out itemCount,
            IntPtr.Zero);
        if (status == 0 && itemCount == 0)
            return new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        if (status != PdhMoreData || bufferSize == 0)
            EnsurePdhSuccess(status, "đọc danh sách GPU engine");

        for (int attempt = 0; attempt < 3; attempt++)
        {
            IntPtr buffer = Marshal.AllocHGlobal(checked((int)bufferSize));
            try
            {
                status = PdhGetFormattedCounterArray(
                    _counter,
                    PdhFormatDouble,
                    ref bufferSize,
                    out itemCount,
                    buffer);
                if (status == PdhMoreData)
                    continue;
                EnsurePdhSuccess(status, "đọc giá trị GPU engine");

                var engines = new Dictionary<string, Dictionary<string, double>>(StringComparer.OrdinalIgnoreCase);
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

                    string instanceName = Marshal.PtrToStringUni(item.Name) ?? string.Empty;
                    Match match = EngineInstancePattern.Match(instanceName);
                    if (!match.Success)
                        continue;

                    string adapterId = match.Groups["adapter"].Value;
                    string engineType = match.Groups["engine"].Value;
                    if (!engines.TryGetValue(adapterId, out var engineLoads))
                    {
                        engineLoads = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
                        engines.Add(adapterId, engineLoads);
                    }

                    engineLoads.TryGetValue(engineType, out double currentLoad);
                    engineLoads[engineType] = currentLoad + Math.Max(0d, item.Value.DoubleValue);
                }

                return engines.ToDictionary(
                    adapter => adapter.Key,
                    adapter => adapter.Value.Values.DefaultIfEmpty(0d).Max(),
                    StringComparer.OrdinalIgnoreCase);
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        throw new InvalidOperationException("GPU engine counter list kept changing while it was read.");
    }

    private IReadOnlyList<GpuPerformanceSample> CreateUnavailableSamples(string error) =>
        _adapters.Select(adapter => new GpuPerformanceSample(adapter.Id, adapter.Name, null, error)).ToArray();

    private static IReadOnlyList<GpuAdapter> EnumerateAdapters()
    {
        Guid interfaceId = new("770aae78-f26f-4dba-a829-253c83d1b387");
        int result = CreateDXGIFactory1(ref interfaceId, out IDXGIFactory1 factory);
        if (result < 0)
            Marshal.ThrowExceptionForHR(result);

        var adapters = new List<GpuAdapter>();
        try
        {
            for (uint index = 0; ; index++)
            {
                result = factory.EnumAdapters1(index, out IDXGIAdapter1 adapter);
                if (result == DxgiErrorNotFound)
                    break;
                if (result < 0)
                    Marshal.ThrowExceptionForHR(result);

                try
                {
                    result = adapter.GetDesc1(out DxgiAdapterDescription description);
                    if (result < 0)
                        Marshal.ThrowExceptionForHR(result);
                    if ((description.Flags & (DxgiAdapterFlagRemote | DxgiAdapterFlagSoftware)) != 0)
                        continue;

                    string adapterId =
                        $"luid_0x{unchecked((uint)description.AdapterLuid.HighPart):X8}_0x{description.AdapterLuid.LowPart:X8}_phys_0";
                    adapters.Add(new GpuAdapter(
                        adapterId,
                        string.IsNullOrWhiteSpace(description.Description) ? $"GPU {index}" : description.Description.Trim()));
                }
                finally
                {
                    Marshal.ReleaseComObject(adapter);
                }
            }
        }
        finally
        {
            Marshal.ReleaseComObject(factory);
        }

        return adapters;
    }

    private static void EnsurePdhSuccess(uint status, string action)
    {
        if (status != 0)
            throw new InvalidOperationException($"PDH không thể {action} (mã 0x{status:X8}).");
    }

    private void CloseQuery()
    {
        if (_query == IntPtr.Zero)
            return;

        PdhCloseQuery(_query);
        _query = IntPtr.Zero;
        _counter = IntPtr.Zero;
    }
}
