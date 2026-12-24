using System;
using System.IO;
using System.Text.Json;

namespace TileMaster
{
    /// <summary>What the player chooses in the settings menu. Kept in its own file, so it is the same for every world.</summary>
    public class GameSettings
    {
        public static readonly string FileLocation = Path.Combine(Global.SaveDataFolderName, "settings.json");

        /// <summary>The framerates the player can choose from. 0 is no cap.</summary>
        public static readonly int[] FrameRateCaps = { 0, 30, 60, 120, 144, 240 };

        /// <summary>
        /// Whether frames wait for the display, which limits the framerate to its refresh rate (about 30 Hz over Remote Desktop).
        /// </summary>
        public bool VSync { get; set; } = true;

        public bool FullScreen { get; set; }

        /// <summary>The most frames per second, or 0 for no cap. One of <see cref="FrameRateCaps"/>.</summary>
        public int FrameRateCap { get; set; }

        /// <summary>How loud everything is, in percent. 0 is silent.</summary>
        public int MasterVolume { get; set; } = 100;

        /// <summary>How loud the background of the biomes and the drops in the caves are, in percent of the master volume.</summary>
        public int AmbienceVolume { get; set; } = 100;

        /// <summary>Moves on to the next framerate cap. After the last one comes the first.</summary>
        public void SelectNextFrameRateCap()
        {
            FrameRateCap = FrameRateCaps[(Array.IndexOf(FrameRateCaps, FrameRateCap) + 1) % FrameRateCaps.Length];
        }

        /// <summary>Reads the settings. A file that is missing or damaged gives the default ones, so it never stops the game from starting.</summary>
        public static GameSettings Load(string path)
        {
            try
            {
                if (!File.Exists(path)) return new GameSettings();

                var settings = JsonSerializer.Deserialize<GameSettings>(File.ReadAllText(path)) ?? new GameSettings();
                if (Array.IndexOf(FrameRateCaps, settings.FrameRateCap) < 0) settings.FrameRateCap = 0;
                if (settings.MasterVolume < 0 || settings.MasterVolume > 100) settings.MasterVolume = 100;
                if (settings.AmbienceVolume < 0 || settings.AmbienceVolume > 100) settings.AmbienceVolume = 100;
                return settings;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
            {
                return new GameSettings();
            }
        }

        /// <returns>False if the file could not be written.</returns>
        public bool Save(string path)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
                File.WriteAllText(path, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }
    }
}
