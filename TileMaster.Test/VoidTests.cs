using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.WorldGeneration;
using TileMaster.WorldGeneration.Passes;
using Xunit;

namespace TileMaster.Test
{
    public class VoidTests
    {
        private const int GroundY = 45;
        private const int X = 48;

        private static readonly TileType[] VoidGround = { TileType.VoidDirt, TileType.VoidStone, TileType.VoidGranite, TileType.VoidGrass, TileType.VoidOre };

        private static WorldGenContext Generate(int seed, WorldSize? size = null, IEnumerable<IWorldGenPass>? passes = null)
        {
            size ??= WorldSize.Medium;
            return WorldGenerator.Generate(
                new WorldGenContext(seed, size.Width * Global.ChunkSize, size.Height * Global.ChunkSize, Global.GroundLevel, Global.RockLevel),
                passes ?? WorldGenerator.CreateDefaultPasses());
        }

        /// <summary>Void dirt from <see cref="GroundY"/> down, with a row of void grass on top.</summary>
        private static Map.Map CreateMap(int width = 3, TileType ground = TileType.VoidDirt, TileType top = TileType.VoidGrass)
        {
            var map = TestHelper.CreateTestMap(width, 2);
            for (int x = 0; x < map.TilesWide; x++)
                for (int y = GroundY; y < map.TilesHigh; y++) map.SetTile(map.GetTileAt(x, y), (int)(y == GroundY ? top : ground));
            return map;
        }

        private static List<TileType> TreeTiles(Map.Map map) => map.Chunks.SelectMany(c => c.Tiles)
            .Where(t => TreeSpecies.IsTrunk(t.TileId) || TreeSpecies.IsLeaf(t.TileId)).Select(t => (TileType)t.TileId).ToList();

        private static void Grow(Map.Map map, double spread = 1, double tall = 0)
        {
            var grass = new GrassManager(map, new Random(1)) { SpreadChance = spread, TallGrassChance = tall };
            for (int chunk = 1; chunk <= map.Chunks.Length; chunk++) grass.GrowGrass(chunk);
        }

        private static void PourLava(Map.Map map, int x, int y)
        {
            var tile = map.GetTileAt(x, y);
            tile.Water = WaterManager.Full;
            tile.IsLava = true;
        }

        #region Blocks
        [Theory]
        [InlineData(TileType.VoidDirt, TileType.Dirt, 2)]
        [InlineData(TileType.VoidGrass, TileType.DirtWithGrass, 2)]
        [InlineData(TileType.VoidStone, TileType.Stone, 2)]
        [InlineData(TileType.VoidGranite, TileType.Granite, 2)]
        [InlineData(TileType.VoidOre, TileType.IronOre, 2)]
        [InlineData(TileType.VoidTrunk, TileType.TreeTrunk, 10)]
        [InlineData(TileType.VoidLeaf, TileType.TreeLeaf, 10)]
        public void VoidBlocks_AreHarderThanTheirCounterparts(TileType block, TileType counterpart, int times)
        {
            TestHelper.Initialize();
            Assert.Equal(Global.ReferenceTiles[(int)counterpart].Hardness * times, Global.ReferenceTiles[(int)block].Hardness);
        }

        [Theory]
        [InlineData(TileType.VoidDirt, Items.VoidDirt)]
        [InlineData(TileType.VoidStone, Items.VoidStone)]
        [InlineData(TileType.VoidGranite, Items.VoidGranite)]
        [InlineData(TileType.VoidWoodBlock, Items.VoidWoodBlock)]
        public void VoidBlocks_GiveThemselves(TileType block, Items item)
        {
            var map = CreateMap();
            var tile = map.GetTileAt(X, GroundY);
            map.SetTile(tile, (int)block);
            var pickaxe = Global.ReferenceItems.Where(i => i.Name.EndsWith("Pickaxe")).First();
            Assert.Equal((int)item, Assert.Single(TestHelper.Mine(map, tile, pickaxe)).Id);
        }
        #endregion

        #region Grass
        [Fact]
        public void VoidGrass_SpreadsOverVoidDirtOnly()
        {
            var map = CreateMap(top: TileType.VoidDirt);
            map.SetTile(map.GetTileAt(X, GroundY), (int)TileType.VoidGrass);
            map.SetTile(map.GetTileAt(X + 1, GroundY), (int)TileType.Dirt);
            map.SetTile(map.GetTileAt(X + 2, GroundY), (int)TileType.Mud);

            Grow(map);

            Assert.Equal((int)TileType.VoidGrass, map.GetTileAt(X - 1, GroundY).TileId);
            Assert.Equal((int)TileType.Dirt, map.GetTileAt(X + 1, GroundY).TileId);
            Assert.Equal((int)TileType.Mud, map.GetTileAt(X + 2, GroundY).TileId);
        }

        [Fact]
        public void CommonGrass_DoesNotSpreadOverVoidDirt()
        {
            var map = CreateMap(top: TileType.VoidDirt);
            map.SetTile(map.GetTileAt(X, GroundY), (int)TileType.DirtWithGrass);
            Grow(map);
            Assert.Equal((int)TileType.VoidDirt, map.GetTileAt(X - 1, GroundY).TileId);
        }

        [Fact]
        public void Lava_DoesNothingToVoidGrass()
        {
            var map = CreateMap();
            map.SetTile(map.GetTileAt(X + 2, GroundY - 1), (int)TileType.TallVoidGrass);
            for (int x = X - 3; x <= X; x++) PourLava(map, x, GroundY - 1);
            map.SetTile(map.GetTileAt(X - 1, GroundY), (int)TileType.VoidDirt);

            Grow(map);

            // It even grows back under it
            for (int x = X - 3; x <= X + 2; x++) Assert.Equal((int)TileType.VoidGrass, map.GetTileAt(x, GroundY).TileId);
            Assert.Equal((int)TileType.TallVoidGrass, map.GetTileAt(X + 2, GroundY - 1).TileId);
        }

        [Fact]
        public void Lava_StillKillsCommonGrass()
        {
            var map = CreateMap(ground: TileType.Dirt, top: TileType.DirtWithGrass);
            PourLava(map, X, GroundY - 1);
            Grow(map);
            Assert.Equal((int)TileType.Dirt, map.GetTileAt(X + 1, GroundY).TileId);
        }

        [Fact]
        public void VoidGrass_UnderBlocksOrWater_Dies()
        {
            var map = CreateMap();
            map.SetTile(map.GetTileAt(X, GroundY - 1), (int)TileType.VoidStone);
            map.GetTileAt(X + 4, GroundY - 1).Water = WaterManager.Full;
            Grow(map, spread: 0);
            Assert.Equal((int)TileType.VoidDirt, map.GetTileAt(X, GroundY).TileId);
            Assert.Equal((int)TileType.VoidDirt, map.GetTileAt(X + 4, GroundY).TileId);
        }

        [Fact]
        public void TallVoidGrass_GrowsOnVoidGrass()
        {
            var map = CreateMap();
            Grow(map, tall: 1);
            Assert.Equal((int)TileType.TallVoidGrass, map.GetTileAt(X, GroundY - 1).TileId);
        }

        [Fact]
        public void VoidGrass_GlowsFaintly()
        {
            TestHelper.Initialize();
            foreach (var type in new[] { TileType.VoidGrass, TileType.TallVoidGrass })
            {
                var tile = Global.ReferenceTiles[(int)type];
                // Less than the fungal grass, and not enough to keep the mobs of the void away
                Assert.InRange(tile.LightIntensity, 0.2f, Global.ReferenceTiles[(int)TileType.FungalGrass].LightIntensity - 0.1f);
            }
        }

        [Fact]
        public void EachSoil_HasItsOwnGrassTiles()
        {
            var soils = new[] { TileType.Dirt, TileType.Mud, TileType.VoidDirt };
            var tiles = soils.SelectMany(soil => Enumerable.Range(0, GrassAutotile.KeyCount).Select(key => GrassAutotile.GetSourceRectangle(key, soil))).ToList();
            Assert.Equal(tiles.Count, tiles.Distinct().Count());
            Assert.All(tiles, tile => Assert.True(tile.Right <= 2048));

            var map = CreateMap();
            var grass = map.GetTileAt(X, GroundY);
            GrassAutotile.Apply(map, grass);
            Assert.Equal(GrassAutotile.GetSourceRectangle(GrassAutotile.ComputeKey(map, grass), TileType.VoidDirt), grass.SourceRectangle);
        }
        #endregion

        #region Trees
        [Fact]
        public void TreeSeed_OnVoidGrass_GrowsIntoAVoidTree()
        {
            var map = CreateMap();
            var tile = map.GetTileAt(X, GroundY - 1);
            Assert.True(map.PlaceTile(tile.ChunkId, tile.GlobalId, Global.ReferenceItems[(int)Items.TreeSeed].TileId));
            map.saplings.Update(SaplingManager.MaxGrowTime);
            Assert.Equal((int)TileType.VoidTrunk, map.GetTileAt(X, GroundY - 1).TileId);
            Assert.Subset(new HashSet<TileType> { TileType.VoidTrunk, TileType.VoidLeaf }, TreeTiles(map).ToHashSet());
        }

        [Fact]
        public void DeadTree_IsConnected_AndMoreWoodThanLeaves()
        {
            int wood = 0, leaves = 0;
            for (int seed = 0; seed < 200; seed++)
            {
                var tree = TreeBlueprint.Create(TreeShape.Dead, new Random(seed));
                Assert.Contains(new Point(0, 0), tree.Wood);
                var tiles = tree.Wood.Concat(tree.Leaves).ToHashSet();
                var reached = new HashSet<Point> { Point.Zero };
                var queue = new Queue<Point>(reached);
                while (queue.TryDequeue(out var p))
                    foreach (var next in new[] { new Point(p.X + 1, p.Y), new Point(p.X - 1, p.Y), new Point(p.X, p.Y + 1), new Point(p.X, p.Y - 1) })
                        if (tiles.Contains(next) && reached.Add(next)) queue.Enqueue(next);
                Assert.Equal(tiles.Count, reached.Count);
                wood += tree.Wood.Count;
                leaves += tree.Leaves.Count;
            }
            Assert.True(wood > leaves, $"{wood} wood and {leaves} leaves");
        }

        [Fact]
        public void PlantVoid_OnlyPlantsOnVoidGrass()
        {
            var map = CreateMap(12);
            int edge = map.TilesWide / 2;
            for (int x = 0; x < edge; x++) map.SetTile(map.GetTileAt(x, GroundY), (int)TileType.Dirt);
            WorldDecorator.PlantVoid(map, new Random(2));
            var feet = Enumerable.Range(0, map.TilesWide).Where(x => TreeSpecies.IsTrunk(map.GetTileAt(x, GroundY - 1).TileId)).ToList();
            Assert.True(feet.Count >= 3, $"{feet.Count} trees");
            Assert.All(feet, x => Assert.True(x >= edge));
        }
        #endregion

        #region Generation
        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        public void Void_IsADeepShaft_AwayFromTheSpawnAndTheOtherBiomes(int seed)
        {
            foreach (var size in new[] { WorldSize.Small, WorldSize.Medium })
            {
                var world = Generate(seed, size);
                if (world.Void == null)
                {
                    Assert.Equal(WorldSize.Small, size);
                    continue;
                }
                var land = world.Void;
                Assert.True(land.Left > world.SpawnX + 100 || land.Right < world.SpawnX - 100);
                Assert.True(land.Right < world.Desert.Left || land.Left > world.Desert.Right);
                Assert.True(land.Right < world.Tundra.Left || land.Left > world.Tundra.Right);

                for (int x = 0; x < world.Width; x++)
                    for (int y = 0; y < world.Height; y++)
                    {
                        var tile = (TileType)world.Tiles[x, y];
                        if (VoidGround.Contains(tile)) Assert.True(land.Contains(x, y), $"{tile} at ({x}, {y})");
                        // Nothing else is left well inside of it
                        else if (Math.Abs(x - land.Center) < land.GetHalfWidth(y) - 12) Assert.True(tile == TileType.Air, $"{tile} at ({x}, {y})");
                    }
            }
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        public void BigEnoughWorlds_HaveAWideVoid(int seed)
        {
            var land = Generate(seed, WorldSize.Big, new IWorldGenPass[] { new TerrainPass(), new RockLayerPass(), new DesertPass(), new TundraPass(), new VoidPass() }).Void;
            // A third wider than in a medium world, like the world itself
            Assert.InRange(land.Right - land.Left + 1, 340 * 4 / 3, 440 * 4 / 3);
            Assert.True(land.Depth > 400, $"{land.Depth} deep");
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        public void HalfOfTheWaterOfTheVoid_IsLava(int seed)
        {
            var passes = WorldGenerator.CreateDefaultPasses();
            int index = passes.FindIndex(pass => pass is VoidLakePass);
            var world = Generate(seed, WorldSize.Medium, passes.Take(index));
            bool IsInside(List<(int X, int Y)> body) => body.Count(tile => world.Void.Contains(tile.X, tile.Y)) * 2 > body.Count;
            var before = VoidLakePass.FindWater(world).Where(IsInside).ToList();
            Assert.True(before.Count >= 2, $"{before.Count} lakes");

            new VoidLakePass().Apply(world, new Random(seed));

            int turned = before.Count(body => body.All(tile => world.Lava[tile.X, tile.Y]));
            Assert.Equal((before.Count + 1) / 2, turned);
            Assert.Equal(before.Count - turned, before.Count(body => body.All(tile => !world.Lava[tile.X, tile.Y])));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        public void VoidOre_IsEnoughForASet_EvenInSmallWorlds(int seed)
        {
            // That it is only in the void is checked with the rest of its ground
            var world = Generate(seed, WorldSize.Small);
            int ores = world.Tiles.Cast<int>().Count(tile => tile == (int)TileType.VoidOre);
            Assert.True(ores > 200, $"{ores} ores");
        }

        [Theory]
        [InlineData(TileType.VoidDirt, 1)]
        [InlineData(TileType.VoidStone, 2)]
        [InlineData(TileType.VoidOre, 2)]
        [InlineData(TileType.VoidGranite, 2)]
        [InlineData(TileType.VoidTrunk, 8)]
        public void VoidPickaxe_IsMadeForTheVoid(TileType type, int blows)
        {
            TestHelper.Initialize();
            int power = Global.ReferenceItems[(int)Items.VoidPickaxe].ToolPower;
            Assert.Equal(blows, (int)Math.Ceiling(Global.ReferenceTiles[(int)type].Hardness / (double)power));
        }

        [Fact]
        public void NothingDropsVoidOre()
        {
            TestHelper.Initialize();
            Assert.DoesNotContain(DataLoader.LoadMobs(Global.ReferenceItems).SelectMany(mob => mob.Drops ?? new()), drop => drop.Item == "Void Ore");
        }

        [Fact]
        public void SurfaceOfTheVoid_IsCoveredByVoidGrass()
        {
            var world = Generate(4321);
            int grass = 0, columns = 0;
            for (int x = world.Void.Left + 12; x <= world.Void.Right - 12; x++)
            {
                int y = world.Surface[x];
                while (y < world.Height && world.Tiles[x, y] == (int)TileType.Air) y++;
                Assert.NotEqual((int)TileType.DirtWithGrass, world.Tiles[x, y]);
                columns++;
                if (world.Tiles[x, y] == (int)TileType.VoidGrass) grass++;
            }
            Assert.True(grass > columns / 2, $"{grass} of {columns}");
        }
        #endregion

        #region Biome, light and mobs
        [Theory]
        [InlineData(TileType.VoidDirt)]
        [InlineData(TileType.VoidStone)]
        [InlineData(TileType.VoidGranite)]
        [InlineData(TileType.VoidGrass)]
        public void VoidBlocks_MakeTheVoid_OnTheSurfaceAndInTheCaves(TileType ground)
        {
            foreach (var (groundLevel, isSurface) in new[] { (GroundY, true), (-200, false) })
            {
                var map = CreateMap(ground: ground, top: ground);
                map.GroundLevel = groundLevel;
                Assert.Equal(isSurface, map.GetLayer(GroundY) == Layer.Surface);
                Assert.Equal(Biome.Void, BiomeFinder.GetBiome(map, X, GroundY));
            }
        }

        [Theory]
        [InlineData(TileType.VoidDirt)]
        [InlineData(TileType.VoidStone)]
        public void VoidWalls_MakeTheVoid_InTheCaves_AlsoNextToOtherRock(TileType wall)
        {
            var map = CreateMap(ground: TileType.Stone, top: TileType.Stone);
            map.GroundLevel = -200;
            Assert.Null(BiomeFinder.GetBiome(map, X, GroundY - 3));
            for (int x = X - 5; x <= X + 5; x++)
                for (int y = GroundY - 10; y < GroundY; y++) map.GetBackgroundTileAt(x, y).TileId = (int)wall;
            Assert.Equal(Biome.Void, BiomeFinder.GetBiome(map, X, GroundY - 3));
        }

        private static WeatherCycle CreateWeather(Biome biome, float time, Weather weather = Weather.Sunny)
        {
            var cycle = new WeatherCycle(new DayNightCycle { TimeOfDay = time }, new Random(1));
            cycle.Restore(weather, 1000f);
            cycle.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(0.01)), biome);
            return cycle;
        }

        [Fact]
        public void Daylight_IsReducedBy80Percent()
        {
            var forest = CreateWeather(Biome.Forest, 0.5f).Sunlight;
            var gloom = CreateWeather(Biome.Void, 0.5f).Sunlight;
            Assert.InRange(gloom.R, forest.R * 0.2f - 1, forest.R * 0.2f + 1);
            Assert.InRange(gloom.B, forest.B * 0.2f - 1, forest.B * 0.2f + 1);

            // The nights are not brighter than the days
            Assert.True(CreateWeather(Biome.Void, 0f).Sunlight.G <= gloom.G);
        }

        [Fact]
        public void Gloom_FadesInAndOut()
        {
            var weather = CreateWeather(Biome.Forest, 0.5f);
            void Wait(Biome biome, float seconds) => weather.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(seconds)), biome);
            Wait(Biome.Void, WeatherCycle.FadeSeconds / 2);
            Assert.InRange(weather.Gloom, 0.4f, 0.6f);
            Wait(Biome.Void, WeatherCycle.FadeSeconds);
            Assert.Equal(1f, weather.Gloom);
            Wait(Biome.Forest, WeatherCycle.FadeSeconds + 1);
            Assert.Equal(0f, weather.Gloom);
        }

        [Fact]
        public void ItNeverRainsInTheVoid()
        {
            var weather = CreateWeather(Biome.Void, 0.5f, Weather.Rainy);
            Assert.Equal(Weather.Overcast, weather.Local);
            Assert.Equal(0f, weather.RainAmount);
        }

        [Theory]
        [InlineData(Mobs.VoidSlime, TileType.VoidDirt, 50, true)]
        [InlineData(Mobs.VoidZombie, TileType.VoidDirt, 50, true)]
        [InlineData(Mobs.VoidBat, TileType.VoidDirt, 50, true)]
        [InlineData(Mobs.VoidSlime, TileType.VoidDirt, 255, false)]
        [InlineData(Mobs.VoidZombie, TileType.Dirt, 50, false)]
        [InlineData(Mobs.VoidBat, TileType.Dirt, 50, false)]
        [InlineData(Mobs.Zombie, TileType.VoidDirt, 50, false)]
        [InlineData(Mobs.Slime, TileType.VoidDirt, 50, false)]
        [InlineData(Mobs.Zombie, TileType.Dirt, 50, true)]
        public void OnlyTheMobsOfTheVoid_AppearInIt(Mobs type, TileType ground, byte light, bool appears)
        {
            const int GroundRow = 60;
            TestHelper.Initialize();
            var reference = DataLoader.LoadMobs(Global.ReferenceItems)[(int)type];
            Assert.Equal((int)type, reference.Id);
            var screen = new Rectangle(80 * 16, 45 * 16, 32 * 16, 20 * 16);
            var persistence = new Rectangle(50 * 16, 25 * 16, 92 * 16, 60 * 16);
            var map = TestHelper.CreateTestMap(6, 4, GroundRow);
            for (int x = 0; x < map.TilesWide; x++)
                for (int y = GroundRow; y < map.TilesHigh; y++) map.SetTile(map.GetTileAt(x, y), (int)ground);
            foreach (var chunk in map.Chunks) foreach (var tile in chunk.Tiles) tile.SetColor(light, light, light);
            var mobs = new MobManager(map, null, null, new Random(1));

            Assert.Equal(appears, Enumerable.Range(0, 40).Any(_ => mobs.TryFindSpawnPosition(reference, screen, persistence, out Vector2 _)));
        }

        [Theory]
        [InlineData(Mobs.VoidSlime, "Slime")]
        [InlineData(Mobs.VoidZombie, "Zombie")]
        [InlineData(Mobs.VoidBat, "Bat")]
        public void MobsOfTheVoid_AreStrongerThanTheRestOfTheirKind(Mobs type, string kind)
        {
            TestHelper.Initialize();
            var all = DataLoader.LoadMobs(Global.ReferenceItems);
            var mob = all[(int)type];
            Assert.All(all.Where(other => other != mob && !other.IsBoss && other.Name.EndsWith(kind)), other =>
            {
                Assert.True(mob.Health >= other.Health * 2, other.Name);
                Assert.True(mob.AttackPower > other.AttackPower * 1.5f, other.Name);
                Assert.True(mob.Defense > other.Defense, other.Name);
            });
        }
        #endregion
    }
}
