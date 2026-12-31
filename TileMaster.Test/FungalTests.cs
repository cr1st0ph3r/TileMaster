using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.WorldGeneration;
using Xunit;

namespace TileMaster.Test
{
    public class FungalTests
    {
        private const int GroundY = 45;
        private const int X = 48;

        private static WorldGenContext Generate(int seed, int widthChunks = 48, int heightChunks = 24)
        {
            int height = heightChunks * Global.ChunkSize;
            return WorldGenerator.Generate(new WorldGenContext(seed, widthChunks * Global.ChunkSize, height, 230, 307), WorldGenerator.CreateDefaultPasses());
        }

        /// <summary>A floor of mud in the open, three tiles thick.</summary>
        private static Map.Map CreateMap(TileType floor = TileType.FungalGrass, int width = 3)
        {
            var map = TestHelper.CreateTestMap(width, 2);
            map.grass.SpreadChance = 1;
            map.grass.TallGrassChance = 0;
            for (int x = 0; x < map.TilesWide; x++)
            {
                Set(map, x, GroundY, floor);
                Set(map, x, GroundY + 1, TileType.Mud);
                Set(map, x, GroundY + 2, TileType.Mud);
            }
            return map;
        }

        private static void Set(Map.Map map, int x, int y, TileType type) => map.SetTile(map.GetTileAt(x, y), (int)type);

        private static TileType Get(Map.Map map, int x, int y) => (TileType)map.GetTileAt(x, y).TileId;

        private static void GrowEverywhere(Map.Map map)
        {
            for (int id = 1; id <= map.Chunks.Length; id++) map.grass.GrowGrass(id);
        }

        [Theory]
        [InlineData(1, 48, 24)]
        [InlineData(4321, 48, 24)]
        [InlineData(73210455, 48, 24)]
        [InlineData(7, 72, 32)]
        public void NewWorlds_HaveFungalCaves_FarBelowTheSurface(int seed, int width, int height)
        {
            var world = Generate(seed, width, height);
            Assert.InRange(world.FungalCaverns.Count, 1, world.Width * world.Height / 400000);

            int grass = 0;
            for (int x = 0; x < world.Width; x++)
                for (int y = 0; y < world.Height; y++)
                {
                    if (world.Tiles[x, y] != (int)TileType.FungalGrass) continue;
                    grass++;
                    Assert.True(y >= world.GroundLevel + 50, $"grass at ({x}, {y})");
                    bool IsOpen(int openX, int openY) => world.Tiles[openX, openY] == (int)TileType.Air && world.Water[openX, openY] == 0;
                    Assert.True(IsOpen(x, y - 1) || IsOpen(x - 1, y) || IsOpen(x + 1, y) || IsOpen(x, y + 1), $"buried or flooded grass at ({x}, {y})");
                }
            Assert.True(grass > 150 * world.FungalCaverns.Count, $"{grass} grass");
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        public void FungalCaves_AreMudInsteadOfStone_AndAreFoundAsTheBiome(int seed)
        {
            var world = Generate(seed);
            var map = TestHelper.CreateTestMap(48, 24, world.GroundLevel);
            int neighbours = 0, stone = 0;
            for (int y = 0; y < world.Height; y++)
                for (int x = 0; x < world.Width; x++)
                {
                    var tile = map.GetTileAt(x, y);
                    tile.TileId = world.Tiles[x, y];
                    tile.IsOccupied = tile.IsSolid = tile.TileId != (int)TileType.Air;
                    if (world.Tiles[x, y] != (int)TileType.FungalGrass) continue;

                    // Only the ends, where the mud gets thin, touch the rock
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            neighbours++;
                            if (world.Tiles[x + dx, y + dy] == (int)TileType.Stone) stone++;
                        }
                }
            Assert.True(stone < neighbours * 0.05, $"{stone} of {neighbours} are stone");

            foreach (var cavern in world.FungalCaverns)
            {
                int FindFloor(int x)
                {
                    int y = cavern.Y;
                    while (world.Tiles[x, y + 1] == (int)TileType.Air) y++;
                    return y;
                }

                // A tunnel can go down from the middle, and its bottom is far from the chamber. There can also be a pond, where no grass grows
                int column = Enumerable.Range(cavern.X - cavern.RadiusX / 2, cavern.RadiusX)
                    .Where(x => FindFloor(x) <= cavern.Y + cavern.RadiusY && world.Water[x, FindFloor(x)] == 0).MinBy(x => Math.Abs(x - cavern.X));
                int floor = FindFloor(column);
                Assert.Equal(Biome.Fungal, BiomeFinder.GetBiome(map, column, floor));
                Assert.Null(BiomeFinder.GetSurfaceBiome(map, column, floor));
            }
        }

        [Theory]
        [InlineData(1, 48, 24)]
        [InlineData(4321, 48, 24)]
        [InlineData(99, 48, 24)]
        [InlineData(7, 72, 32)]
        public void FungalCaves_HaveAHugeChamberInTheMiddle_MostlyOpenAndDry(int seed, int width, int height)
        {
            var world = Generate(seed, width, height);
            Assert.NotEmpty(world.FungalCaverns);
            Assert.All(world.FungalCaverns, chamber =>
            {
                Assert.True(chamber.RadiusX >= 30 && chamber.RadiusY >= 12, $"{chamber}");
                Assert.Contains(chamber, world.Caverns);
                Assert.Equal((int)TileType.Air, world.Tiles[chamber.X, chamber.Y]);

                int open = 0, water = 0, total = 0;
                for (int x = chamber.X - chamber.RadiusX; x <= chamber.X + chamber.RadiusX; x++)
                    for (int y = chamber.Y - chamber.RadiusY; y <= chamber.Y + chamber.RadiusY; y++)
                    {
                        total++;
                        Assert.False(world.Lava[x, y]);
                        if (world.Water[x, y] > 0) water++;
                        else if (world.Tiles[x, y] == (int)TileType.Air) open++;
                    }
                Assert.True(open > total * 0.45, $"{chamber}: {open} of {total} open");
                Assert.True(water < open * 0.2, $"{chamber}: {water} with water");
            });
        }

        [Fact]
        public void MudWithoutFungalGrass_IsNotTheBiome_NorIsAnyOnTheSurface()
        {
            var map = CreateMap();
            map.GroundLevel = GroundY - 60;
            Assert.Equal(Layer.Caverns, map.GetLayer(GroundY - 1));
            Assert.Equal(Biome.Fungal, BiomeFinder.GetBiome(map, X, GroundY - 1));

            map.GroundLevel = GroundY;
            Assert.Null(BiomeFinder.GetBiome(map, X, GroundY - 1));

            var bare = CreateMap(TileType.Mud);
            bare.GroundLevel = GroundY - 60;
            Assert.Null(BiomeFinder.GetBiome(bare, X, GroundY - 1));
        }

        [Theory]
        [InlineData(TileType.FungalGrass, TileType.Mud, Biome.Fungal)]
        [InlineData(TileType.FungalGrass, TileType.Stone, null)]
        [InlineData(TileType.Mud, TileType.Mud, null)]
        public void MudWalls_MakeTheBiome_AlsoWhereThereIsMoreStone_ButNotWithoutFungalGrass(TileType floor, TileType wall, Biome? expected)
        {
            var map = CreateMap(floor);
            map.GroundLevel = GroundY - 60;
            for (int x = 0; x < map.TilesWide; x++)
            {
                for (int y = GroundY + 1; y < GroundY + 10; y++) Set(map, x, y, TileType.Stone);
                for (int y = GroundY - 10; y < GroundY; y++) map.GetBackgroundTileAt(x, y).TileId = (int)wall;
            }
            Assert.Equal(expected, BiomeFinder.GetBiome(map, X, GroundY - 3));
        }

        [Fact]
        public void FungalGrass_SpreadsOverMudOnly_AndGrassOverDirtOnly()
        {
            var map = CreateMap(TileType.Mud);
            Set(map, 10, GroundY, TileType.FungalGrass);
            Set(map, 12, GroundY, TileType.Dirt);
            Set(map, 20, GroundY, TileType.DirtWithGrass);
            Set(map, 21, GroundY, TileType.Dirt);

            for (int i = 0; i < 5; i++) GrowEverywhere(map);

            Assert.Equal(TileType.FungalGrass, Get(map, 6, GroundY));
            Assert.Equal(TileType.FungalGrass, Get(map, 11, GroundY));
            Assert.Equal(TileType.Dirt, Get(map, 12, GroundY));
            Assert.Equal(TileType.DirtWithGrass, Get(map, 21, GroundY));
            Assert.Equal(TileType.Mud, Get(map, 22, GroundY));
            Assert.Equal(TileType.Mud, Get(map, 10, GroundY + 1));
        }

        [Fact]
        public void FungalGrass_GrowsUnderBlocks_AndGrassDoesNot()
        {
            const int CeilingY = 20;
            var map = CreateMap();
            for (int x = 5; x <= 40; x++)
            {
                Set(map, x, CeilingY - 1, TileType.Stone);
                Set(map, x, CeilingY, x < 20 ? TileType.Mud : TileType.Dirt);
            }
            Set(map, 10, CeilingY, TileType.FungalGrass);
            Set(map, 30, CeilingY, TileType.DirtWithGrass);

            for (int i = 0; i < 4; i++) GrowEverywhere(map);
            map.UpdateModifiedTiles();

            Assert.All(Enumerable.Range(6, 9), x => Assert.Equal(TileType.FungalGrass, Get(map, x, CeilingY)));
            Assert.All(Enumerable.Range(26, 9), x => Assert.Equal(TileType.Dirt, Get(map, x, CeilingY)));

            // Drawn on the bottom only
            int key = GrassAutotile.ComputeKey(map, map.GetTileAt(10, CeilingY));
            Assert.Equal(GrassAutotile.EncodeKey(GrassAutotile.QuadrantState.None, GrassAutotile.QuadrantState.None,
                GrassAutotile.QuadrantState.EdgeA, GrassAutotile.QuadrantState.EdgeB), key);
            Assert.Equal(GrassAutotile.GetSourceRectangle(key, TileType.Mud), map.GetTileAt(10, CeilingY).SourceRectangle);

            // Dies like on the other sides when it is covered
            Set(map, 10, CeilingY + 1, TileType.Stone);
            GrowEverywhere(map);
            Assert.Equal(TileType.Mud, Get(map, 10, CeilingY));
        }

        [Fact]
        public void FungalGrass_GrowsItsOwnPlants_AndDiesWhenCovered()
        {
            var map = CreateMap();
            map.grass.TallGrassChance = 1;
            Set(map, 10, GroundY - 1, TileType.Stone);
            for (int i = 0; i < 2; i++) GrowEverywhere(map);

            Assert.Equal(TileType.TallFungalGrass, Get(map, 20, GroundY - 1));
            Assert.Equal(TileType.Mud, Get(map, 10, GroundY));

            Set(map, 20, GroundY, TileType.DirtWithGrass);
            map.grass.TallGrassChance = 0;
            GrowEverywhere(map);
            Assert.Equal(TileType.Air, Get(map, 20, GroundY - 1));
        }

        [Fact]
        public void MiningFungalGrass_ScrapesItOff_AndThenGivesMud()
        {
            var map = CreateMap();
            var tile = map.GetTileAt(X, GroundY);
            Assert.True(Map.Map.SetSlope(tile, 1));
            Assert.Empty(map.PerformActionOnTile(tile.ChunkId, tile.GlobalId, ToolAction.MineBlock));
            Assert.Equal((int)TileType.Mud, tile.TileId);
            Assert.True(tile.IsSlope);
            Assert.Equal("Mud", Assert.Single(map.PerformActionOnTile(tile.ChunkId, tile.GlobalId, ToolAction.MineBlock)).Name);
        }

        [Fact]
        public void FungalGrass_ShinesGreen_AndMudDoesNot()
        {
            Color LightAbove(TileType floor)
            {
                var map = CreateMap(TileType.Mud);
                foreach (var chunk in map.Chunks) foreach (var wall in chunk.BackgroundTiles) wall.TileId = (int)TileType.Mud;
                for (int x = 0; x < map.TilesWide; x++) for (int y = 0; y < 6; y++) Set(map, x, y, TileType.Stone);
                Set(map, X, GroundY, floor);
                map.tileShadeMgr.ComputeLighting(new Rectangle(0, 0, map.TilesWide, map.TilesHigh), Layer.Caverns, 0, Color.White);
                return map.GetTileAt(X, GroundY - 2).GetLight();
            }

            var green = LightAbove(TileType.FungalGrass);
            Assert.True(green.G > 100 && green.G > green.R + 40 && green.G > green.B + 40, green.ToString());
            Assert.Equal(0, LightAbove(TileType.Mud).G);
        }

        [Fact]
        public void FungalGrass_HasItsOwnTexture()
        {
            var map = CreateMap();
            var grass = map.GetTileAt(X, GroundY);
            map.UpdateModifiedTiles();
            var fungal = grass.SourceRectangle;
            Assert.Equal(GrassAutotile.GetSourceRectangle(GrassAutotile.ComputeKey(map, grass), TileType.Mud), fungal);

            for (int x = X - 1; x <= X + 1; x++) Set(map, x, GroundY, TileType.DirtWithGrass);
            map.UpdateModifiedTiles();
            Assert.NotEqual(fungal, grass.SourceRectangle);

            Assert.Contains(map.GetTileAt(X, GroundY + 1).SourceRectangle!.Value, Global.AtlasMap["Mud1"].AlternativeRectangles);
        }

        [Fact]
        public void FungalTrees_StandOnMud_AndComeDownWhole_GivingFungus()
        {
            var map = CreateMap();
            for (int seed = 0; seed < 100; seed++)
            {
                Assert.True(FeatureGenerator.PlantTree(map, X, GroundY - 1, new Random(seed), TreeSpecies.Fungal));
                var foot = map.GetTileAt(X, GroundY - 1);
                Assert.Equal((int)TileType.FungalTrunk, foot.TileId);

                var drops = map.PerformActionOnTile(foot.ChunkId, foot.GlobalId, ToolAction.MineBlock);
                drops.AddRange(map.UpdateModifiedTiles().Select(f => f.Item));

                Assert.True(drops.Count > 3);
                Assert.All(drops, item => Assert.Equal(Items.Fungus, (Items)item.Id));
                Assert.DoesNotContain(map.Chunks.SelectMany(c => c.Tiles), t => TreeSpecies.IsTrunk(t.TileId) || TreeSpecies.IsLeaf(t.TileId));
            }
        }

        [Fact]
        public void FungusLamp_IsMadeAtTheCraftingTable()
        {
            TestHelper.Initialize();
            var player = new Entity.Player();
            var crafting = new CraftingManager();
            player.AddItem(Global.ReferenceItems[(int)Items.Fungus], 5);
            player.AddItem(Global.ReferenceItems[(int)Items.Wood], 2);
            Assert.DoesNotContain(crafting.GetAvailableRecipes(player), r => r.Name == "Fungus Lamp");

            Assert.True(crafting.Craft(player, Assert.Single(crafting.GetAvailableRecipes(player, "Crafting Table"), r => r.Name == "Fungus Lamp")));
            Assert.Equal(1, crafting.GetTotalItemQuantity(player, (int)Items.FungusLamp));
            Assert.Equal(0, crafting.GetTotalItemQuantity(player, (int)Items.Fungus));
        }

        [Fact]
        public void FungusLamp_GivesSteadyGreenLight_AndIsGivenBackWhenMined()
        {
            var map = CreateMap(TileType.Mud);
            var tile = map.GetTileAt(X, GroundY - 1);
            Assert.True(map.PlaceItem(tile.ChunkId, tile.GlobalId, Global.ReferenceItems[(int)Items.FungusLamp]));
            foreach (double seconds in new[] { 0, 0.1, 0.3 })
            {
                map.tileShadeMgr.ComputeLighting(new Rectangle(0, 0, map.TilesWide, map.TilesHigh), Layer.Caverns, seconds, Color.Black);
                Assert.Equal(Color.LightGreen, tile.GetLight());
            }

            Assert.Equal("Fungus Lamp", Assert.Single(map.PerformActionOnTile(tile.ChunkId, tile.GlobalId, ToolAction.MineBlock)).Name);
        }

        [Fact]
        public void FungalTrees_DoNotGrowOnDirt_NorOtherTreesOnMud()
        {
            Assert.False(FeatureGenerator.PlantTree(CreateMap(TileType.DirtWithGrass), X, GroundY - 1, new Random(1), TreeSpecies.Fungal));
            Assert.False(FeatureGenerator.PlantTree(CreateMap(), X, GroundY - 1, new Random(1)));
        }

        private static bool UseFungus(Map.Map map, int x, int y)
        {
            var tile = map.GetTileAt(x, y);
            return map.PlaceTile(tile.ChunkId, tile.GlobalId, Global.ReferenceItems[(int)Items.Fungus].TileId);
        }

        [Theory]
        [InlineData(GroundY)]
        [InlineData(GroundY - 1)]
        public void Fungus_PlantedOnFungalGrass_GrowsIntoAFungalTree(int y)
        {
            var map = CreateMap();
            Set(map, X, GroundY - 1, TileType.TallFungalGrass); // doesn't get in the way
            Assert.True(UseFungus(map, X, y));
            Assert.Equal(TileType.FungalSapling, Get(map, X, GroundY - 1));
            Assert.False(UseFungus(map, X, y));

            map.saplings.Update(SaplingManager.MinGrowTime - 1);
            Assert.Equal(TileType.FungalSapling, Get(map, X, GroundY - 1));
            map.saplings.Update(SaplingManager.MaxGrowTime);

            Assert.Equal(TileType.FungalTrunk, Get(map, X, GroundY - 1));
            Assert.Contains(map.Chunks.SelectMany(c => c.Tiles), t => t.TileId == (int)TileType.FungalCap);
            Assert.Empty(map.saplings.TimeLeft);
        }

        [Theory]
        [InlineData(TileType.Mud)]
        [InlineData(TileType.DirtWithGrass)]
        [InlineData(TileType.Stone)]
        [InlineData(TileType.Sand)]
        public void Fungus_IsNotPlantedAnywhereElse_NorSeedsOnFungalGrass(TileType floor)
        {
            Assert.False(UseFungus(CreateMap(floor), X, GroundY - 1));

            var map = CreateMap();
            var tile = map.GetTileAt(X, GroundY - 1);
            foreach (var seed in new[] { Items.TreeSeed, Items.YellowIpeSeed })
                Assert.False(map.PlaceTile(tile.ChunkId, tile.GlobalId, Global.ReferenceItems[(int)seed].TileId));
        }

        [Fact]
        public void PlantedFungus_IsGivenBack_AlsoWhenItsGroundIsMined()
        {
            var map = CreateMap();
            Assert.True(UseFungus(map, X, GroundY));
            var sapling = map.GetTileAt(X, GroundY - 1);
            Assert.Equal("Fungus", Assert.Single(map.PerformActionOnTile(sapling.ChunkId, sapling.GlobalId, ToolAction.MineBlock)).Name);
            Assert.Empty(map.saplings.TimeLeft);

            Assert.True(UseFungus(map, X, GroundY));
            var ground = map.GetTileAt(X, GroundY);
            map.PerformActionOnTile(ground.ChunkId, ground.GlobalId, ToolAction.MineBlock); // scrapes the grass off
            Assert.Equal("Mud", Assert.Single(map.PerformActionOnTile(ground.ChunkId, ground.GlobalId, ToolAction.MineBlock)).Name);
            Assert.Equal("Fungus", Assert.Single(map.UpdateModifiedTiles()).Item.Name);
        }

        [Fact]
        public void PlantFungalTrees_LeavesTheirCapsWhole_UnderALowCeiling()
        {
            var map = CreateMap(width: 12);
            for (int x = 0; x < map.TilesWide; x++) Set(map, x, GroundY - 9, TileType.Mud);

            int planted = WorldDecorator.PlantFungalTrees(map, new Random(3));

            Assert.True(planted > 10, $"{planted} trees");
            for (int x = 0; x < map.TilesWide; x++)
            {
                if (Get(map, x, GroundY - 1) != TileType.FungalTrunk) continue;
                int top = GroundY - 1;
                while (Get(map, x, top) == TileType.FungalTrunk) top--;
                Assert.Equal(TileType.FungalCap, Get(map, x, top));
            }
        }

        [Theory]
        [InlineData(Mobs.FungalZombie)]
        [InlineData(Mobs.FungalSlime)]
        [InlineData(Mobs.FungalBat)]
        [InlineData(Mobs.FungalBrute)]
        public void FungalMobs_OnlyAppearInTheirBiome_AlsoInTheLightOfTheGrass_AndLeaveFungus(Mobs id)
        {
            const int GroundRow = 60;
            TestHelper.Initialize();
            var mob = DataLoader.LoadMobs(Global.ReferenceItems)[(int)id];
            var screen = new Rectangle(80 * 16, 45 * 16, 32 * 16, 20 * 16);
            var persistence = new Rectangle(50 * 16, 25 * 16, 92 * 16, 60 * 16);

            bool CanAppear(TileType floor, int groundLevel)
            {
                var map = TestHelper.CreateTestMap(6, 4, groundLevel);
                for (int x = 0; x < map.TilesWide; x++)
                    for (int y = GroundRow; y < map.TilesHigh; y++) Set(map, x, y, y == GroundRow ? floor : TileType.Mud);
                foreach (var chunk in map.Chunks) foreach (var tile in chunk.Tiles) tile.SetColor(82, 153, 82);
                var mobs = new MobManager(map, null, null, new Random(1));
                return Enumerable.Range(0, 20).Any(_ => mobs.TryFindSpawnPosition(mob, screen, persistence, out Vector2 _));
            }

            Assert.True(CanAppear(TileType.FungalGrass, GroundRow - 60));
            Assert.False(CanAppear(TileType.Mud, GroundRow - 60));
            Assert.False(CanAppear(TileType.FungalGrass, GroundRow));
            Assert.Contains(mob.Drops, d => d.ItemId == (int)Items.Fungus);
        }
    }
}
