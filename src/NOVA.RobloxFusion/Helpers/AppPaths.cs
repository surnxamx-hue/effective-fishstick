using System;
using System.IO;

namespace NOVA.RobloxFusion.Helpers
{
    public static class AppPaths
    {
        public static string AppDataRoot =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NOVA", "RobloxFusion");

        public static string ProfilesFile => Path.Combine(AppDataRoot, "profiles.json");
        public static string SettingsFile => Path.Combine(AppDataRoot, "settings.json");
        public static string HistoryFile => Path.Combine(AppDataRoot, "launch-history.json");
        public static string GroupsFile => Path.Combine(AppDataRoot, "groups.json");
        public static string BackupFolder => Path.Combine(AppDataRoot, "Backups");
        public static string LogsFolder => Path.Combine(AppDataRoot, "Logs");

        public static void EnsureDirectories()
        {
            Directory.CreateDirectory(AppDataRoot);
            Directory.CreateDirectory(BackupFolder);
            Directory.CreateDirectory(LogsFolder);
        }
    }
}
