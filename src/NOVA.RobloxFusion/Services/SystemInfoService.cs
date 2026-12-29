using System;
using System.Management;
using System.Threading.Tasks;

namespace NOVA.RobloxFusion.Services
{
    public class SystemInfo
    {
        public string OsVersion { get; set; } = string.Empty;
        public string MachineName { get; set; } = string.Empty;
        public int ProcessorCount { get; set; }
        public long TotalRamBytes { get; set; }
        public long AvailableRamBytes { get; set; }
        public string ScreenResolution { get; set; } = string.Empty;
        public string TotalRamText => FormatBytes(TotalRamBytes);
        public string AvailableRamText => FormatBytes(AvailableRamBytes);

        private static string FormatBytes(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1) { order++; len /= 1024; }
            return $"{len:F1} {sizes[order]}";
        }
    }

    public interface ISystemInfoService
    {
        Task<SystemInfo> GetSystemInfoAsync();
    }

    public class SystemInfoService : ISystemInfoService
    {
        public async Task<SystemInfo> GetSystemInfoAsync()
        {
            return await Task.Run(() =>
            {
                var info = new SystemInfo
                {
                    OsVersion = Environment.OSVersion.ToString(),
                    MachineName = Environment.MachineName,
                    ProcessorCount = Environment.ProcessorCount,
                    ScreenResolution = GetScreenResolution()
                };

                try
                {
                    using var searcher = new ManagementObjectSearcher(
                        "select FreePhysicalMemory, TotalVisibleMemorySize from Win32_OperatingSystem");
                    foreach (var obj in searcher.Get())
                    {
                        if (obj["TotalVisibleMemorySize"] != null)
                            info.TotalRamBytes = Convert.ToInt64(obj["TotalVisibleMemorySize"]) * 1024;
                        if (obj["FreePhysicalMemory"] != null)
                            info.AvailableRamBytes = Convert.ToInt64(obj["FreePhysicalMemory"]) * 1024;
                        break;
                    }
                }
                catch { }

                return info;
            });
        }

        private static string GetScreenResolution()
        {
            try
            {
                return $"{System.Windows.SystemParameters.PrimaryScreenWidth}x{System.Windows.SystemParameters.PrimaryScreenHeight}";
            }
            catch { return "Unknown"; }
        }
    }
}
