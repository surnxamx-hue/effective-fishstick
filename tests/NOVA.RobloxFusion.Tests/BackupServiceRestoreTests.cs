using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading.Tasks;
using System.Linq;
using NOVA.RobloxFusion.Services;
using Xunit;

namespace NOVA.RobloxFusion.Tests
{
    /// <summary>
    /// SEC-01 security regression tests for ZIP extract path sanitization.
    /// Uses temp directories only — does not touch real %LOCALAPPDATA%.
    /// </summary>
    public class BackupServiceRestoreTests : IDisposable
    {
        private readonly string _root;
        private readonly BackupService _service = new();

        public BackupServiceRestoreTests()
        {
            _root = Path.Combine(Path.GetTempPath(), "NOVA_SEC01_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
        }

        public void Dispose()
        {
            try
            {
                if (Directory.Exists(_root))
                    Directory.Delete(_root, true);
            }
            catch { /* best effort */ }
        }

        private static string CreateZipWithEntry(string zipPath, string entryName, string content = "{}")
        {
            if (File.Exists(zipPath))
                File.Delete(zipPath);

            using (var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create))
            {
                var entry = archive.CreateEntry(entryName, CompressionLevel.Fastest);
                using var writer = new StreamWriter(entry.Open(), Encoding.UTF8);
                writer.Write(content);
            }

            return zipPath;
        }

        // --- ResolveSafeExtractPath unit cases ---

        [Fact]
        public void ResolveSafeExtractPath_NormalRelative_Succeeds()
        {
            var dest = BackupService.ResolveSafeExtractPath(_root, "profiles.json");
            Assert.Equal(Path.GetFullPath(Path.Combine(_root, "profiles.json")), dest);
        }

        [Theory]
        [InlineData("../profiles.json")]
        [InlineData("..\\profiles.json")]
        [InlineData("foo/../../profiles.json")]
        [InlineData("./../settings.json")]
        public void ResolveSafeExtractPath_ParentTraversal_Throws(string entry)
        {
            Assert.Throws<InvalidDataException>(() =>
                BackupService.ResolveSafeExtractPath(_root, entry));
        }

        [Theory]
        [InlineData("C:\\Windows\\profiles.json")]
        [InlineData("C:/Windows/profiles.json")]
        [InlineData("\\Windows\\profiles.json")]
        [InlineData("/etc/profiles.json")]
        public void ResolveSafeExtractPath_AbsoluteOrRooted_Throws(string entry)
        {
            Assert.Throws<InvalidDataException>(() =>
                BackupService.ResolveSafeExtractPath(_root, entry));
        }

        [Theory]
        [InlineData("\\\\server\\share\\profiles.json")]
        [InlineData("//server/share/profiles.json")]
        public void ResolveSafeExtractPath_UncStyle_Throws(string entry)
        {
            Assert.Throws<InvalidDataException>(() =>
                BackupService.ResolveSafeExtractPath(_root, entry));
        }

        [Theory]
        [InlineData("evil.exe")]
        [InlineData("payload.dll")]
        [InlineData("readme.txt")]
        [InlineData("profiles.json.bak")]
        public void ResolveSafeExtractPath_DisallowedName_Throws(string entry)
        {
            Assert.Throws<InvalidDataException>(() =>
                BackupService.ResolveSafeExtractPath(_root, entry));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void ResolveSafeExtractPath_Empty_Throws(string entry)
        {
            Assert.ThrowsAny<Exception>(() =>
                BackupService.ResolveSafeExtractPath(_root, entry));
        }

        [Fact]
        public void ResolveSafeExtractPath_AllowlistedWithDirectoryPrefix_UsesFileNameOnly()
        {
            // Flat allowlist policy: Path.GetFileName then allowlist
            var dest = BackupService.ResolveSafeExtractPath(_root, "subdir/profiles.json");
            Assert.Equal(Path.GetFullPath(Path.Combine(_root, "profiles.json")), dest);
        }

        [Theory]
        [InlineData("profiles.json")]
        [InlineData("settings.json")]
        [InlineData("launch-history.json")]
        [InlineData("groups.json")]
        [InlineData("PROFILES.JSON")]
        public void ResolveSafeExtractPath_AllAllowlistedNames_Succeed(string entry)
        {
            var dest = BackupService.ResolveSafeExtractPath(_root, entry);
            Assert.True(dest.StartsWith(Path.GetFullPath(_root), StringComparison.OrdinalIgnoreCase));
            Assert.Equal(entry, Path.GetFileName(dest), ignoreCase: true);
        }

        // --- RestoreBackupCoreAsync integration ---

        [Fact]
        public async Task Restore_ValidProfilesEntry_WritesUnderRoot()
        {
            var zip = Path.Combine(_root, "good.zip");
            CreateZipWithEntry(zip, "profiles.json", "{\"ok\":true}");

            var destRoot = Path.Combine(_root, "data");
            Directory.CreateDirectory(destRoot);

            await _service.RestoreBackupCoreAsync(zip, destRoot);

            var outFile = Path.Combine(destRoot, "profiles.json");
            Assert.True(File.Exists(outFile));
            Assert.Contains("ok", await File.ReadAllTextAsync(outFile));
        }

        [Fact]
        public async Task Restore_TraversalEntry_DoesNotWriteOutsideRoot()
        {
            var zip = Path.Combine(_root, "evil-traversal.zip");
            // Entry name attempts to escape; sanitizer must reject before write
            CreateZipWithEntry(zip, "../outside.json", "PWNED");

            var destRoot = Path.Combine(_root, "data");
            Directory.CreateDirectory(destRoot);
            var outside = Path.Combine(_root, "outside.json");
            if (File.Exists(outside)) File.Delete(outside);

            await Assert.ThrowsAsync<InvalidDataException>(() =>
                _service.RestoreBackupCoreAsync(zip, destRoot));

            Assert.False(File.Exists(outside));
            Assert.False(File.Exists(Path.Combine(destRoot, "outside.json")));
        }

        [Fact]
        public async Task Restore_DisallowedEntryOnly_ThrowsAndWritesNothing()
        {
            var zip = Path.Combine(_root, "evil-name.zip");
            CreateZipWithEntry(zip, "malware.exe", "MZ");

            var destRoot = Path.Combine(_root, "data");
            Directory.CreateDirectory(destRoot);

            await Assert.ThrowsAsync<InvalidDataException>(() =>
                _service.RestoreBackupCoreAsync(zip, destRoot));

            Assert.Empty(Directory.GetFiles(destRoot));
        }

        [Fact]
        public async Task Restore_ValidThenInvalid_FailsClosedWithoutPartialAllowlistMix()
        {
            // Archive with one good and one bad entry: validation is per-entry in pass 1;
            // any disallowed entry must abort before extracts. Order in ZIP may vary.
            var zip = Path.Combine(_root, "mixed.zip");
            if (File.Exists(zip)) File.Delete(zip);
            using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
            {
                void Add(string name, string body)
                {
                    var e = archive.CreateEntry(name);
                    using var w = new StreamWriter(e.Open());
                    w.Write(body);
                }
                Add("profiles.json", "{\"a\":1}");
                Add("not-allowed.txt", "x");
            }

            var destRoot = Path.Combine(_root, "data");
            Directory.CreateDirectory(destRoot);

            await Assert.ThrowsAsync<InvalidDataException>(() =>
                _service.RestoreBackupCoreAsync(zip, destRoot));

            // Fail closed: no files written if any entry invalid (pass-1 completes fully before pass-2)
            Assert.False(File.Exists(Path.Combine(destRoot, "profiles.json")));
        }

        [Fact]
        public async Task Restore_MissingZip_ThrowsFileNotFound()
        {
            await Assert.ThrowsAsync<FileNotFoundException>(() =>
                _service.RestoreBackupCoreAsync(Path.Combine(_root, "nope.zip"), _root));
        }

        [Fact]
        public async Task Restore_OverwriteExistingAllowlisted_Succeeds()
        {
            var destRoot = Path.Combine(_root, "data");
            Directory.CreateDirectory(destRoot);
            var target = Path.Combine(destRoot, "settings.json");
            await File.WriteAllTextAsync(target, "OLD");

            var zip = Path.Combine(_root, "overwrite.zip");
            CreateZipWithEntry(zip, "settings.json", "NEW");

            await _service.RestoreBackupCoreAsync(zip, destRoot);
            Assert.Equal("NEW", await File.ReadAllTextAsync(target));
        }

        // ========== SEC-01-C: T15–T18 ==========

        /// <summary>
        /// T15 / SEC-01-C1 — Duplicate allowlisted entries must be rejected fail-closed (no writes).
        /// </summary>
        [Fact]
        public async Task Restore_DuplicateAllowlistedEntries_ThrowsAndWritesNothing()
        {
            var zip = Path.Combine(_root, "dup.zip");
            if (File.Exists(zip)) File.Delete(zip);

            using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
            {
                void Add(string name, string body)
                {
                    var e = archive.CreateEntry(name);
                    using var w = new StreamWriter(e.Open(), Encoding.UTF8);
                    w.Write(body);
                }
                Add("profiles.json", "FIRST");
                Add("profiles.json", "SECOND");
            }

            var destRoot = Path.Combine(_root, "data");
            var sibling = Path.Combine(_root, "data_evil");
            Directory.CreateDirectory(destRoot);
            Directory.CreateDirectory(sibling);
            var preexisting = Path.Combine(destRoot, "profiles.json");
            await File.WriteAllTextAsync(preexisting, "ORIGINAL");

            var ex = await Assert.ThrowsAsync<InvalidDataException>(() =>
                _service.RestoreBackupCoreAsync(zip, destRoot));
            Assert.Contains("duplicate", ex.Message, StringComparison.OrdinalIgnoreCase);

            Assert.Equal("ORIGINAL", await File.ReadAllTextAsync(preexisting));
            Assert.Empty(Directory.GetFiles(sibling, "*", SearchOption.AllDirectories));
        }

        /// <summary>
        /// T15b / SEC-01-C1 — Duplicate settings.json rejected; destination stays empty.
        /// </summary>
        [Fact]
        public async Task Restore_DuplicateAllowlistedEntries_Throws_NoPartialWrite()
        {
            var zip = Path.Combine(_root, "dup2.zip");
            if (File.Exists(zip)) File.Delete(zip);
            using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
            {
                for (int i = 0; i < 2; i++)
                {
                    var e = archive.CreateEntry("settings.json");
                    using var w = new StreamWriter(e.Open(), Encoding.UTF8);
                    w.Write("body" + i);
                }
            }

            var destRoot = Path.Combine(_root, "data2");
            Directory.CreateDirectory(destRoot);

            await Assert.ThrowsAsync<InvalidDataException>(() =>
                _service.RestoreBackupCoreAsync(zip, destRoot));
            Assert.Empty(Directory.GetFiles(destRoot));
        }

        /// <summary>
        /// T15c — Same allowlisted file via different entry path prefixes still counts as duplicate dest.
        /// </summary>
        [Fact]
        public async Task Restore_DuplicateViaDifferentEntryPaths_Throws()
        {
            var zip = Path.Combine(_root, "dup3.zip");
            if (File.Exists(zip)) File.Delete(zip);
            using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
            {
                void Add(string name, string body)
                {
                    var e = archive.CreateEntry(name);
                    using var w = new StreamWriter(e.Open(), Encoding.UTF8);
                    w.Write(body);
                }
                Add("profiles.json", "A");
                Add("folder/profiles.json", "B");
            }

            var destRoot = Path.Combine(_root, "data3");
            Directory.CreateDirectory(destRoot);

            await Assert.ThrowsAsync<InvalidDataException>(() =>
                _service.RestoreBackupCoreAsync(zip, destRoot));
            Assert.False(File.Exists(Path.Combine(destRoot, "profiles.json")));
        }

        /// <summary>
        /// T15d / SEC-01-C1-T1 — Case-insensitive duplicate destinations must be rejected fail-closed.
        /// Entry names differ only by letter case but resolve to the same allowlisted file.
        /// </summary>
        [Fact]
        public async Task Restore_CaseInsensitiveDuplicateEntries_ThrowsAndWritesNothing()
        {
            var zip = Path.Combine(_root, "dup-case.zip");
            if (File.Exists(zip)) File.Delete(zip);

            using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
            {
                void Add(string name, string body)
                {
                    var e = archive.CreateEntry(name);
                    using var w = new StreamWriter(e.Open(), Encoding.UTF8);
                    w.Write(body);
                }
                Add("profiles.json", "LOWER");
                Add("PROFILES.JSON", "UPPER");
            }

            // Sanity: archive really contains both distinct entry names
            using (var verify = ZipFile.OpenRead(zip))
            {
                var names = verify.Entries.Select(e => e.FullName).ToList();
                Assert.Contains("profiles.json", names);
                Assert.Contains("PROFILES.JSON", names);
                Assert.Equal(2, names.Count);
            }

            var destRoot = Path.Combine(_root, "data-case");
            var outside = Path.Combine(_root, "outside-case");
            Directory.CreateDirectory(destRoot);
            Directory.CreateDirectory(outside);
            var preexisting = Path.Combine(destRoot, "profiles.json");
            await File.WriteAllTextAsync(preexisting, "ORIGINAL");

            var ex = await Assert.ThrowsAsync<InvalidDataException>(() =>
                _service.RestoreBackupCoreAsync(zip, destRoot));
            Assert.Contains("duplicate", ex.Message, StringComparison.OrdinalIgnoreCase);

            // Original preserved; no archive content applied.
            // Note: on Windows File.Exists("PROFILES.JSON") == File.Exists("profiles.json")
            // because the filesystem is case-insensitive — do not assert absence of the
            // alternate-case path; content + single-file count is the correct check.
            Assert.Equal("ORIGINAL", await File.ReadAllTextAsync(preexisting));
            Assert.Single(Directory.GetFiles(destRoot));
            Assert.Empty(Directory.GetFiles(outside, "*", SearchOption.AllDirectories));
        }

        /// <summary>
        /// T16 — Boundary prefix collision: root "data" must not accept writes intended for "data_evil"
        /// (classic StartsWith bug without trailing separator).
        /// </summary>
        [Fact]
        public void ResolveSafeExtractPath_BoundaryPrefix_DoesNotResolveIntoSiblingPrefixDirectory()
        {
            var legitimateRoot = Path.Combine(_root, "data");
            var siblingCollision = Path.Combine(_root, "data_evil");
            Directory.CreateDirectory(legitimateRoot);
            Directory.CreateDirectory(siblingCollision);

            var dest = BackupService.ResolveSafeExtractPath(legitimateRoot, "profiles.json");
            var legitFull = Path.GetFullPath(legitimateRoot);
            var siblingFull = Path.GetFullPath(siblingCollision);

            Assert.StartsWith(
                legitFull.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    + Path.DirectorySeparatorChar,
                dest,
                StringComparison.OrdinalIgnoreCase);

            Assert.False(
                dest.StartsWith(
                    siblingFull.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                        + Path.DirectorySeparatorChar,
                    StringComparison.OrdinalIgnoreCase));

            Assert.False(string.Equals(Path.GetDirectoryName(dest), siblingFull, StringComparison.OrdinalIgnoreCase));
        }

        [Fact]
        public async Task Restore_BoundaryPrefixCollision_WritesOnlyUnderLegitimateRoot()
        {
            var legitimateRoot = Path.Combine(_root, "RobloxFusion");
            var siblingCollision = Path.Combine(_root, "RobloxFusion_evil");
            Directory.CreateDirectory(legitimateRoot);
            Directory.CreateDirectory(siblingCollision);

            // Marker file in sibling — must remain the only file there after restore
            var marker = Path.Combine(siblingCollision, "marker.txt");
            await File.WriteAllTextAsync(marker, "KEEP");

            var zip = Path.Combine(_root, "boundary.zip");
            CreateZipWithEntry(zip, "groups.json", "{\"g\":1}");

            await _service.RestoreBackupCoreAsync(zip, legitimateRoot);

            Assert.True(File.Exists(Path.Combine(legitimateRoot, "groups.json")));
            Assert.Equal("KEEP", await File.ReadAllTextAsync(marker));
            Assert.Single(Directory.GetFiles(siblingCollision));
        }

        /// <summary>
        /// T17 — Corrupted / non-ZIP bytes must not produce a silent partial restore.
        /// </summary>
        [Fact]
        public async Task Restore_CorruptedZipBytes_ThrowsAndDoesNotWriteTargets()
        {
            var destRoot = Path.Combine(_root, "corrupt-data");
            Directory.CreateDirectory(destRoot);
            var pre = Path.Combine(destRoot, "profiles.json");
            await File.WriteAllTextAsync(pre, "ORIGINAL");

            var zip = Path.Combine(_root, "corrupt.zip");
            // Not a valid ZIP local file header
            await File.WriteAllBytesAsync(zip, new byte[] { 0x00, 0x01, 0x02, 0xFF, 0xFE, 0x00 });

            await Assert.ThrowsAnyAsync<Exception>(() =>
                _service.RestoreBackupCoreAsync(zip, destRoot));

            Assert.Equal("ORIGINAL", await File.ReadAllTextAsync(pre));
            Assert.False(File.Exists(Path.Combine(destRoot, "settings.json")));
        }

        [Fact]
        public async Task Restore_TruncatedZip_ThrowsAndLeavesDestIntact()
        {
            var destRoot = Path.Combine(_root, "trunc-data");
            Directory.CreateDirectory(destRoot);

            var goodZip = Path.Combine(_root, "good-for-trunc.zip");
            CreateZipWithEntry(goodZip, "profiles.json", "{\"ok\":true}");
            var bytes = await File.ReadAllBytesAsync(goodZip);
            // Truncate heavily to break central directory
            var truncPath = Path.Combine(_root, "truncated.zip");
            await File.WriteAllBytesAsync(truncPath, bytes.Take(Math.Min(10, bytes.Length)).ToArray());

            await Assert.ThrowsAnyAsync<Exception>(() =>
                _service.RestoreBackupCoreAsync(truncPath, destRoot));

            Assert.Empty(Directory.GetFiles(destRoot));
        }

        /// <summary>
        /// T18 — Symlink destination root (POSIX agent). Documents behavior; Windows reparse NOT TESTED here.
        /// </summary>
        [Fact]
        public async Task Restore_WhenDestinationRootIsSymlink_DocumentsBehaviorOrSkips()
        {
            var outside = Path.Combine(_root, "outside-target");
            var linkPath = Path.Combine(_root, "link-root");
            Directory.CreateDirectory(outside);

            try
            {
                if (Directory.Exists(linkPath) || File.Exists(linkPath))
                {
                    // clean prior
                    try { Directory.Delete(linkPath); } catch { File.Delete(linkPath); }
                }

                // Create directory symlink: link-root -> outside-target
                Directory.CreateSymbolicLink(linkPath, outside);
            }
            catch (Exception)
            {
                // Permission or platform limitation
                Assert.True(true); // record skip path via exception type message for humans
                return; // NOT TESTED when symlink cannot be created
            }

            var zip = Path.Combine(_root, "symlink-restore.zip");
            CreateZipWithEntry(zip, "profiles.json", "VIA_LINK");

            // Current implementation: Path.GetFullPath on symlink root typically resolves to the target path.
            // File may land under "outside". This documents residual risk if AppDataRoot were replaced by a link.
            await _service.RestoreBackupCoreAsync(zip, linkPath);

            var underOutside = Path.Combine(outside, "profiles.json");
            var underLinkLogical = Path.Combine(linkPath, "profiles.json");

            // At least one of these should exist after extract through the link
            var wroteSomewhere =
                File.Exists(underOutside) || File.Exists(underLinkLogical);
            Assert.True(wroteSomewhere);

            // Cleanup content
            try { if (File.Exists(underOutside)) File.Delete(underOutside); } catch { }
        }
    }
}
