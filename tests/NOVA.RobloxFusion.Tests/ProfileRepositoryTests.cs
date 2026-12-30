using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NOVA.RobloxFusion.Helpers;
using NOVA.RobloxFusion.Models;
using NOVA.RobloxFusion.Repositories;
using Xunit;

namespace NOVA.RobloxFusion.Tests
{
    public class ProfileRepositoryTests : IDisposable
    {
        private readonly string _testDir;

        public ProfileRepositoryTests()
        {
            _testDir = Path.Combine(Path.GetTempPath(), "NOVA_Test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_testDir);
        }

        [Fact]
        public void AccountProfile_Clone_CreatesNewId()
        {
            var p = new AccountProfile { DisplayName = "Test", Group = "Main" };
            var clone = p.Clone();
            Assert.NotEqual(p.Id, clone.Id);
            Assert.Contains("(Copy)", clone.DisplayName);
            Assert.Equal(0, clone.LaunchCount);
        }

        [Fact]
        public void JsonHelper_SerializeDeserialize_RoundTrip()
        {
            var profiles = new[]
            {
                new AccountProfile { DisplayName = "Acc1", Group = "Main", IsFavorite = true },
                new AccountProfile { DisplayName = "Acc2", Group = "Alt" }
            };
            var json = JsonHelper.Serialize(profiles);
            Assert.Contains("Acc1", json);
            var loaded = JsonHelper.Deserialize<AccountProfile[]>(json);
            Assert.NotNull(loaded);
            Assert.Equal(2, loaded!.Length);
            Assert.Equal("Acc1", loaded[0].DisplayName);
            Assert.True(loaded[0].IsFavorite);
        }

        [Fact]
        public void AccountProfile_Properties_Work()
        {
            var p = new AccountProfile();
            p.DisplayName = "PlayerOne";
            p.IsFavorite = true;
            p.LaunchCount = 5;
            Assert.Equal("PlayerOne", p.DisplayName);
            Assert.True(p.IsFavorite);
            Assert.Equal(5, p.LaunchCount);
        }

        [Fact]
        public void AppSettings_Defaults()
        {
            var s = new AppSettings();
            Assert.True(s.MinimizeToTray);
            Assert.Equal(5, s.RefreshIntervalSeconds);
            Assert.True(s.AutoBackup);
            Assert.Equal(5, s.GraphicsQuality);
            Assert.Equal("60", s.PreferredFps);
            Assert.True(s.VsyncEnabled);
            Assert.Equal("Windowed", s.DisplayMode);
            Assert.Equal(1.0, s.UiScale);
            Assert.True(s.EnableAnimations);
            Assert.Equal("Balanced", s.RenderPriority);
        }

        public void Dispose()
        {
            try { if (Directory.Exists(_testDir)) Directory.Delete(_testDir, true); } catch { }
        }
    }
}
