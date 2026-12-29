using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using NOVA.RobloxFusion.Helpers;

namespace NOVA.RobloxFusion.Services
{
    public interface IBackupService
    {
        Task<string> CreateFullBackupAsync();
        Task<string> CreateProfilesBackupAsync();
        Task RestoreBackupAsync(string backupPath);
        Task<IReadOnlyList<string>> ListBackupsAsync();
        Task ExportJsonAsync(string destinationFolder);
        Task ImportJsonAsync(string sourceFolder);
    }

    public class BackupService : IBackupService
    {
        public async Task<string> CreateFullBackupAsync()
        {
            AppPaths.EnsureDirectories();
            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            var zipPath = Path.Combine(AppPaths.BackupFolder, $"NOVA_FullBackup_{timestamp}.zip");

            await Task.Run(() =>
            {
                using var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create);
                AddIfExists(archive, AppPaths.ProfilesFile, "profiles.json");
                AddIfExists(archive, AppPaths.SettingsFile, "settings.json");
                AddIfExists(archive, AppPaths.HistoryFile, "launch-history.json");
                AddIfExists(archive, AppPaths.GroupsFile, "groups.json");
            });

            return zipPath;
        }

        public async Task<string> CreateProfilesBackupAsync()
        {
            AppPaths.EnsureDirectories();
            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            var zipPath = Path.Combine(AppPaths.BackupFolder, $"NOVA_Profiles_{timestamp}.zip");

            await Task.Run(() =>
            {
                using var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create);
                AddIfExists(archive, AppPaths.ProfilesFile, "profiles.json");
                AddIfExists(archive, AppPaths.GroupsFile, "groups.json");
            });

            return zipPath;
        }

        private static readonly HashSet<string> AllowedRestoreEntryNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "profiles.json", "settings.json", "launch-history.json", "groups.json"
        };

        public async Task RestoreBackupAsync(string backupPath)
        {
            await RestoreBackupCoreAsync(backupPath, AppPaths.AppDataRoot, ensureAppPaths: true);
        }

        public async Task RestoreBackupCoreAsync(string backupPath, string destinationRoot, bool ensureAppPaths = false)
        {
            if (string.IsNullOrWhiteSpace(backupPath))
                throw new ArgumentException("Backup path is required.", nameof(backupPath));
            if (!File.Exists(backupPath))
                throw new FileNotFoundException("Backup file not found.", backupPath);
            if (string.IsNullOrWhiteSpace(destinationRoot))
                throw new ArgumentException("Destination root is required.", nameof(destinationRoot));

            if (ensureAppPaths)
                AppPaths.EnsureDirectories();

            var root = Path.GetFullPath(destinationRoot);
            Directory.CreateDirectory(root);

            await Task.Run(() =>
            {
                using var archive = ZipFile.OpenRead(backupPath);

                var planned = new List<(ZipArchiveEntry Entry, string DestPath)>();
                var seenDestKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var entry in archive.Entries)
                {
                    if (string.IsNullOrEmpty(entry.Name) ||
                        entry.FullName.EndsWith("/", StringComparison.Ordinal) ||
                        entry.FullName.EndsWith("\\", StringComparison.Ordinal))
                        continue;

                    var dest = ResolveSafeExtractPath(root, entry.FullName);
                    var destKey = Path.GetFileName(dest);
                    if (!seenDestKeys.Add(destKey))
                    {
                        throw new InvalidDataException(
                            $"Backup contains duplicate entry for '{destKey}'. Restore aborted with no changes.");
                    }
                    planned.Add((entry, dest));
                }

                if (planned.Count == 0)
                    throw new InvalidDataException("Backup archive contains no allowed data files.");

                foreach (var (entry, dest) in planned)
                {
                    var dir = Path.GetDirectoryName(dest);
                    if (!string.IsNullOrEmpty(dir))
                        Directory.CreateDirectory(dir);
                    entry.ExtractToFile(dest, overwrite: true);
                }
            });
        }

        public static string ResolveSafeExtractPath(string destinationRoot, string entryFullName)
        {
            if (string.IsNullOrWhiteSpace(destinationRoot))
                throw new ArgumentException("Destination root is required.", nameof(destinationRoot));
            if (string.IsNullOrWhiteSpace(entryFullName))
                throw new InvalidDataException("Backup contains an empty entry name.");

            var raw = entryFullName.Replace('\\', '/').Trim();
            if (raw.Length == 0 || raw is "/" or ".")
                throw new InvalidDataException("Backup contains an invalid entry name.");

            if (Path.IsPathRooted(entryFullName) || Path.IsPathRooted(raw))
                throw new InvalidDataException($"Backup contains a rooted entry path: {entryFullName}");

            if (raw.StartsWith("//", StringComparison.Ordinal) ||
                raw.StartsWith("\\\\", StringComparison.Ordinal) ||
                raw.Contains("://", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"Backup contains a disallowed entry path: {entryFullName}");

            var segments = raw.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (segments.Any(s => s == ".." || s == "."))
                throw new InvalidDataException($"Backup contains a traversal entry path: {entryFullName}");

            var fileName = Path.GetFileName(raw.Replace('/', Path.DirectorySeparatorChar));
            if (string.IsNullOrEmpty(fileName) || fileName is "." or "..")
                throw new InvalidDataException($"Backup contains an invalid entry file name: {entryFullName}");

            if (!AllowedRestoreEntryNames.Contains(fileName))
                throw new InvalidDataException($"Backup contains a disallowed entry: {entryFullName}");

            var root = Path.GetFullPath(destinationRoot);
            var rootPrefix = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                             + Path.DirectorySeparatorChar;

            var combined = Path.Combine(root, fileName);
            var full = Path.GetFullPath(combined);

            if (!full.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(full, root, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"Backup entry escapes destination root: {entryFullName}");

            if (!string.Equals(Path.GetFileName(full), fileName, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"Backup entry resolved to unexpected name: {entryFullName}");

            return full;
        }

        public async Task<IReadOnlyList<string>> ListBackupsAsync()
        {
            return await Task.Run(() =>
            {
                AppPaths.EnsureDirectories();
                if (!Directory.Exists(AppPaths.BackupFolder))
                    return (IReadOnlyList<string>)Array.Empty<string>();
                return Directory.GetFiles(AppPaths.BackupFolder, "*.zip")
                    .OrderByDescending(f => f)
                    .ToList();
            });
        }

        public async Task ExportJsonAsync(string destinationFolder)
        {
            Directory.CreateDirectory(destinationFolder);
            await Task.Run(() =>
            {
                CopyIfExists(AppPaths.ProfilesFile, Path.Combine(destinationFolder, "profiles.json"));
                CopyIfExists(AppPaths.SettingsFile, Path.Combine(destinationFolder, "settings.json"));
                CopyIfExists(AppPaths.HistoryFile, Path.Combine(destinationFolder, "launch-history.json"));
                CopyIfExists(AppPaths.GroupsFile, Path.Combine(destinationFolder, "groups.json"));
            });
        }

        public async Task ImportJsonAsync(string sourceFolder)
        {
            AppPaths.EnsureDirectories();
            await Task.Run(() =>
            {
                CopyIfExists(Path.Combine(sourceFolder, "profiles.json"), AppPaths.ProfilesFile);
                CopyIfExists(Path.Combine(sourceFolder, "settings.json"), AppPaths.SettingsFile);
                CopyIfExists(Path.Combine(sourceFolder, "launch-history.json"), AppPaths.HistoryFile);
                CopyIfExists(Path.Combine(sourceFolder, "groups.json"), AppPaths.GroupsFile);
            });
        }

        private static void AddIfExists(ZipArchive archive, string filePath, string entryName)
        {
            if (File.Exists(filePath))
                archive.CreateEntryFromFile(filePath, entryName);
        }

        private static void CopyIfExists(string source, string dest)
        {
            if (File.Exists(source))
                File.Copy(source, dest, true);
        }
    }
}
