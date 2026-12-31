using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.WorldGeneration;
using TileMaster.WorldGeneration.Passes;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>Rubies, emeralds and sapphires in the stone, and those that the mobs of the geodes leave.</summary>
    public class GemstoneVeinTests
    {
        private static readonly TileType[] Ores = { TileType.RubyOre, TileType.EmeraldOre, TileType.SapphireOre };

        public GemstoneVeinTests() => TestHelper.Initialize();

        // other tests shrink the map; use the size of a real one
        private static WorldGenContext Generate(int seed, IEnumerable<IWorldGenPass> passes) => WorldGenerator.Generate(
            new WorldGenContext(seed, 48 * Global.ChunkSize, 24 * Global.ChunkSize, Global.GroundLevel, Global.RockLevel), passes);

        /// <summary>The tiles of each vein of a block, joined by their sides or corners.</summary>
        private static List<List<(int X, int Y)>> FindVeins(WorldGenContext world, TileType ore)
        {
            var veins = new List<List<(int X, int Y)>>();
            var seen = new HashSet<(int X, int Y)>();
            for (int x = 0; x < world.Width; x++)
                for (int y = 0; y < world.Height; y++)
                {
                    if (world.Tiles[x, y] != (int)ore || !seen.Add((x, y))) continue;

                    var vein = new List<(int X, int Y)> { (x, y) };
                    for (int i = 0; i < vein.Count; i++)
                        for (int nearX = vein[i].X - 1; nearX <= vein[i].X + 1; nearX++)
                            for (int nearY = vein[i].Y - 1; nearY <= vein[i].Y + 1; nearY++)
                                if (world.Contains(nearX, nearY) && world.Tiles[nearX, nearY] == (int)ore && seen.Add((nearX, nearY))) vein.Add((nearX, nearY));
                    veins.Add(vein);
                }
            return veins;
        }

        [Fact]
        public void Veins_HaveThreeToSevenBlocks()
        {
            var world = Generate(7, new IWorldGenPass[] { new TerrainPass(), new RockLayerPass(), new DepositPass("Test", WorldGenRules.Ores) });

            Assert.All(Ores, ore =>
            {
                var sizes = FindVeins(world, ore).Select(vein => vein.Count).ToList();
                Assert.Equal(new[] { 3, 4, 5, 6, 7 }, sizes.Distinct().Order());
            });
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        public void Veins_AreScatteredInTheLowerPartOfTheMap(int seed)
        {
            var world = Generate(seed, WorldGenerator.CreateDefaultPasses());

            Assert.All(Ores, ore =>
            {
                var veins = FindVeins(world, ore);
                Assert.InRange(veins.Count, 10, 80);
                Assert.All(veins, vein =>
                {
                    Assert.True(vein.Count <= 7);
                    // they can grow a little out of the layer they start in
                    Assert.All(vein, tile => Assert.True(tile.Y > world.DeepLevel - 7, $"{ore} at {tile}, the depths start at {world.DeepLevel}"));
                });
            });
        }

        [Theory]
        [InlineData(TileType.RubyOre, Items.Ruby)]
        [InlineData(TileType.EmeraldOre, Items.Emerald)]
        [InlineData(TileType.SapphireOre, Items.Sapphire)]
        public void Mining_GivesTheGemstone_WithABronzePickaxe(TileType ore, Items gemstone)
        {
            var map = TestHelper.CreateTestMap();
            var tile = map.GetTileAt(10, 10);
            map.SetTile(tile, (int)ore);
            Assert.Equal((ore.ToString(), true), (Global.ReferenceTiles[(int)ore].Name, tile.IsSolid));

            Assert.Empty(TestHelper.Mine(map, tile, Global.ReferenceItems[(int)Items.CopperPickaxe]));
            Assert.Equal((int)gemstone, Assert.Single(TestHelper.Mine(map, tile, Global.ReferenceItems[(int)Items.BronzePickaxe])).Id);
            Assert.Equal((int)TileType.Air, tile.TileId);
        }

        [Fact]
        public void Ores_HaveThreeTexturesEach_AndSoundLikeRock()
        {
            var used = Ores.SelectMany(ore => new[] { 1, 2, 3 }.Select(i => Global.AtlasMap[$"{ore}{i}"].Rectangle)).ToList();

            Assert.Equal(9, used.Distinct().Count());
            Assert.All(Global.AtlasMap.Where(entry => !Ores.Any(ore => entry.Key.StartsWith(ore.ToString()))), entry => Assert.DoesNotContain(entry.Value.Rectangle, used));
            Assert.All(Ores, ore => Assert.Equal(Sound.MineRock, SoundManager.GetHitSound((int)ore)));
        }

        [Theory]
        [InlineData("Quartz Slime")]
        [InlineData("Quartz Guardian")]
        public void MobsOfTheGeodes_SometimesLeaveThem(string name)
        {
            var mob = Data.DataLoader.LoadMobs(Global.ReferenceItems).Single(m => m.Name == name);

            Assert.All(new[] { Items.Ruby, Items.Emerald, Items.Sapphire }, gemstone =>
                Assert.InRange(Assert.Single(mob.Drops, drop => drop.ItemId == (int)gemstone).Chance, 0.01f, 0.5f));
        }
    }
}
