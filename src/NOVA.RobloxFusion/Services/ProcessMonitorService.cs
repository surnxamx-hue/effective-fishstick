using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NOVA.RobloxFusion.Models;

namespace NOVA.RobloxFusion.Services
{
    public interface IProcessMonitorService
    {
        Task<IReadOnlyList<RobloxProcessInfo>> GetRobloxProcessesAsync();
        Task<bool> KillProcessAsync(int processId);
        event EventHandler? ProcessesUpdated;
        void StartMonitoring(int intervalSeconds = 5);
        void StopMonitoring();
    }

    public class ProcessMonitorService : IProcessMonitorService, IDisposable
    {
        private CancellationTokenSource? _cts;
        private Task? _monitorTask;

        public event EventHandler? ProcessesUpdated;

        public async Task<IReadOnlyList<RobloxProcessInfo>> GetRobloxProcessesAsync()
        {
            return await Task.Run(() =>
            {
                var list = new List<RobloxProcessInfo>();
                try
                {
                    var processes = Process.GetProcesses()
                        .Where(p =>
                        {
                            try
                            {
                                var name = p.ProcessName.ToLowerInvariant();
                                return name.Contains("roblox") || name.Contains("robloxplayer");
                            }
                            catch { return false; }
                        }).ToList();

                    foreach (var p in processes)
                    {
                        try
                        {
                            list.Add(new RobloxProcessInfo
                            {
                                ProcessId = p.Id,
                                ProcessName = p.ProcessName,
                                StartTime = SafeGetStartTime(p),
                                Status = p.HasExited ? "Exited" : "Running",
                                MemoryUsageBytes = SafeGetMemory(p),
                                Runtime = DateTime.Now - SafeGetStartTime(p),
                                CpuUsage = 0
                            });
                        }
                        catch { }
                        finally
                        {
                            try { p.Dispose(); } catch { }
                        }
                    }
                }
                catch { }
                return list;
            });
        }

        public async Task<bool> KillProcessAsync(int processId)
        {
            return await Task.Run(() =>
            {
                try
                {
                    var p = Process.GetProcessById(processId);
                    p.Kill(entireProcessTree: true);
                    return true;
                }
                catch { return false; }
            });
        }

        public void StartMonitoring(int intervalSeconds = 5)
        {
            StopMonitoring();
            _cts = new CancellationTokenSource();
            var token = _cts.Token;
            _monitorTask = Task.Run(async () =>
            {
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        ProcessesUpdated?.Invoke(this, EventArgs.Empty);
                        await Task.Delay(TimeSpan.FromSeconds(Math.Max(2, intervalSeconds)), token);
                    }
                    catch (TaskCanceledException) { break; }
                    catch { await Task.Delay(2000, token); }
                }
            }, token);
        }

        public void StopMonitoring()
        {
            try
            {
                _cts?.Cancel();
                _cts?.Dispose();
            }
            catch { }
            _cts = null;
            _monitorTask = null;
        }

        private static DateTime SafeGetStartTime(Process p)
        {
            try { return p.StartTime; } catch { return DateTime.Now; }
        }

        private static long SafeGetMemory(Process p)
        {
            try { return p.WorkingSet64; } catch { return 0; }
        }

        public void Dispose() => StopMonitoring();
    }
}
