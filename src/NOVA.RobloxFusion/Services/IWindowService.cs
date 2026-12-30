using System;
using NOVA.RobloxFusion.ViewModels;

namespace NOVA.RobloxFusion.Services
{
    /// <summary>
    /// Opens feature pages as independent satellite windows (multi-monitor friendly).
    /// Shared singleton ViewModels keep state consistent across windows.
    /// </summary>
    public interface IWindowService
    {
        /// <summary>
        /// Opens or focuses a satellite window for the given page key
        /// (Dashboard, Accounts, Groups, Instances, History, Backup, Settings, About).
        /// </summary>
        void OpenOrFocus(string pageKey);

        /// <summary>
        /// Closes all satellite windows (does not close the main window).
        /// </summary>
        void CloseAllSatellites();

        bool IsOpen(string pageKey);
    }
}
