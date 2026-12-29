using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Win32;
using NOVA.RobloxFusion.Models;

namespace NOVA.RobloxFusion.Services
{
    public interface IRobloxService
    {
        Task<string?> DetectInstallPathAsync();
        Task<bool> IsInstalledAsync();
        Task<(bool Success, string Message)> LaunchAsync(AccountProfile? profile = null);
        Task OpenRobloxPlayerAsync();
    }

    public class RobloxService : IRobloxService
    {
        public async Task<string?> DetectInstallPathAsync()
        {
            return await Task.Run(() =>
            {
                var possiblePaths = new[]
                {
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Roblox", "Versions"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Roblox"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Roblox")
                };

                foreach (var basePath in possiblePaths)
                {
                    if (!Directory.Exists(basePath)) continue;
                    try
                    {
                        var versionDirs = Directory.GetDirectories(basePath).OrderByDescending(d => d).ToList();
                        foreach (var dir in versionDirs)
                        {
                            var exe = Path.Combine(dir, "RobloxPlayerBeta.exe");
                            if (File.Exists(exe)) return exe;
                        }
                        var direct = Path.Combine(basePath, "RobloxPlayerBeta.exe");
                        if (File.Exists(direct)) return direct;
                    }
                    catch { }
                }

                try
                {
                    using var key = Registry.CurrentUser.OpenSubKey(@"Software\Roblox\RobloxStudioBrowser\roblox-player");
                }
                catch { }

                return null;
            });
        }

        public async Task<bool> IsInstalledAsync()
        {
            var path = await DetectInstallPathAsync();
            return !string.IsNullOrEmpty(path) && File.Exists(path);
        }

        public async Task<(bool Success, string Message)> LaunchAsync(AccountProfile? profile = null)
        {
            try
            {
                Process.Start(new ProcessStartInfo { FileName = "roblox-player:", UseShellExecute = true });
                return (true, profile != null
                    ? $"Opened Roblox for profile '{profile.DisplayName}'. Please log in with the desired account."
                    : "Opened Roblox. Please log in with your account.");
            }
            catch
            {
                var exePath = await DetectInstallPathAsync();
                if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath))
                    return (false, "Roblox is not installed or could not be detected. Please install Roblox from the official website.");

                try
                {
                    Process.Start(new ProcessStartInfo { FileName = exePath, UseShellExecute = true });
                    return (true, profile != null
                        ? $"Launched Roblox for '{profile.DisplayName}'. Log in manually with the desired account."
                        : "Launched Roblox Player.");
                }
                catch (Exception ex)
                {
                    return (false, $"Failed to launch Roblox: {ex.Message}");
                }
            }
        }

        public async Task OpenRobloxPlayerAsync() => await LaunchAsync(null);
    }
}
