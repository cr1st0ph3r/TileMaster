using System.Linq;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.WorldGeneration;
using TileMaster.WorldGeneration.Passes;
using Xunit;

namespace TileMaster.Test
{
    public class MossTests
    {
        private readonly Map.Map map = TestHelper.CreateTestMap();

        public MossTests() => map.moss.SpreadChance = 1.0;

        private void Set(int x, int y, TileType type) => map.SetTile(map.GetTileAt(x, y), (int)type);

        private void Fill(int fromX, int fromY, int toX, int toY, TileType type)
        {
            for (int x = fromX; x <= toX; x++)
                for (int y = fromY; y <= toY; y++) Set(x, y, type);
        }

        private TileType Get(int x, int y) => (TileType)map.GetTileAt(x, y).TileId;

        private void Grow(int ticks)
        {
            for (int i = 0; i < ticks; i++)
                for (int chunk = 1; chunk <= map.Chunks.Length; chunk++) map.moss.GrowMoss(chunk);
        }

        [Fact]
        public void Moss_CoversFloorWallsAndCeilingOfACave_ButNotTheStoneBehind()
        {
            Fill(3, 3, 16, 16, TileType.Stone);
            Fill(7, 7, 11, 11, TileType.Air);
            Set(9, 12, TileType.BlueMoss);

            Grow(30);

            for (int x = 4; x <= 15; x++)
            {
                for (int y = 4; y <= 15; y++)
                {
                    bool cave = x is >= 7 and <= 11 && y is >= 7 and <= 11;
                    bool around = x is >= 6 and <= 12 && y is >= 6 and <= 12;
                    Assert.Equal(cave ? TileType.Air : around ? TileType.BlueMoss : TileType.Stone, Get(x, y));
                }
            }
        }

        [Fact]
        public void Moss_SpreadsToSlopes_WhichStaySlopes_AlsoWhenScraped()
        {
            Fill(5, 5, 8, 5, TileType.Stone);
            Set(5, 5, TileType.RedMoss);
            var slope = map.GetTileAt(6, 5);
            map.HammerTile(slope);
            map.HammerTile(slope);
            map.water.SetWater(slope, 3);
            int water = slope.Water;

            Grow(1);
            Assert.Equal(TileType.RedMoss, Get(6, 5));
            Assert.True(slope.IsSlope);
            Assert.Equal((1, water), (slope.SlopeRotation, slope.Water));

            map.PerformActionOnTile(slope.ChunkId, slope.GlobalId, ToolAction.MineBlock);
            Assert.Equal(TileType.Stone, Get(6, 5));
            Assert.True(slope.IsSlope);
            Assert.Equal((1, water), (slope.SlopeRotation, slope.Water));
        }

        [Fact]
        public void Hammer_GivesMossItsOwnSlopes_InEveryColor_AndBack()
        {
            var textures = new HashSet<Microsoft.Xna.Framework.Rectangle>();
            foreach (var type in MossManager.Types)
            {
                Set(5, 5, type);
                var tile = map.GetTileAt(5, 5);
                map.UpdateModifiedTiles();
                var full = tile.SourceRectangle;
                for (int rotation = 0; rotation < 4; rotation++)
                {
                    map.HammerTile(tile);
                    map.UpdateModifiedTiles();
                    Assert.True(tile.IsSlope);
                    Assert.Equal((type, rotation), (Get(5, 5), tile.SlopeRotation));
                    Assert.Equal(MossAutotile.TextureName, tile.TextureName);
                    Assert.True(textures.Add(tile.SourceRectangle!.Value));
                }
                map.HammerTile(tile);
                map.UpdateModifiedTiles();
                Assert.False(tile.IsSlope);
                Assert.Equal(full, tile.SourceRectangle);
            }
        }

        [Fact]
        public void Coat_CoversTheSideNextToTheOpenHalfOfASlope()
        {
            Fill(4, 4, 7, 6, TileType.Stone);
            Set(5, 5, TileType.RedMoss);
            Assert.Equal(0, MossAutotile.ComputeKey(map, 5, 5));

            map.HammerTile(map.GetTileAt(6, 5)); // / is open to the left
            Assert.Equal(2, MossAutotile.ComputeKey(map, 5, 5));

            map.HammerTile(map.GetTileAt(6, 5)); // \ is full there
            Assert.Equal(0, MossAutotile.ComputeKey(map, 5, 5));

            map.HammerTile(map.GetTileAt(6, 6)); // its open corner touches the block
            Assert.Equal(32, MossAutotile.ComputeKey(map, 5, 5));
        }

        /// <summary>Common graphics cards take textures of up to 16384 pixels, and old ones of 8192.</summary>
        [Fact]
        public void ComposedAtlas_FitsInATexture()
        {
            int sourceHeight = Global.AtlasMap.Values.Max(t => t.Rectangle.Bottom);
            GrassAutotile.ComposeFullAtlas(new Microsoft.Xna.Framework.Color[96 * sourceHeight], 96, sourceHeight, out _, out int height);
            Assert.InRange(height, sourceHeight, 8192);
        }

        [Fact]
        public void Moss_SpreadsInTheDark()
        {
            Fill(5, 5, 8, 5, TileType.Stone);
            Set(5, 5, TileType.RedMoss);
            for (int x = 0; x < 15; x++)
                for (int y = 0; y < 15; y++) map.GetTileAt(x, y).SetColor(0, 0, 0);

            Grow(1);

            Assert.Equal(TileType.RedMoss, Get(6, 5));
            Assert.Equal(TileType.Stone, Get(7, 5)); // one tile per tick
        }

        [Theory]
        [InlineData(TileType.Dirt)]
        [InlineData(TileType.DirtWithGrass)]
        [InlineData(TileType.Granite)]
        [InlineData(TileType.StoneBrick)]
        [InlineData(TileType.IronOre)]
        [InlineData(TileType.GreenMoss)]
        public void Moss_OnlyReplacesStone(TileType other)
        {
            Set(5, 5, TileType.RedMoss);
            Set(6, 5, other);

            Grow(5);

            Assert.Equal(other, Get(6, 5));
        }

        [Fact]
        public void Moss_DoesNotCrossAWall_UntilItIsOpened()
        {
            // a room on each side of a wall two blocks thick
            Fill(2, 2, 20, 12, TileType.Stone);
            Fill(5, 5, 9, 9, TileType.Air);
            Fill(12, 5, 16, 9, TileType.Air);
            Set(5, 10, TileType.LavaMoss);

            Grow(40);
            Assert.Equal(TileType.LavaMoss, Get(10, 7));
            Assert.Equal(TileType.Stone, Get(11, 7));
            Assert.Equal(TileType.Stone, Get(17, 7));

            Fill(10, 7, 11, 7, TileType.Air);
            Grow(40);
            Assert.Equal(TileType.LavaMoss, Get(17, 7));
        }

        [Fact]
        public void Moss_SpreadsToTheNextChunk()
        {
            int border = Global.ChunkSize;
            Set(border - 1, 5, TileType.TealMoss);
            Set(border, 5, TileType.Stone);

            map.moss.GrowMoss(1);

            Assert.Equal(TileType.TealMoss, Get(border, 5));
        }

        [Fact]
        public void BuriedMoss_TurnsBackToStone()
        {
            Fill(4, 4, 6, 6, TileType.Stone);
            Set(5, 5, TileType.PurpleMoss);

            Grow(1);

            Assert.Equal(TileType.Stone, Get(5, 5));
        }

        [Fact]
        public void BuriedMoss_NextToAChunkThatIsNotLoaded_Stays()
        {
            int x = Global.ChunkSize - 1;
            Fill(x - 1, 4, x, 6, TileType.Stone);
            Set(x, 5, TileType.PurpleMoss);
            map.Chunks[1] = null;

            map.moss.GrowMoss(1);

            Assert.Equal(TileType.PurpleMoss, Get(x, 5));
        }

        [Fact]
        public void MiningMoss_LeavesStone_AndMiningAgainGivesTheStone()
        {
            foreach (var type in MossManager.Types)
            {
                Set(5, 5, type);
                var tile = map.GetTileAt(5, 5);
                var pickaxe = new Entity.Item { ToolPower = 1000 };

                Assert.Empty(map.PerformActionOnTile(tile.ChunkId, tile.GlobalId, ToolAction.MineBlock, pickaxe));
                Assert.Equal(TileType.Stone, Get(5, 5));

                var item = Assert.Single(map.PerformActionOnTile(tile.ChunkId, tile.GlobalId, ToolAction.MineBlock, pickaxe));
                Assert.Equal("Stone", item.Name);
                Assert.Equal(TileType.Air, Get(5, 5));
            }
        }

        [Fact]
        public void EveryMoss_IsASolidBlockWithItsOwnId()
        {
            foreach (var type in MossManager.Types)
            {
                var reference = Global.ReferenceTiles[(int)type];
                Assert.Equal(type.ToString(), reference.Name);
                Assert.Equal((int)type, reference.TileId);
                Assert.True(reference.IsSolid);
            }
        }

        [Fact]
        public void Texture_FollowsTheOpenSides_AndGoesBackToStoneWhenScraped()
        {
            Fill(4, 5, 6, 7, TileType.Stone);
            Set(5, 5, TileType.RedMoss);
            Set(5, 6, TileType.RedMoss);
            map.UpdateModifiedTiles();

            Assert.Equal(1, MossAutotile.ComputeKey(map, 5, 5)); // only the top
            Assert.Equal(0, MossAutotile.ComputeKey(map, 5, 6));
            Assert.Equal(MossAutotile.TextureName, map.GetTileAt(5, 5).TextureName);

            Set(4, 5, TileType.Air);
            Assert.Equal(1 | 8, MossAutotile.ComputeKey(map, 5, 5)); // top and left; the corner between them is part of both
            Assert.Equal(128, MossAutotile.ComputeKey(map, 5, 6));   // only the corner

            Set(5, 5, TileType.Stone);
            map.UpdateModifiedTiles();
            Assert.Contains(map.GetTileAt(5, 5).SourceRectangle!.Value, Global.AtlasMap["Stone1"].AlternativeRectangles);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        public void Worlds_HaveMossOfEveryColor_OnlyInSealedPockets(int seed)
        {
            TestHelper.Initialize();
            var world = WorldGenerator.Generate(
                new WorldGenContext(seed, 48 * Global.ChunkSize, 24 * Global.ChunkSize, Global.GroundLevel, Global.RockLevel),
                WorldGenerator.CreateDefaultPasses());
            Assert.InRange(world.MossPockets.Count, 20, 100);

            // every open tile that can be reached from a pocket, also through corners
            var inside = new HashSet<(int X, int Y)>(world.MossPockets);
            var queue = new Queue<(int X, int Y)>(world.MossPockets);
            while (queue.Count > 0)
            {
                var (x, y) = queue.Dequeue();
                Assert.Equal((int)TileType.Air, world.Tiles[x, y]);
                Assert.Equal(0, world.Water[x, y]);
                for (int nx = x - 1; nx <= x + 1; nx++)
                    for (int ny = y - 1; ny <= y + 1; ny++)
                        if (world.Tiles[nx, ny] == (int)TileType.Air && inside.Add((nx, ny))) queue.Enqueue((nx, ny));
            }

            var found = new HashSet<TileType>();
            for (int x = 0; x < world.Width; x++)
            {
                for (int y = 0; y < world.Height; y++)
                {
                    if (world.Tiles[x, y] == (int)TileType.Air && !inside.Contains((x, y)))
                    {
                        // the caves: their surroundings have no moss, up to the thickness of the seal
                        for (int nx = Math.Max(x - 3, 0); nx <= Math.Min(x + 3, world.Width - 1); nx++)
                            for (int ny = Math.Max(y - 3, 0); ny <= Math.Min(y + 3, world.Height - 1); ny++)
                                if (MossManager.IsMoss(world.Tiles[nx, ny])) Assert.Fail($"moss at {nx},{ny} is close to a cave");
                    }
                    else if (MossManager.IsMoss(world.Tiles[x, y])) found.Add((TileType)world.Tiles[x, y]);
                }
            }
            Assert.Equal(MossManager.Types.Length, found.Count);
        }
    }
}
