using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using NOVA.RobloxFusion.Helpers;
using NOVA.RobloxFusion.Repositories;

namespace NOVA.RobloxFusion.Windows
{
    public partial class SatelliteWindow : Window
    {
        public SatelliteWindow()
        {
            InitializeComponent();
            Loaded += async (_, _) =>
            {
                try
                {
                    var repo = App.Services.GetService<ISettingsRepository>();
                    if (repo is not null)
                    {
                        var s = await repo.LoadAsync();
                        UiScaleHelper.ApplyTo(this, s.UiScale);
                    }
                }
                catch { /* ignore */ }
            };
        }
    }
}
