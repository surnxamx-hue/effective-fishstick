using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace NOVA.RobloxFusion.Models
{
    public class RobloxProcessInfo : INotifyPropertyChanged
    {
        private int _processId;
        private string _processName = string.Empty;
        private double _cpuUsage;
        private long _memoryUsageBytes;
        private TimeSpan _runtime;
        private string _status = "Running";
        private DateTime _startTime;

        public int ProcessId
        {
            get => _processId;
            set { _processId = value; OnPropertyChanged(); }
        }

        public string ProcessName
        {
            get => _processName;
            set { _processName = value; OnPropertyChanged(); }
        }

        public double CpuUsage
        {
            get => _cpuUsage;
            set { _cpuUsage = value; OnPropertyChanged(); OnPropertyChanged(nameof(CpuUsageText)); }
        }

        public long MemoryUsageBytes
        {
            get => _memoryUsageBytes;
            set { _memoryUsageBytes = value; OnPropertyChanged(); OnPropertyChanged(nameof(MemoryUsageText)); }
        }

        public TimeSpan Runtime
        {
            get => _runtime;
            set { _runtime = value; OnPropertyChanged(); OnPropertyChanged(nameof(RuntimeText)); }
        }

        public string Status
        {
            get => _status;
            set { _status = value; OnPropertyChanged(); }
        }

        public DateTime StartTime
        {
            get => _startTime;
            set { _startTime = value; OnPropertyChanged(); }
        }

        public string CpuUsageText => $"{CpuUsage:F1}%";
        public string MemoryUsageText => FormatBytes(MemoryUsageBytes);
        public string RuntimeText => Runtime.ToString(@"hh\:mm\:ss");

        private static string FormatBytes(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len /= 1024;
            }
            return $"{len:F1} {sizes[order]}";
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
