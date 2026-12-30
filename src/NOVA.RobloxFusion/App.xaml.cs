using System;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using NOVA.RobloxFusion.Repositories;
using NOVA.RobloxFusion.Services;
using NOVA.RobloxFusion.ViewModels;

namespace NOVA.RobloxFusion
{
    public partial class App : Application
    {
        public static IServiceProvider Services { get; private set; } = null!;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var services = new ServiceCollection();

            services.AddSingleton<IProfileRepository, ProfileRepository>();
            services.AddSingleton<ISettingsRepository, SettingsRepository>();
            services.AddSingleton<IHistoryRepository, HistoryRepository>();
            services.AddSingleton<IGroupRepository, GroupRepository>();

            services.AddSingleton<IRobloxService, RobloxService>();
            services.AddSingleton<IProcessMonitorService, ProcessMonitorService>();
            services.AddSingleton<IBackupService, BackupService>();
            services.AddSingleton<ISystemInfoService, SystemInfoService>();
            services.AddSingleton<IToastService, ToastService>();
            services.AddSingleton<IWindowService, WindowService>();

            services.AddSingleton<DashboardViewModel>();
            services.AddSingleton<AccountsViewModel>();
            services.AddSingleton<GroupsViewModel>();
            services.AddSingleton<InstancesViewModel>();
            services.AddSingleton<HistoryViewModel>();
            services.AddSingleton<BackupViewModel>();
            services.AddSingleton<SettingsViewModel>();
            services.AddSingleton<AboutViewModel>();
            services.AddSingleton<MainViewModel>();

            Services = services.BuildServiceProvider();

            var mainWindow = new MainWindow
            {
                DataContext = Services.GetRequiredService<MainViewModel>()
            };
            mainWindow.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            try
            {
                if (Services.GetService(typeof(IWindowService)) is IWindowService windows)
                    windows.CloseAllSatellites();
            }
            catch { /* best effort */ }

            if (Services.GetService(typeof(IProcessMonitorService)) is IProcessMonitorService monitor)
                monitor.StopMonitoring();
            base.OnExit(e);
        }
    }
}
