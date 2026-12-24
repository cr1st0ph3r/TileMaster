using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using Xunit;

namespace TileMaster.Test
{
    public class SandTests
    {
        private const int X = 10;
        private const int FloorY = 20;

        private readonly Map.Map _map = CreateMap();

        private static Map.Map CreateMap()
        {
            var map = TestHelper.CreateTestMap();
            for (int x = 0; x < Global.MapWidth; x++) map.SetTile(map.GetTileAt(x, FloorY), (int)TileType.Stone);
            return map;
        }

        private CollisionTile At(int x, int y) => _map.GetTileAt(x, y);
        private TileType Type(int x, int y) => (TileType)At(x, y).TileId;
        private void Set(int x, int y, TileType type) => _map.SetTile(At(x, y), (int)type);
        private List<Entity.Item> Mine(int x, int y) => _map.PerformActionOnTile(At(x, y).ChunkId, At(x, y).GlobalId, ToolAction.MineBlock);

        private void Settle()
        {
            for (int i = 0; i < 200 && _map.falling.AwakeCount > 0; i++) _map.falling.Step();
            Assert.Equal(0, _map.falling.AwakeCount);
        }

        [Fact]
        public void PlacedInMidAir_FallsToTheGround()
        {
            Assert.True(_map.PlaceTile(At(X, 5).ChunkId, At(X, 5).GlobalId, (int)TileType.Sand));

            _map.falling.Step();
            Assert.Equal(TileType.Air, Type(X, 5));
            Assert.Equal(TileType.Sand, Type(X, 6));

            Settle();
            Assert.Equal(TileType.Sand, Type(X, FloorY - 1));
            Assert.Equal(1, _map.Chunks.Sum(c => c.Tiles.Count(t => t.TileId == (int)TileType.Sand)));
        }

        [Fact]
        public void OtherBlocks_StayInMidAir()
        {
            Set(X, 5, TileType.Dirt);
            Settle();
            Assert.Equal(TileType.Dirt, Type(X, 5));
        }

        [Fact]
        public void Column_FallsAsOne_WhenItsSupportIsMined()
        {
            for (int y = FloorY - 4; y < FloorY; y++) Set(X, y, TileType.Sand);
            Settle();
            Mine(X, FloorY);

            for (int step = 1; step <= 3; step++)
            {
                _map.falling.Step();
                for (int y = FloorY - 4; y < FloorY; y++) Assert.Equal(TileType.Sand, Type(X, y + step));
                Assert.Equal(TileType.Air, Type(X, FloorY - 5 + step));
            }
        }

        [Fact]
        public void FallsThroughWater_WhichIsNotLost()
        {
            foreach (int side in new[] { X - 1, X + 1 })
                for (int y = 10; y < FloorY; y++) Set(side, y, TileType.Stone);
            for (int y = FloorY - 3; y < FloorY; y++) _map.water.SetWater(At(X, y), WaterManager.Full);
            Set(X, 12, TileType.Sand);
            Settle();

            Assert.Equal(TileType.Sand, Type(X, FloorY - 1));
            Assert.Equal(3 * WaterManager.Full, Enumerable.Range(0, FloorY).Sum(y => At(X, y).Water));
        }

        [Fact]
        public void WaitsAbovePlayersAndMobs()
        {
            var body = new Rectangle(X * Global.TileSize + 2, (FloorY - 3) * Global.TileSize, 10, 3 * Global.TileSize);
            _map.falling.IsAreaInUse = area => area.Intersects(body);
            Set(X, 5, TileType.Sand);
            for (int i = 0; i < 50; i++) _map.falling.Step();
            Assert.Equal(TileType.Sand, Type(X, FloorY - 4));

            _map.falling.IsAreaInUse = null;
            Settle();
            Assert.Equal(TileType.Sand, Type(X, FloorY - 1));
        }

        [Fact]
        public void KnocksOffTorches_ButRestsOnPlatforms()
        {
            var torch = Global.ReferenceItems[(int)Items.Torch];
            Assert.True(_map.PlaceItem(At(X, FloorY - 1).ChunkId, At(X, FloorY - 1).GlobalId, torch));
            Set(X, 5, TileType.Sand);
            Set(X + 5, FloorY - 5, TileType.WoodenPlatform);
            Set(X + 5, 5, TileType.Sand);
            Settle();

            Assert.Equal(TileType.Sand, Type(X, FloorY - 1));
            Assert.Null(At(X, FloorY - 1).PlacedItem);
            Assert.Same(torch, Assert.Single(_map.UpdateModifiedTiles()).Item);
            Assert.Equal(TileType.Sand, Type(X + 5, FloorY - 6));
        }

        [Fact]
        public void InAChunkThatWasSavedWhileItFell_KeepsFallingWhenLoaded()
        {
            Set(X, 5, TileType.Sand);
            _map.falling.Sleep();
            _map.falling.WakeChunk(0);
            Settle();
            Assert.Equal(TileType.Sand, Type(X, FloorY - 1));
        }

        [Fact]
        public void BringsDownTheCactusOnIt()
        {
            Set(X, FloorY - 1, TileType.Sand);
            Assert.True(FeatureGenerator.PlantCactus(_map, X, FloorY - 2, new Random(1)));
            Settle();
            int cactus = Count(TileType.Cactus);

            Mine(X, FloorY);
            Settle();

            Assert.Equal(0, Count(TileType.Cactus));
            Assert.Equal(cactus, _map.UpdateModifiedTiles().Where(f => f.Item.Name == "Cactus").Sum(f => f.Quantity));
        }

        [Fact]
        public void MiningTheStem_BringsDownTheRestOfTheCactus()
        {
            Set(X, FloorY - 1, TileType.Sand);
            Assert.True(FeatureGenerator.PlantCactus(_map, X, FloorY - 2, new Random(1)));

            Assert.Equal("Cactus", Assert.Single(Mine(X, FloorY - 2)).Name);
            Assert.Equal(0, Count(TileType.Cactus));
        }

        private int Count(TileType type) => _map.Chunks.Sum(c => c.Tiles.Count(t => t.TileId == (int)type));

        [Fact]
        public void Mined_GivesItselfBack_AndCannotGoInTheBackground()
        {
            Set(X, FloorY - 1, TileType.Sand);
            Assert.Same(Global.ReferenceItems[(int)Items.Sand], Assert.Single(Mine(X, FloorY - 1)));
            Assert.False(_map.PlaceBackgroundTile(At(X, 5).GlobalId, (int)TileType.Sand));
        }

        [Fact]
        public void Sandstone_BehavesLikeStone()
        {
            var sandstone = Global.ReferenceItems[(int)Items.Sandstone];
            Assert.Equal(Global.ReferenceTiles[(int)TileType.Stone].Hardness, Global.ReferenceTiles[(int)TileType.Sandstone].Hardness);

            Assert.True(_map.PlaceTile(At(X, 5).ChunkId, At(X, 5).GlobalId, sandstone.TileId));
            Set(X, 4, TileType.Sand);
            Settle();
            Assert.Equal(TileType.Sandstone, Type(X, 5));
            Assert.Equal(TileType.Sand, Type(X, 4)); // it holds the sand

            Assert.True(_map.PlaceBackgroundTile(At(X + 2, 5).GlobalId, sandstone.TileId));
            Assert.Same(sandstone, Assert.Single(Mine(X, 5)));
        }

        [Fact]
        public void TreesOnSand_ArePalms_AndOnGrassTheyAreNot()
        {
            Assert.False(FeatureGenerator.PlantCactus(_map, X, FloorY - 1, new Random(1)));
            for (int seed = 0; seed < 200; seed++) Assert.NotEqual(TreeShape.Palm, TreeBlueprint.Create(new Random(seed)).Shape);

            Set(X, FloorY - 1, TileType.Sand);
            Assert.True(FeatureGenerator.PlantTree(_map, X, FloorY - 2, new Random(1)));
            var palm = TreeBlueprint.Create(TreeShape.Palm, new Random(1));
            Assert.Equal(palm.Wood.Count, Count(TileType.TreeTrunk));
            Assert.Equal(palm.Leaves.Count, Count(TileType.TreeLeaf));
        }
    }
}
