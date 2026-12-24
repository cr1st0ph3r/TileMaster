using System;
using System.IO;
using Xunit;

namespace TileMaster.Test
{
    public class GameSettingsTests : IDisposable
    {
        private readonly string _folder = Path.Combine(Path.GetTempPath(), "TileMasterTest_" + Guid.NewGuid());
        private string FilePath => Path.Combine(_folder, "settings.json");

        public void Dispose()
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        [Fact]
        public void Load_GivesWhatWasSaved()
        {
            // Also makes the folder, which is not there before the first world
            Assert.True(new GameSettings { VSync = false, FullScreen = true, FrameRateCap = 120, MasterVolume = 35, AmbienceVolume = 60 }.Save(FilePath));

            var loaded = GameSettings.Load(FilePath);

            Assert.False(loaded.VSync);
            Assert.True(loaded.FullScreen);
            Assert.Equal(120, loaded.FrameRateCap);
            Assert.Equal(35, loaded.MasterVolume);
            Assert.Equal(60, loaded.AmbienceVolume);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("null")]
        [InlineData("{ \"VSync\": ")]
        [InlineData("{ \"FrameRateCap\": -5 }")]
        [InlineData("{ \"FrameRateCap\": 1 }")]
        [InlineData("{ \"MasterVolume\": -5 }")]
        [InlineData("{ \"AmbienceVolume\": 101 }")]
        public void Load_GivesTheDefaults_WithoutAUsableFile(string? content)
        {
            Directory.CreateDirectory(_folder);
            if (content != null) File.WriteAllText(FilePath, content);

            var loaded = GameSettings.Load(FilePath);

            Assert.True(loaded.VSync);
            Assert.False(loaded.FullScreen);
            Assert.Equal(0, loaded.FrameRateCap);
            Assert.Equal(100, loaded.MasterVolume);
            Assert.Equal(100, loaded.AmbienceVolume);
        }

        [Fact]
        public void SelectNextFrameRateCap_GoesThroughAll_AndStartsOver()
        {
            var settings = new GameSettings();
            foreach (int cap in GameSettings.FrameRateCaps)
            {
                Assert.Equal(cap, settings.FrameRateCap);
                settings.SelectNextFrameRateCap();
            }
            Assert.Equal(0, settings.FrameRateCap);
        }
    }
}
