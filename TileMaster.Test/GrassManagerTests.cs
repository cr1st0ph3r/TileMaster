using Xunit;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Map;
using Q = TileMaster.Map.GrassAutotile.QuadrantState;

namespace TileMaster.Test
{
    public class GrassManagerTests
    {
        private static Map.Map CreateMap()
        {
            var map = TestHelper.CreateTestMap();
            map.grass.SpreadChance = 1.0;
            map.grass.TallGrassChance = 0.0;
            return map;
        }

        private static void Set(Map.Map map, int x, int y, TileType type)
        {
            var tile = map.GetTileAt(x, y);
            map.SetTile(tile.ChunkId, tile.GlobalId, (int)type);
        }

        private static int Tile(Map.Map map, int x, int y) => map.GetTileAt(x, y).TileId;

        [Fact]
        public void GrowGrass_DirtNextToGrass_SpreadsGrass()
        {
            var map = CreateMap();
            Set(map, 5, 5, TileType.DirtWithGrass);
            Set(map, 6, 5, TileType.Dirt);

            map.grass.GrowGrass(1);

            Assert.Equal((int)TileType.DirtWithGrass, Tile(map, 6, 5));
        }

        [Fact]
        public void UpdatePlants_GrowsEachChunkOncePerInterval_OneAtATime()
        {
            var map = CreateMap(); // 2 x 2 chunks
            const int Steps = 60 * (int)GrowthManager.Interval;
            var corners = new[] { (X: 5, Y: 5), (X: 37, Y: 5), (X: 5, Y: 37), (X: 37, Y: 37) };
            foreach (var (x, y) in corners)
            {
                Set(map, x, y, TileType.DirtWithGrass);
                for (int i = 1; i <= 5; i++) Set(map, x + i, y, TileType.Dirt);
            }
            int CountGrass() => corners.Sum(c => Enumerable.Range(0, 6).Count(i => Tile(map, c.X + i, c.Y) == (int)TileType.DirtWithGrass));

            int before = CountGrass();
            for (int step = 0; step < Steps + 1; step++)
            {
                map.UpdatePlants(1.0 / 60);
                int after = CountGrass();
                Assert.InRange(after - before, 0, 1);
                before = after;
            }

            // Spread by one tile in each chunk, and not twice in any
            Assert.All(corners, c => Assert.Equal((int)TileType.DirtWithGrass, Tile(map, c.X + 1, c.Y)));
            Assert.All(corners, c => Assert.Equal((int)TileType.Dirt, Tile(map, c.X + 2, c.Y)));
        }

        [Fact]
        public void GrowGrass_DirtOneStepDown_SpreadsDiagonally()
        {
            var map = CreateMap();
            Set(map, 5, 5, TileType.DirtWithGrass);
            Set(map, 6, 6, TileType.Dirt); // one step down, touching grass only through the corner

            map.grass.GrowGrass(1);

            Assert.Equal((int)TileType.DirtWithGrass, Tile(map, 6, 6));
        }

        [Fact]
        public void GrowGrass_SpreadsDownExposedWall()
        {
            // a column of dirt with air on both sides, topped by grass: like the side of a pit
            var map = CreateMap();
            Set(map, 5, 5, TileType.DirtWithGrass);
            for (int y = 6; y <= 9; y++) Set(map, 5, y, TileType.Dirt);

            for (int i = 0; i < 4; i++) map.grass.GrowGrass(1);

            for (int y = 6; y <= 9; y++)
                Assert.Equal((int)TileType.DirtWithGrass, Tile(map, 5, y));
        }

        // ground row 8 (grass from x=2 to 4, dirt under the column), and a dirt column at x=5 on top of it
        private static void BuildColumn(Map.Map map, int topY)
        {
            for (int x = 2; x <= 4; x++) Set(map, x, 8, TileType.DirtWithGrass);
            for (int x = 2; x <= 6; x++) Set(map, x, 9, TileType.Dirt);
            for (int y = topY; y <= 8; y++) Set(map, 5, y, TileType.Dirt);
        }

        [Fact]
        public void GrowGrass_ClimbsAnyWallHeight()
        {
            var map = CreateMap();
            BuildColumn(map, 2); // 6 tiles above the grass

            for (int i = 0; i < 10; i++) map.grass.GrowGrass(1);

            for (int y = 2; y <= 8; y++)
                Assert.Equal((int)TileType.DirtWithGrass, Tile(map, 5, y));
        }

        [Fact]
        public void GrowGrass_CeilingStaysDirt()
        {
            // row 5: grass roof; row 6: dirt with air only below the middle tile
            var map = CreateMap();
            for (int x = 3; x <= 7; x++) Set(map, x, 5, TileType.DirtWithGrass);
            for (int x = 3; x <= 7; x++) Set(map, x, 6, TileType.Dirt);

            for (int i = 0; i < 10; i++) map.grass.GrowGrass(1);

            Assert.Equal((int)TileType.Dirt, Tile(map, 5, 6));
            Assert.Equal((int)TileType.DirtWithGrass, Tile(map, 3, 6)); // the ends touch air on a side
        }

        [Fact]
        public void GrowGrass_DoesNotTravelThroughStone()
        {
            var map = CreateMap();
            BuildColumn(map, 6);
            Set(map, 5, 7, TileType.Stone);
            Set(map, 5, 8, TileType.Stone);

            for (int i = 0; i < 10; i++) map.grass.GrowGrass(1);

            Assert.Equal((int)TileType.Dirt, Tile(map, 5, 6));
        }

        [Fact]
        public void GrowGrass_SpreadsOneTilePerTick()
        {
            var map = CreateMap();
            Set(map, 5, 5, TileType.DirtWithGrass);
            Set(map, 6, 5, TileType.Dirt);
            Set(map, 7, 5, TileType.Dirt);

            map.grass.GrowGrass(1);

            Assert.Equal((int)TileType.DirtWithGrass, Tile(map, 6, 5));
            Assert.Equal((int)TileType.Dirt, Tile(map, 7, 5));
        }

        [Fact]
        public void GrowGrass_GrassCoveredOnTopAndSides_TurnsBackToDirt()
        {
            var map = CreateMap();
            Set(map, 5, 5, TileType.DirtWithGrass);
            Set(map, 5, 4, TileType.Stone);
            Set(map, 4, 5, TileType.Stone);
            Set(map, 6, 5, TileType.Stone);

            map.grass.GrowGrass(1);

            Assert.Equal((int)TileType.Dirt, Tile(map, 5, 5));
        }

        [Fact]
        public void GrowGrass_GrassCoveredOnTopOnly_StaysGrass()
        {
            var map = CreateMap();
            Set(map, 5, 5, TileType.DirtWithGrass);
            Set(map, 5, 4, TileType.Stone);

            map.grass.GrowGrass(1);

            Assert.Equal((int)TileType.DirtWithGrass, Tile(map, 5, 5));
        }

        [Fact]
        public void GrowGrass_TallGrassAbove_KeepsGrass()
        {
            var map = CreateMap();
            Set(map, 5, 5, TileType.DirtWithGrass);
            Set(map, 5, 4, TileType.TallGrass);

            map.grass.GrowGrass(1);

            Assert.Equal((int)TileType.DirtWithGrass, Tile(map, 5, 5));
        }

        [Fact]
        public void GrowTallGrass_AirAboveGrass_GrowsTallGrass()
        {
            var map = CreateMap();
            map.grass.TallGrassChance = 1.0;
            Set(map, 10, 10, TileType.DirtWithGrass);

            map.grass.GrowGrass(1);

            Assert.Equal((int)TileType.TallGrass, Tile(map, 10, 9));
        }

        [Fact]
        public void TallGrass_EveryVariantCanAppear()
        {
            TestHelper.Initialize();
            var variants = Global.AtlasMap
                .Where(x => x.Key.StartsWith("TallGrass") && char.IsDigit(x.Key[^1]))
                .Select(x => x.Value.Rectangle)
                .ToList();

            Assert.Equal(9, variants.Distinct().Count());
            Assert.Equal(variants.ToHashSet(), Global.AtlasMap["TallGrass1"].AlternativeRectangles.ToHashSet());
        }

        [Fact]
        public void RemoveGrass_TallGrassAbove_RemovesTallGrass()
        {
            var map = CreateMap();
            Set(map, 5, 5, TileType.DirtWithGrass);
            Set(map, 5, 4, TileType.TallGrass);

            Set(map, 5, 5, TileType.Air);
            map.grass.GrowGrass(1);

            Assert.Equal((int)TileType.Air, Tile(map, 5, 4));
        }

        [Theory]
        [InlineData(TileType.DirtWithGrass, TileType.TallGrass)]
        [InlineData(TileType.FungalGrass, TileType.TallFungalGrass)]
        public void HammerGrass_TallGrassAbove_RemovesTallGrassAtOnce(TileType grass, TileType tallGrass)
        {
            var map = CreateMap();
            Set(map, 5, 5, grass);
            Set(map, 5, 4, tallGrass);
            Set(map, 6, 5, grass);
            Set(map, 6, 4, tallGrass);

            map.HammerTile(map.GetTileAt(5, 5));

            Assert.True(map.GetTileAt(5, 5).IsSlope);
            Assert.Equal((int)grass, Tile(map, 5, 5));
            Assert.Equal((int)TileType.Air, Tile(map, 5, 4));
            Assert.Equal((int)tallGrass, Tile(map, 6, 4)); // over the full block next to it
        }

        [Theory]
        [InlineData(TileType.DirtWithGrass, TileType.TallGrass)]
        [InlineData(TileType.FungalGrass, TileType.TallFungalGrass)]
        public void GrowGrass_TallGrassOverSlope_IsRemoved(TileType grass, TileType tallGrass)
        {
            // like in worlds saved before the hammer removed it
            var map = CreateMap();
            Set(map, 5, 5, grass);
            Assert.True(Map.Map.SetSlope(map.GetTileAt(5, 5), 0));
            Set(map, 5, 4, tallGrass);

            map.grass.GrowGrass(1);

            Assert.Equal((int)TileType.Air, Tile(map, 5, 4));
        }

        [Fact]
        public void GrowGrass_NearLava_KillsGrassAndTallGrass()
        {
            // a row of grass with tall grass on it, and lava in a hole at x=10
            var map = CreateMap();
            for (int x = 3; x <= 17; x++)
            {
                if (x == 10) continue;
                Set(map, x, 10, TileType.DirtWithGrass);
                Set(map, x, 9, TileType.TallGrass);
            }
            Set(map, 10, 10, TileType.Lava);
            map.grass.TallGrassChance = 1.0;

            // More than one tick, as it must not grow back either
            for (int i = 0; i < 3; i++)
            {
                map.grass.GrowGrass(1);

                for (int x = 3; x <= 17; x++)
                {
                    if (x == 10) continue;
                    bool dies = Math.Abs(x - 10) <= GrassManager.LavaRange;
                    Assert.Equal((int)(dies ? TileType.Dirt : TileType.DirtWithGrass), Tile(map, x, 10));
                    Assert.Equal((int)(dies ? TileType.Air : TileType.TallGrass), Tile(map, x, 9));
                }
            }
        }

        [Fact]
        public void GrowGrass_TallGrassNearLava_DiesOnLivingGrass()
        {
            var map = CreateMap();
            map.grass.TallGrassChance = 1.0;
            Set(map, 5, 10, TileType.DirtWithGrass);
            Set(map, 5, 9, TileType.TallGrass);
            Set(map, 5, 9 - GrassManager.LavaRange, TileType.Lava); // the block is one tile further away

            map.grass.GrowGrass(1);

            Assert.Equal((int)TileType.DirtWithGrass, Tile(map, 5, 10));
            Assert.Equal((int)TileType.Air, Tile(map, 5, 9));
        }

        [Fact]
        public void GrowGrass_AfterLavaIsGone_GrowsBack()
        {
            var map = CreateMap();
            Set(map, 5, 10, TileType.DirtWithGrass);
            Set(map, 6, 10, TileType.Dirt);
            map.water.SetWater(map.GetTileAt(8, 10), WaterManager.Full, lava: true);

            map.grass.GrowGrass(1);
            Assert.Equal((int)TileType.Dirt, Tile(map, 6, 10));

            map.water.SetWater(map.GetTileAt(8, 10), 0);
            map.grass.GrowGrass(1);
            Assert.Equal((int)TileType.DirtWithGrass, Tile(map, 6, 10));
        }
    }

    public class GrassAutotileTests
    {
        private static Map.Map CreateMap() => TestHelper.CreateTestMap();

        private static void Set(Map.Map map, int x, int y, TileType type)
        {
            var tile = map.GetTileAt(x, y);
            map.SetTile(tile.ChunkId, tile.GlobalId, (int)type);
        }

        private static Q[] Quadrants(Map.Map map, int x, int y)
        {
            int key = GrassAutotile.ComputeKey(map, map.GetTileAt(x, y));
            return new[]
            {
                GrassAutotile.DecodeQuadrant(key, 0), GrassAutotile.DecodeQuadrant(key, 1),
                GrassAutotile.DecodeQuadrant(key, 2), GrassAutotile.DecodeQuadrant(key, 3)
            };
        }

        private static void FillRow(Map.Map map, int y, int fromX, int toX, TileType type)
        {
            for (int x = fromX; x <= toX; x++) Set(map, x, y, type);
        }

        [Fact]
        public void FlatSurface_HasTopEdgeOnly()
        {
            var map = CreateMap();
            FillRow(map, 5, 3, 7, TileType.DirtWithGrass);
            FillRow(map, 6, 3, 7, TileType.Dirt);

            // quadrant 0: side A is the top; quadrant 1: side B is the top
            Assert.Equal(new[] { Q.EdgeA, Q.EdgeB, Q.None, Q.None }, Quadrants(map, 5, 5));
        }

        [Fact]
        public void LoneBlock_HasTopAndSidesButNoBottom()
        {
            var map = CreateMap();
            Set(map, 5, 5, TileType.DirtWithGrass);

            // quadrant 2: side B is the right; quadrant 3: side A is the left
            Assert.Equal(new[] { Q.OuterCorner, Q.OuterCorner, Q.EdgeB, Q.EdgeA }, Quadrants(map, 5, 5));
        }

        [Fact]
        public void StepDown_SurfaceTileGetsInnerCornerUnderTheStep()
        {
            // row 5:  grass grass  air
            // row 6:  dirt  dirt   grass   <- the lower step
            var map = CreateMap();
            FillRow(map, 5, 3, 5, TileType.DirtWithGrass);
            FillRow(map, 6, 3, 5, TileType.Dirt);
            FillRow(map, 6, 6, 8, TileType.DirtWithGrass);
            FillRow(map, 7, 3, 8, TileType.Dirt);

            // (5,6) is dirt covered by the upper step's edge tile, with air at its top-right diagonal
            Assert.Equal(new[] { Q.None, Q.InnerCorner, Q.None, Q.None }, Quadrants(map, 5, 6));
            // the upper step's edge tile wraps around its right side
            Assert.Equal(new[] { Q.EdgeA, Q.OuterCorner, Q.EdgeB, Q.None }, Quadrants(map, 5, 5));
        }

        [Fact]
        public void StepUp_InnerCornerOnTheLeft()
        {
            // row 5:  air    grass grass   <- the upper step
            // row 6:  grass  dirt  dirt
            var map = CreateMap();
            FillRow(map, 5, 5, 7, TileType.DirtWithGrass);
            FillRow(map, 6, 2, 4, TileType.DirtWithGrass);
            FillRow(map, 6, 5, 7, TileType.Dirt);
            FillRow(map, 7, 2, 7, TileType.Dirt);

            Assert.Equal(new[] { Q.InnerCorner, Q.None, Q.None, Q.None }, Quadrants(map, 5, 6));
        }

        [Theory]
        [InlineData(0, 0)]  // the slopes rise to the right, and face the top left
        [InlineData(1, 1)]  // turned a quarter, clockwise
        [InlineData(2, 2)]
        [InlineData(3, 3)]
        [InlineData(1, -1)] // they face away from the open corner of the block
        public void FungalSlopes_ContinueInTheBlockBehindTheirJoint(int rotation, int corner)
        {
            // rotation 0:  air  /
            //               /  mud
            var map = CreateMap();
            FillRow(map, 4, 4, 6, TileType.Mud);
            FillRow(map, 5, 4, 6, TileType.Mud);
            FillRow(map, 6, 4, 6, TileType.Mud);
            int side = corner < 0 ? 0 : corner;
            int dx = side is 0 or 3 ? -1 : 1;
            int dy = side is 0 or 1 ? -1 : 1;
            Set(map, 5 + dx, 5 + dy, TileType.Air);
            foreach (var (x, y) in new[] { (5 + dx, 5), (5, 5 + dy) })
            {
                Set(map, x, y, TileType.FungalGrass);
                Assert.True(Map.Map.SetSlope(map.GetTileAt(x, y), rotation));
            }

            var expected = new Q[4];
            if (corner >= 0) expected[corner] = Q.InnerCorner;
            Assert.Equal(expected, Quadrants(map, 5, 5));
        }

        [Fact]
        public void BuriedDirt_NextToCaveDiagonal_HasNoCorner()
        {
            // inner corners only finish grass edges: no grass around, no corner
            var map = CreateMap();
            FillRow(map, 5, 5, 7, TileType.Dirt);
            FillRow(map, 6, 4, 7, TileType.Dirt);
            FillRow(map, 4, 3, 7, TileType.Stone);
            Set(map, 4, 5, TileType.Air);

            Assert.Equal(new[] { Q.None, Q.None, Q.None, Q.None }, Quadrants(map, 5, 6));
        }

        [Fact]
        public void PlainDirt_KeepsDirtVariant()
        {
            var map = CreateMap();
            Set(map, 5, 5, TileType.Dirt);
            var tile = map.GetTileAt(5, 5);
            var before = tile.SourceRectangle;

            Assert.False(GrassAutotile.Apply(map, tile));
            Assert.Equal(before, tile.SourceRectangle);
        }

        [Fact]
        public void GrassTile_UsesComposedTexture()
        {
            var map = CreateMap();
            Set(map, 5, 5, TileType.DirtWithGrass);
            var tile = map.GetTileAt(5, 5);

            Assert.True(GrassAutotile.Apply(map, tile));
            Assert.Equal(GrassAutotile.TextureName, tile.TextureName);
            Assert.Equal(GrassAutotile.GetSourceRectangle(GrassAutotile.ComputeKey(map, tile)), tile.SourceRectangle);
            Assert.Equal(0f, tile.Rotation);
        }
    }
}
