using System.Windows;
using Microsoft.Extensions.DependencyInjection;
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
            if (DataContext is MainViewModel vm)
            {
                await vm.DashboardVm.RefreshAsync();
                var monitor = App.Services.GetService<IProcessMonitorService>();
                var settings = await App.Services.GetRequiredService<ISettingsRepository>().LoadAsync();
                monitor?.StartMonitoring(settings.RefreshIntervalSeconds);
            }
        }
    }
}
