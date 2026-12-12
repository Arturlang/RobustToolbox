using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Robust.Server;

/// <summary>
/// The machine's memory load. With a GC heap hard limit, GCMemoryInfo.TotalAvailableMemoryBytes is the limit while
/// MemoryLoadBytes stays the machine's load, so their ratio went over 100 %.
/// </summary>
public static class MachineMemory
{
    private static long _totalBytes = -1;
    private static bool? _heapLimit;

    /// <summary>Percent of the machine's memory in use at the GC of <paramref name="info"/></summary>
    public static double LoadPercent(GCMemoryInfo info) =>
        LoadPercent(info.MemoryLoadBytes, info.TotalAvailableMemoryBytes, HeapLimitSet() ? TotalBytes() : 0);

    /// <param name="physicalBytes">The machine's memory when a heap limit is set, else 0</param>
    public static double LoadPercent(long memoryLoadBytes, long totalAvailableBytes, long physicalBytes)
    {
        var total = physicalBytes > 0 ? physicalBytes : totalAvailableBytes;
        return total > 0 ? 100.0 * memoryLoadBytes / total : 0;
    }

    private static bool HeapLimitSet()
    {
        return _heapLimit ??= Set("GCHeapHardLimit") || Set("GCHeapHardLimitPercent") ||
                              AppContext.GetData("System.GC.HeapHardLimit") != null ||
                              AppContext.GetData("System.GC.HeapHardLimitPercent") != null;

        static bool Set(string name) =>
            !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DOTNET_" + name)) ||
            !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("COMPlus_" + name));
    }

    /// <summary>Physical memory in bytes, or 0 if not known</summary>
    public static long TotalBytes()
    {
        if (_totalBytes >= 0)
            return _totalBytes;

        long total = 0;
        try
        {
            if (OperatingSystem.IsWindows())
            {
                var status = new MemoryStatusEx { Length = (uint)Marshal.SizeOf<MemoryStatusEx>() };
                if (GlobalMemoryStatusEx(ref status))
                    total = (long)status.TotalPhys;
            }
            else if (OperatingSystem.IsLinux())
            {
                foreach (var line in File.ReadLines("/proc/meminfo"))
                {
                    if (!line.StartsWith("MemTotal:", StringComparison.Ordinal))
                        continue;
                    var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 2 && long.TryParse(parts[1], out var kb))
                        total = kb * 1024;
                    break;
                }
            }
        }
        catch (Exception)
        {
            total = 0;
        }

        return _totalBytes = total;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatusEx
    {
        public uint Length, MemoryLoad;
        public ulong TotalPhys, AvailPhys, TotalPageFile, AvailPageFile, TotalVirtual, AvailVirtual, AvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);
}
