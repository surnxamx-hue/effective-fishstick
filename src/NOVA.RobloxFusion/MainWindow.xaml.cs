using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using NOVA.RobloxFusion.Helpers;
using NOVA.RobloxFusion.Repositories;
using NOVA.RobloxFusion.Services;
using NOVA.RobloxFusion.ViewModels;

namespace NOVA.RobloxFusion
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            Loaded += OnLoaded;
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            try
            {
                var settingsRepo = App.Services.GetService<ISettingsRepository>();
                if (settingsRepo is not null)
                {
                    var settings = await settingsRepo.LoadAsync();
                    UiScaleHelper.ApplyTo(this, settings.UiScale);
                    var monitor = App.Services.GetService<IProcessMonitorService>();
                    monitor?.StartMonitoring(settings.RefreshIntervalSeconds > 0
                        ? settings.RefreshIntervalSeconds
                        : 5);
                }
                else
                {
                    App.Services.GetService<IProcessMonitorService>()?.StartMonitoring(5);
                }

                if (DataContext is MainViewModel vm)
                    await vm.DashboardVm.RefreshAsync();
            }
            catch
            {
                // best-effort startup
            }
        }
    }
}
