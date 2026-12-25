using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.WorldGeneration;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>Uses save files, so it must not run at the same time as other tests that do.</summary>
    public class WorldSizeTests : IDisposable
    {
        private readonly (int Width, int Height) _previousChunks = (Global.MapWidthMultiplier, Global.MapHeightMultiplier);
        private readonly (int Width, int Height) _previousSize = (Global.MapWidth, Global.MapHeight);
        private readonly List<string> _created = new();

        public WorldSizeTests() => TestHelper.Initialize();

        public void Dispose()
        {
            SaveDataManager.CurrentWorld = SaveDataManager.FirstWorld;
            foreach (string name in _created) File.Delete(Path.Combine(Global.SaveDataFolderName, name + ".tlm"));
            (Global.MapWidthMultiplier, Global.MapHeightMultiplier) = _previousChunks;
            (Global.MapWidth, Global.MapHeight) = _previousSize;
            Global.IsMapLoaded = false;
        }

        private string UseNewWorld()
        {
            string name = SaveDataManager.GetNewWorldName();
            _created.Add(name);
            return SaveDataManager.CurrentWorld = name;
        }

        [Fact]
        public void EachSize_HasTwiceTheAreaOfTheOneBefore()
        {
            Assert.Equal((48, 24), (WorldSize.Small.Width, WorldSize.Small.Height));
            Assert.Equal(2 * WorldSize.Small.Width * WorldSize.Small.Height, WorldSize.Medium.Width * WorldSize.Medium.Height);
            Assert.Equal(2 * WorldSize.Medium.Width * WorldSize.Medium.Height, WorldSize.Big.Width * WorldSize.Big.Height);
        }

        [Theory]
        [InlineData("Medium", 1)]
        [InlineData("Medium", 4321)]
        [InlineData("Big", 1)]
        [InlineData("Big", 4321)]
        public void LargerWorlds_HaveEverythingASmallOneHas(string sizeName, int seed)
        {
            var size = WorldSize.All.Single(s => s.Name == sizeName);
            var world = WorldGenerator.Generate(
                new WorldGenContext(seed, size.Width * Global.ChunkSize, size.Height * Global.ChunkSize, Global.GroundLevel, Global.RockLevel),
                WorldGenerator.CreateDefaultPasses());

            Assert.NotNull(world.Desert);
            Assert.NotNull(world.Tundra);
            Assert.NotEmpty(world.MossPockets);
            Assert.True(world.Caverns.Count > 100, $"only {world.Caverns.Count} caverns");
            Assert.Contains(world.Caverns, cavern => cavern.Y > world.Height * 3 / 4);
            Assert.InRange(world.Surface[world.SpawnX], Global.GroundLevel - 16, Global.GroundLevel + 5);
        }

        [Fact]
        public void DeepLayers_GrowWithTheWorld()
        {
            Layer At(WorldSize size, int depth)
            {
                Global.SetMapSize(size.Width, size.Height);
                return Player.GetLayer(Global.GroundLevel + depth);
            }

            Assert.Equal(Layer.Underworld, At(WorldSize.Small, 300));
            Assert.Equal(Layer.Underground, At(WorldSize.Small, 299));
            Assert.Equal(Layer.Caverns, At(WorldSize.Big, 300));
            Assert.Equal(Layer.Underground, At(WorldSize.Big, 700));
            Assert.Equal(Layer.Underworld, At(WorldSize.Big, 800));
            Assert.All(WorldSize.All, size => Assert.Equal(Layer.Surface, At(size, 0)));
        }

        [Fact]
        public void NewWorld_KeepsTheOthersAndNothingOfTheLast()
        {
            string first = UseNewWorld();
            SaveDataManager.SaveGame(new WorldData { WorldWidth = 1, WorldHeight = 1 }, new Dictionary<int, Chunk>());
            var before = File.ReadAllBytes(Path.Combine(Global.SaveDataFolderName, first + ".tlm"));

            var container = ContainerManager.CreateContainer();
            StationManager.Create("Furnace");
            string second = UseNewWorld();
            Assert.NotEqual(first, second);
            Global.SetMapSize(WorldSize.Small.Width, WorldSize.Small.Height);
            new Map.Map().mapManager.GenerateMap();

            Assert.Equal(before, File.ReadAllBytes(Path.Combine(Global.SaveDataFolderName, first + ".tlm")));
            var worlds = SaveDataManager.GetWorlds();
            Assert.Contains(worlds, world => world.FileName == first);
            var created = worlds.Single(world => world.FileName == second);
            Assert.Equal("Small", WorldSize.GetName(created.Data.WorldWidth, created.Data.WorldHeight));

            // Loading sets the size and gives a new player the start of this world
            Global.SetMapSize(1, 1);
            var map = new Map.Map();
            var player = new Player();
            map.mapManager.LoadMap(player);
            Assert.Equal(48 * Global.ChunkSize, Global.MapWidth);
            Assert.Equal(48 * 24, map.Chunks.Length);
            Assert.Equal(Entity.Entity.SpawnPoint, player.GetPosition());
            Assert.Null(ContainerManager.GetContainer(container.Id));

            // The rest is in the chest of the workshop
            Assert.Equal("Copper Pickaxe", Assert.Single(player.ActionBar.Values.Concat(player.Inventory.Values), slot => slot != null).Item.Name);
            var chest = ContainerManager.GetContainer(Assert.Single(ContainerManager.Containers).Key);
            Assert.Contains(chest.Items.Values, slot => slot?.Item.Name == "Hammer");
            Assert.NotNull(SaveDataManager.LoadChunk(48 * 24));
        }

        [Fact]
        public void UnreadableWorld_IsListedWithoutData()
        {
            string name = UseNewWorld();
            Directory.CreateDirectory(Global.SaveDataFolderName);
            File.WriteAllText(Path.Combine(Global.SaveDataFolderName, name + ".tlm"), "not a world");

            Assert.Null(SaveDataManager.GetWorlds().Single(world => world.FileName == name).Data);
        }
    }
}
