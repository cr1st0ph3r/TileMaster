using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.Model;
using TileMaster.WorldGeneration;
using TileMaster.WorldGeneration.Passes;
using Xunit;

namespace TileMaster.Test
{
    public class UnderworldTests
    {
        private const int GroundY = 45;
        private const int X = 48;
        private static readonly int Tile = Global.TileSize;

        private static readonly GameTime Frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60f));
        private static readonly TileType[] UnderworldGround = { TileType.Ash, TileType.AshGrass, TileType.Basalt };

        // The tests only read them
        private static readonly Dictionary<(int, WorldSize), WorldGenContext> Worlds = new();

        private static WorldGenContext Generate(int seed, WorldSize? size = null)
        {
            size ??= WorldSize.Small;
            if (!Worlds.TryGetValue((seed, size), out var world))
            {
                world = Worlds[(seed, size)] = WorldGenerator.Generate(
                    new WorldGenContext(seed, size.Width * Global.ChunkSize, size.Height * Global.ChunkSize, Global.GroundLevel, Global.RockLevel),
                    WorldGenerator.CreateDefaultPasses());
            }
            return world;
        }

        /// <summary>Ash from <see cref="GroundY"/> down, with a row of ash grass on top.</summary>
        private static Map.Map CreateMap(int width = 3, TileType ground = TileType.Ash, TileType top = TileType.AshGrass, int? groundLevel = null)
        {
            var map = TestHelper.CreateTestMap(width, 2, groundLevel);
            for (int x = 0; x < map.TilesWide; x++)
                for (int y = GroundY; y < map.TilesHigh; y++) map.SetTile(map.GetTileAt(x, y), (int)(y == GroundY ? top : ground));
            return map;
        }

        private static void PourLava(Map.Map map, int x, int y)
        {
            var tile = map.GetTileAt(x, y);
            tile.Water = WaterManager.Full;
            tile.IsLava = true;
        }

        private static ReferenceMob Get(Mobs type)
        {
            TestHelper.Initialize();
            var reference = DataLoader.LoadMobs(Global.ReferenceItems)[(int)type];
            Assert.Equal((int)type, reference.Id);
            return reference;
        }

        #region Generation
        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        public void Caverns_FillTheBottomOfTheMap_ButNeverJoin(int seed)
        {
            foreach (var size in new[] { WorldSize.Small, WorldSize.Medium })
            {
                var world = Generate(seed, size);
                var caverns = world.UnderworldCaverns;
                Assert.Equal(world.Width / 256, caverns.Count);
                Assert.True(caverns.Sum(cavern => cavern.Width) > world.Width * 0.75);
                Assert.All(caverns, cavern =>
                {
                    Assert.True(cavern.Left > 0 && cavern.Right < world.Width - 1);
                    Assert.True(cavern.Bottom < world.Height - WorldGenContext.Border);
                    Assert.True(cavern.Top > world.LavaLevel);
                    Assert.True(world.Height - cavern.Top <= Global.EmberRows, "too high for the light of the embers");
                });
                Assert.All(caverns.Zip(caverns.Skip(1)), pair => Assert.True(pair.Second.Left - pair.First.Right >= 16, $"{pair.First} and {pair.Second}"));

                // Most of each one is open
                Assert.All(caverns, cavern =>
                {
                    int open = 0;
                    for (int x = cavern.Left; x <= cavern.Right; x++)
                        for (int y = cavern.Top; y <= cavern.Bottom; y++) if (world.Tiles[x, y] == (int)TileType.Air) open++;
                    Assert.True(open > cavern.Width * (cavern.Bottom - cavern.Top + 1) * 0.55, $"{open} open tiles in {cavern}");
                });
            }
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        public void Ground_IsOnlyAroundTheCaverns_AndCoveredByAshGrass(int seed)
        {
            var world = Generate(seed);
            int grass = 0;
            for (int x = 0; x < world.Width; x++)
                for (int y = 0; y < world.Height; y++)
                {
                    var tile = (TileType)world.Tiles[x, y];
                    if (UnderworldGround.Contains(tile)) Assert.True(y >= world.Height - UnderworldPass.MaxReach, $"{tile} at ({x}, {y})");
                    if (tile == TileType.AshGrass)
                    {
                        grass++;
                        Assert.Equal((int)TileType.Air, world.Tiles[x, y - 1]);
                    }
                }
            Assert.True(grass > world.UnderworldCaverns.Sum(cavern => cavern.Width) / 2, $"{grass} blocks of grass");
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        public void Caverns_HaveLakesOfLava_AndDryGround_ButNoWater(int seed)
        {
            var world = Generate(seed);
            Assert.All(world.UnderworldCaverns, cavern =>
            {
                int lava = 0;
                for (int x = cavern.Left; x <= cavern.Right; x++)
                {
                    bool hasLava = false;
                    for (int y = cavern.Top; y <= cavern.Bottom; y++)
                    {
                        if (world.Water[x, y] == 0) continue;
                        Assert.True(world.Lava[x, y], $"water at ({x}, {y})");
                        hasLava = true;
                    }
                    if (hasLava) lava++;
                }
                Assert.InRange(lava, 1, cavern.Width * 3 / 4);
            });
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        [InlineData(99999999)]
        public void EveryCavern_CanBeReachedFromTheCavesAbove(int seed)
        {
            var world = Generate(seed);
            var start = world.Caverns.MinBy(cavern => cavern.Y);
            var open = new bool[world.Width, world.Height];
            var queue = new Queue<Point>(new[] { new Point(start.X, start.Y) });
            while (queue.TryDequeue(out var p))
            {
                if (!world.Contains(p.X, p.Y) || open[p.X, p.Y] || world.Tiles[p.X, p.Y] != (int)TileType.Air) continue;
                open[p.X, p.Y] = true;
                foreach (var next in new[] { new Point(p.X + 1, p.Y), new Point(p.X - 1, p.Y), new Point(p.X, p.Y + 1), new Point(p.X, p.Y - 1) }) queue.Enqueue(next);
            }
            Assert.All(world.UnderworldCaverns, cavern => Assert.True(open[(int)cavern.CenterX, (int)cavern.CenterY], $"{cavern} is closed off"));
        }

        [Fact]
        public void Walls_AreOpenInTheMiddle_WithAFrameOfAsh()
        {
            var world = Generate(4321);
            Assert.All(world.UnderworldCaverns, cavern =>
            {
                Assert.Equal((int)TileType.Air, world.Walls[(int)cavern.CenterX, (int)cavern.CenterY]);
                Assert.Equal((int)TileType.Ash, world.Walls[(int)cavern.CenterX, cavern.Bottom]);
                Assert.Equal((int)TileType.Ash, world.Walls[cavern.Left + 1, (int)cavern.CenterY]);
            });
        }

        [Fact]
        public void Buildings_StandOnTheFloor_WithAChest()
        {
            var map = CreateMap(12);
            var cavern = new Rectangle(0, 5, map.TilesWide, GroundY - 5);
            // A lake that they have to avoid
            for (int x = 100; x < 200; x++) PourLava(map, x, GroundY - 1);
            var built = new List<(Structure Structure, Rectangle Area)>();

            StructureGenerator.GenerateUnderworld(map, new Random(3), new[] { cavern }, built);

            Assert.True(built.Count >= 2, $"{built.Count} buildings");
            Assert.All(built, building =>
            {
                Assert.Equal(GroundY, building.Area.Bottom - 1);
                Assert.True(building.Area.Right <= 100 || building.Area.Left >= 200);
                for (int x = building.Area.Left + 1; x < building.Area.Right - 1; x++) Assert.Equal((int)TileType.BasaltBrick, map.GetTileAt(x, GroundY).TileId);
                var items = Enumerable.Range(building.Area.Left, building.Area.Width).SelectMany(x => Enumerable.Range(building.Area.Top, building.Area.Height).Select(y => map.GetTileAt(x, y)));
                Assert.Contains(items, tile => tile.PlacedItem?.IsContainer == true);
            });
        }

        [Fact]
        public void Plans_AreValid()
        {
            Assert.All(Structure.Underworld, plan =>
            {
                Assert.All(plan.Rows, row => Assert.Equal(plan.Width, row.Length));
                Assert.Single(string.Concat(plan.Rows), symbol => symbol == 'C');
                Assert.True(plan.IsUnderground);
            });
        }
        #endregion

        #region Plants
        [Fact]
        public void AshGrass_SpreadsOverAshOnly_AlsoUnderLava()
        {
            var map = CreateMap(top: TileType.Ash);
            map.SetTile(map.GetTileAt(X, GroundY), (int)TileType.AshGrass);
            map.SetTile(map.GetTileAt(X + 1, GroundY), (int)TileType.Dirt);
            PourLava(map, X, GroundY - 1);
            PourLava(map, X - 1, GroundY - 1);

            var grass = new GrassManager(map, new Random(1)) { SpreadChance = 1, TallGrassChance = 0 };
            for (int chunk = 1; chunk <= map.Chunks.Length; chunk++) grass.GrowGrass(chunk);

            Assert.Equal((int)TileType.AshGrass, map.GetTileAt(X, GroundY).TileId);
            Assert.Equal((int)TileType.AshGrass, map.GetTileAt(X - 1, GroundY).TileId);
            Assert.Equal((int)TileType.Dirt, map.GetTileAt(X + 1, GroundY).TileId);
        }

        [Fact]
        public void TallAshGrass_GrowsOnAshGrass()
        {
            var map = CreateMap();
            var grass = new GrassManager(map, new Random(1)) { SpreadChance = 0, TallGrassChance = 1 };
            for (int chunk = 1; chunk <= map.Chunks.Length; chunk++) grass.GrowGrass(chunk);
            Assert.Equal((int)TileType.TallAshGrass, map.GetTileAt(X, GroundY - 1).TileId);
        }

        [Fact]
        public void TreeSeed_OnAshGrass_BecomesABurningTree()
        {
            Assert.True(TreeSpecies.Common.GrowsOn((int)TileType.AshGrass));
            Assert.False(TreeSpecies.Ipes[0].GrowsOn((int)TileType.AshGrass));
            for (int seed = 0; seed < 20; seed++)
            {
                var map = CreateMap();
                Assert.True(FeatureGenerator.PlantTree(map, X, GroundY - 1, new Random(seed)));
                var parts = map.Chunks.SelectMany(c => c.Tiles).Select(t => (TileType)t.TileId).Where(t => TreeSpecies.IsTrunk((int)t) || TreeSpecies.IsLeaf((int)t)).ToHashSet();
                Assert.Equal(new HashSet<TileType> { TileType.AshTrunk, TileType.AshLeaf }, parts);
            }
        }

        [Fact]
        public void AshTrees_KeepAwayFromTheBuildings()
        {
            var map = CreateMap(12);
            var building = new Rectangle(150, GroundY - 10, 60, 14);
            int trees = WorldDecorator.PlantAshTrees(map, new Random(2), new[] { building });
            Assert.True(trees >= 5, $"{trees} trees");
            for (int x = building.Left; x < building.Right; x++) Assert.False(TreeSpecies.IsTrunk(map.GetTileAt(x, GroundY - 1).TileId));
        }
        #endregion

        #region Biome, light and mobs
        [Theory]
        [InlineData(TileType.Ash)]
        [InlineData(TileType.Basalt)]
        [InlineData(TileType.AshGrass)]
        public void Blocks_MakeTheUnderworld_OnlyInTheCaves(TileType ground)
        {
            var cave = CreateMap(ground: ground, top: ground, groundLevel: -200);
            Assert.Equal(Biome.Underworld, BiomeFinder.GetBiome(cave, X, GroundY - 3));
            // Far from everything the ground below decides
            Assert.Equal(Biome.Underworld, BiomeFinder.GetBiome(cave, X, 5));

            var surface = CreateMap(ground: ground, top: ground, groundLevel: GroundY);
            Assert.Null(BiomeFinder.GetBiome(surface, X, GroundY - 3));
        }

        [Fact]
        public void HighCave_OverCommonGround_HasNoBiome()
        {
            var map = CreateMap(ground: TileType.Stone, top: TileType.Stone, groundLevel: -200);
            Assert.Null(BiomeFinder.GetBiome(map, X, 5));
        }

        [Fact]
        public void OpenCaves_AreLitByTheEmbers_ButOnlyAtTheBottomOfTheMap()
        {
            Color GetLight(int groundLevel, TileType wall)
            {
                var map = TestHelper.CreateTestMap(3, 2, groundLevel);
                for (int x = 0; x < map.TilesWide; x++)
                    for (int y = 0; y < map.TilesHigh; y++)
                    {
                        if (y < 10) map.SetTile(map.GetTileAt(x, y), (int)TileType.Stone); // no sun
                        map.GetBackgroundTileAt(x, y).TileId = (int)wall;
                    }
                map.tileShadeMgr.ComputeLighting(new Rectangle(0, 0, map.TilesWide, map.TilesHigh), map.GetLayer(GroundY), 0, Color.White);
                return map.GetTileAt(X, GroundY).GetLight();
            }

            var ember = GetLight(-2000, TileType.Air);
            Assert.True(ember.R > ember.G && ember.G > ember.B && ember.R > 100, ember.ToString());
            Assert.Equal(0, GetLight(-2000, TileType.Ash).R);
            Assert.Equal(0, GetLight(-120, TileType.Air).R);
        }

        [Theory]
        [InlineData(Mobs.LavaSlime, TileType.Ash, true)]
        [InlineData(Mobs.LavaZombie, TileType.Ash, true)]
        [InlineData(Mobs.LavaBat, TileType.Ash, true)]
        [InlineData(Mobs.LavaSlime, TileType.Stone, false)]
        [InlineData(Mobs.LavaZombie, TileType.Stone, false)]
        [InlineData(Mobs.LavaBat, TileType.Stone, false)]
        [InlineData(Mobs.Zombie, TileType.Ash, false)]
        [InlineData(Mobs.CaveBat, TileType.Ash, false)]
        public void OnlyTheMobsOfTheUnderworld_AppearInIt_AlsoInTheLight(Mobs type, TileType ground, bool appears)
        {
            const int GroundRow = 60;
            var reference = Get(type);
            var screen = new Rectangle(80 * 16, 45 * 16, 32 * 16, 20 * 16);
            var persistence = new Rectangle(50 * 16, 25 * 16, 92 * 16, 60 * 16);
            var map = TestHelper.CreateTestMap(6, 4, -2000);
            for (int x = 0; x < map.TilesWide; x++)
                for (int y = GroundRow; y < map.TilesHigh; y++) map.SetTile(map.GetTileAt(x, y), (int)ground);
            byte light = (byte)(appears ? 220 : 20);
            foreach (var chunk in map.Chunks) foreach (var tile in chunk.Tiles) tile.SetColor(light, light, light);
            var mobs = new MobManager(map, null, null, new Random(1));

            Assert.Equal(appears, Enumerable.Range(0, 40).Any(_ => mobs.TryFindSpawnPosition(reference, screen, persistence, out Vector2 _)));
        }

        [Theory]
        [InlineData(Mobs.LavaSlime, true)]
        [InlineData(Mobs.LavaZombie, true)]
        [InlineData(Mobs.LavaBat, true)]
        [InlineData(Mobs.Zombie, false)]
        public void Lava_DoesNothingToItsMobs(Mobs type, bool isImmune)
        {
            var map = CreateMap();
            for (int x = 0; x < map.TilesWide; x++)
                for (int y = GroundY - 4; y < GroundY; y++) PourLava(map, x, y);
            var reference = Get(type);
            var mob = new Mob();
            mob.Load(null, new Vector2(X * Tile, GroundY * Tile - reference.HitboxHeight), reference);

            for (int i = 0; i < 30; i++) mob.Update(Frame, map);

            Assert.Equal(isImmune, mob.Health == mob.MaxHealth);
            Assert.Equal(isImmune, !mob.IsBurning);
            mob.AddEffect(StatusEffect.Burning, 5);
            Assert.Equal(isImmune, !mob.IsBurning);
        }

        [Fact]
        public void LavaSlime_HopsAcrossLava()
        {
            var map = CreateMap(6);
            const int From = 30, To = 70;
            for (int x = From; x < To; x++)
                for (int y = GroundY; y < GroundY + 6; y++)
                {
                    map.SetTileAsAir(map.GetTileAt(x, y));
                    PourLava(map, x, y);
                }
            var reference = Get(Mobs.LavaSlime);
            var target = new Mob();
            target.Load(null, new Vector2((To + 20) * Tile, (GroundY - 2) * Tile), reference);
            var slime = new Mob { Target = target };
            slime.Load(null, new Vector2((From - 3) * Tile, GroundY * Tile - reference.HitboxHeight), reference);

            for (int i = 0; i < 60 * 20 && slime.GetPosition().X < (To + 2) * Tile; i++)
            {
                slime.Update(Frame, map);
                Assert.True(slime.GetRectangle().Bottom <= (GroundY + 1) * Tile + 4, $"sank to {slime.GetPosition()}");
            }

            Assert.True(slime.GetPosition().X >= (To + 2) * Tile, $"only got to {slime.GetPosition()}");
            Assert.Equal(slime.MaxHealth, slime.Health);
        }

        [Fact]
        public void HitsOfItsMobs_CanSetThePlayerOnFire()
        {
            Assert.All(new[] { Mobs.LavaSlime, Mobs.LavaZombie, Mobs.LavaBat }, type =>
            {
                var debuff = Get(type).HitDebuff;
                Assert.Equal(StatusEffect.Burning, debuff.Type);
                Assert.InRange(debuff.Chance, 0.01, 0.99);
            });
        }
        #endregion
    }
}
