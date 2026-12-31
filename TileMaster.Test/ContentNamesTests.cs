using Xunit;

namespace TileMaster.Test
{
    /// <summary>Linux tells upper from lower case in the names of files, and Windows doesn't, so a wrong one is only seen there.</summary>
    public class ContentNamesTests
    {
        private static readonly string Project = Path.Combine(FindSolution(), "TileMaster");
        private static readonly HashSet<string> Files = Directory.GetFiles(Path.Combine(Project, "Content"), "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(Project, file).Replace('\\', '/')).ToHashSet(StringComparer.Ordinal);

        public ContentNamesTests() => TestHelper.Initialize();

        [Fact]
        public void EveryFileThatIsBuilt_IsNamedAsOnDisk()
        {
            var built = File.ReadAllLines(Path.Combine(Project, "Content", "Content.mgcb"))
                .Where(line => line.StartsWith("/build:")).Select(line => "Content/" + line["/build:".Length..].Split(';')[0]).ToList();

            Assert.NotEmpty(built);
            Assert.All(built, file => Assert.Contains(file, Files));
        }

        [Fact]
        public void EveryIcon_IsNamedAsOnDisk()
        {
            var icons = Global.ReferenceItems.Select(item => item.UIIcon).Where(icon => icon != null).ToList();

            Assert.NotEmpty(icons);
            Assert.All(icons, icon => Assert.Contains(Global.UIIconsLocation + icon + ".png", Files));
        }

        [Fact]
        public void EveryDataFile_IsNamedAsOnDisk()
        {
            var files = Directory.GetFiles(Path.Combine(Project, "Data"), "*.json").Select(file => "Data/" + Path.GetFileName(file)).ToHashSet(StringComparer.Ordinal);
            var used = new[]
            {
                Global.TileDataLocation, Global.ItemsDataLocation, Global.ItemSetsDataLocation, Global.ChestLootDataLocation,
                Global.RecipesDataLocation, Global.MobsDataLocation, Global.FishingDataLocation, Global.TileMapDataLocation
            };

            Assert.All(used, file => Assert.Contains(file, files));
        }

        private static string FindSolution()
        {
            string folder = AppContext.BaseDirectory;
            while (!File.Exists(Path.Combine(folder, "TileMaster.sln"))) folder = Path.GetDirectoryName(folder)!;
            return folder;
        }
    }
}
