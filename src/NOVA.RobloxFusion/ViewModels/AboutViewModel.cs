using CommunityToolkit.Mvvm.ComponentModel;

namespace NOVA.RobloxFusion.ViewModels
{
    public partial class AboutViewModel : ViewModelBase
    {
        public string AppName => "NOVA Roblox Fusion";
        public string Version => "1.0.0";
        public string Description => "Ultimate Multi-Account Launcher for Roblox on Windows 10/11.\n\nThis application helps organize account profiles and launch the official Roblox client. It does not store passwords, cookies, or session tokens. Users must log in manually through the official Roblox client.";
        public string Copyright => "© 2026 NOVA. All rights reserved.";
        public string Disclaimer => "This tool does not bypass Roblox multi-instance restrictions, anti-cheat, or any security mechanisms. Use responsibly and in accordance with Roblox Terms of Service.";
    }
}
