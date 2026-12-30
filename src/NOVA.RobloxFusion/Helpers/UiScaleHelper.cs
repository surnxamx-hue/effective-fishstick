using System;
using System.Windows;
using System.Windows.Media;

namespace NOVA.RobloxFusion.Helpers
{
    /// <summary>
    /// Applies NOVA UI scale to open windows via LayoutTransform.
    /// </summary>
    public static class UiScaleHelper
    {
        public static double Clamp(double scale)
        {
            if (scale < 0.75) return 0.75;
            if (scale > 1.5) return 1.5;
            return Math.Round(scale, 2);
        }

        public static void ApplyTo(Window? window, double scale)
        {
            if (window is null) return;
            scale = Clamp(scale);

            if (window.Content is FrameworkElement root)
            {
                root.LayoutTransform = new ScaleTransform(scale, scale);
            }
        }

        public static void ApplyToAllOpenWindows(double scale)
        {
            scale = Clamp(scale);
            var app = Application.Current;
            if (app is null) return;

            foreach (Window w in app.Windows)
                ApplyTo(w, scale);
        }
    }
}
