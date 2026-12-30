using System;
using System.Collections.Generic;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using NOVA.RobloxFusion.ViewModels;
using NOVA.RobloxFusion.Windows;

namespace NOVA.RobloxFusion.Services
{
    public sealed class WindowService : IWindowService
    {
        private readonly IServiceProvider _services;
        private readonly Dictionary<string, Window> _open = new(StringComparer.OrdinalIgnoreCase);

        public WindowService(IServiceProvider services)
        {
            _services = services;
        }

        public bool IsOpen(string pageKey) =>
            _open.TryGetValue(pageKey, out var w) && w.IsVisible;

        public void OpenOrFocus(string pageKey)
        {
            if (string.IsNullOrWhiteSpace(pageKey))
                return;

            if (_open.TryGetValue(pageKey, out var existing) && existing.IsVisible)
            {
                if (existing.WindowState == WindowState.Minimized)
                    existing.WindowState = WindowState.Normal;
                existing.Activate();
                existing.Focus();
                return;
            }

            var (vm, title) = Resolve(pageKey);
            if (vm is null)
                return;

            // Kick load/refresh when opening a detached window
            TriggerLoad(pageKey, vm);

            var win = new SatelliteWindow
            {
                Title = $"NOVA — {title}",
                DataContext = vm,
                Owner = Application.Current?.MainWindow
            };

            win.Closed += (_, _) =>
            {
                if (_open.TryGetValue(pageKey, out var tracked) && ReferenceEquals(tracked, win))
                    _open.Remove(pageKey);
            };

            _open[pageKey] = win;
            win.Show();
            win.Activate();
        }

        public void CloseAllSatellites()
        {
            foreach (var w in new List<Window>(_open.Values))
            {
                try { w.Close(); } catch { /* ignore */ }
            }
            _open.Clear();
        }

        private (ViewModelBase? vm, string title) Resolve(string pageKey)
        {
            return pageKey switch
            {
                "Dashboard" => (_services.GetRequiredService<DashboardViewModel>(), "Home"),
                "Accounts" => (_services.GetRequiredService<AccountsViewModel>(), "Profiles"),
                "Groups" => (_services.GetRequiredService<GroupsViewModel>(), "Groups"),
                "Instances" => (_services.GetRequiredService<InstancesViewModel>(), "Runtime"),
                "History" => (_services.GetRequiredService<HistoryViewModel>(), "History"),
                "Backup" => (_services.GetRequiredService<BackupViewModel>(), "Vault"),
                "Settings" => (_services.GetRequiredService<SettingsViewModel>(), "System"),
                "About" => (_services.GetRequiredService<AboutViewModel>(), "About"),
                _ => (null, pageKey)
            };
        }

        private static void TriggerLoad(string pageKey, ViewModelBase vm)
        {
            try
            {
                switch (pageKey)
                {
                    case "Dashboard" when vm is DashboardViewModel d:
                        _ = d.RefreshAsync();
                        break;
                    case "Accounts" when vm is AccountsViewModel a:
                        _ = a.LoadAsync();
                        break;
                    case "Groups" when vm is GroupsViewModel g:
                        _ = g.LoadAsync();
                        break;
                    case "Instances" when vm is InstancesViewModel i:
                        _ = i.RefreshAsync();
                        break;
                    case "History" when vm is HistoryViewModel h:
                        _ = h.LoadAsync();
                        break;
                    case "Backup" when vm is BackupViewModel b:
                        _ = b.LoadAsync();
                        break;
                    case "Settings" when vm is SettingsViewModel s:
                        _ = s.LoadAsync();
                        break;
                }
            }
            catch
            {
                // Best-effort load; UI still opens
            }
        }
    }
}
