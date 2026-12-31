using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.WorldGeneration;
using TileMaster.WorldGeneration.Passes;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>Uses save files, so it must not run at the same time as other tests that do.</summary>
    public class WorldSizeTests : IDisposable
    {
        private readonly List<string> _created = new();

        public WorldSizeTests() => TestHelper.Initialize();

        public void Dispose()
        {
            SaveDataManager.CurrentWorld = SaveDataManager.FirstWorld;
            foreach (string name in _created) File.Delete(Path.Combine(Global.SaveDataFolderName, name + ".tlm"));
        }

        private string UseNewWorld()
        {
            string name = SaveDataManager.GetNewWorldName();
            _created.Add(name);
            return SaveDataManager.CurrentWorld = name;
        }

        [Fact]
        public void Sizes_GrowByTheirArea()
        {
            Assert.Equal((48, 24), (WorldSize.Small.Width, WorldSize.Small.Height));
            Assert.Equal(2 * WorldSize.Small.Width * WorldSize.Small.Height, WorldSize.Medium.Width * WorldSize.Medium.Height);
            Assert.Equal(2 * WorldSize.Medium.Width * WorldSize.Medium.Height, WorldSize.Big.Width * WorldSize.Big.Height);
            Assert.Equal(4 * WorldSize.Big.Width * WorldSize.Big.Height, WorldSize.Huge.Width * WorldSize.Huge.Height);
        }

        [Theory]
        [InlineData("Medium", 1)]
        [InlineData("Medium", 4321)]
        [InlineData("Big", 1)]
        [InlineData("Big", 4321)]
        [InlineData("Huge", 1)]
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

        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        public void Biomes_GrowWithTheWorld(int seed)
        {
            WorldGenContext Generate(WorldSize size) => WorldGenerator.Generate(
                new WorldGenContext(seed, size.Width * Global.ChunkSize, size.Height * Global.ChunkSize, Global.GroundLevel, Global.RockLevel),
                new IWorldGenPass[] { new TerrainPass(), new RockLayerPass(), new DesertPass(), new TundraPass(), new VoidPass() });

            var small = Generate(WorldSize.Small);
            var huge = Generate(WorldSize.Huge);
            Assert.InRange(huge.Desert.Right - huge.Desert.Left, 4 * (small.Desert.Right - small.Desert.Left) - 4, 4 * (small.Desert.Right - small.Desert.Left) + 4);
            Assert.InRange(huge.Tundra.Right - huge.Tundra.Left, 4 * (small.Tundra.Right - small.Tundra.Left) - 4, 4 * (small.Tundra.Right - small.Tundra.Left) + 4);
            Assert.InRange(huge.Tundra.Depth, 4 * small.Tundra.Depth - 8, 4 * small.Tundra.Depth + 8);
            Assert.True(huge.Void.Right - huge.Void.Left > 800, $"the void is only {huge.Void.Right - huge.Void.Left} wide");
        }

        [Fact]
        public void DeepLayers_GrowWithTheWorld()
        {
            Layer At(WorldSize size, int depth)
            {
                var map = new Map.Map();
                map.SetSize(size.Width, size.Height);
                return map.GetLayer(map.GroundLevel + depth);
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

            string second = UseNewWorld();
            Assert.NotEqual(first, second);
            var generated = new Map.Map();
            generated.SetSize(WorldSize.Small.Width, WorldSize.Small.Height);
            generated.mapManager.GenerateMap();

            Assert.Equal(before, File.ReadAllBytes(Path.Combine(Global.SaveDataFolderName, first + ".tlm")));
            var worlds = SaveDataManager.GetWorlds();
            Assert.Contains(worlds, world => world.FileName == first);
            var created = worlds.Single(world => world.FileName == second);
            Assert.Equal("Small", WorldSize.GetName(created.Data.WorldWidth, created.Data.WorldHeight));

            // Loading sets the size and gives a new player the start of this world
            var map = new Map.Map();
            map.SetSize(1, 1);
            var player = new Player();
            map.mapManager.LoadMap(player);
            Assert.Equal(48 * Global.ChunkSize, map.TilesWide);
            Assert.Equal(48 * 24, map.Chunks.Length);
            Assert.Equal(map.SpawnPoint, player.GetPosition());

            // The rest is in the chests of the structures, one of them that of the workshop
            Assert.Equal(new[] { "Copper Pickaxe", "Basic Survival Book" }, player.ActionBar.Values.Concat(player.Inventory.Values).Where(slot => slot != null).Select(slot => slot.Item.Name));
            Assert.Equal(generated.containers.Containers.Keys.Order(), map.containers.Containers.Keys.Order());
            Assert.Single(map.containers.Containers.Keys.Select(map.containers.GetContainer), chest => chest.Items.Values.Any(slot => slot?.Item.Name == "Hammer"));
            Assert.NotNull(SaveDataManager.LoadChunk(48 * 24, map.ChunksPerRow));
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
