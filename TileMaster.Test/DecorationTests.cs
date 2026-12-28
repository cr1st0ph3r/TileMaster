using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using Xunit;

namespace TileMaster.Test
{
    public class DecorationTests
    {
        private const int GroundY = 20;

        public static IEnumerable<object[]> Types => DecorationKind.All.Select(kind => kind.Type).Distinct().Select(type => new object[] { type });

        private static DecorationKind Kind(TileType type) => DecorationKind.All.First(kind => kind.Type == type);

        private static void Fill(Map.Map map, TileType type, int top, int bottom)
        {
            for (int y = top; y <= bottom; y++)
                for (int x = 0; x < map.TilesWide; x++) map.SetTile(map.GetTileAt(x, y), (int)type);
        }

        private static Map.Map CreateGround(TileType ground = TileType.Stone, Layer layer = Layer.Caverns)
        {
            var map = TestHelper.CreateTestMap(4, 1);
            while (map.GetLayer(0) != layer || map.GetLayer(map.TilesHigh - 1) != layer) map.GroundLevel--;
            Fill(map, ground, GroundY, map.TilesHigh - 1);
            return map;
        }

        /// <summary>With the biggest decoration of a type in it, of 3x2 tiles, from (10, 18) to (12, 19).</summary>
        private static Map.Map CreateDecorated(TileType type = TileType.MossyRocks, TileType ground = TileType.Stone)
        {
            var map = CreateGround(ground);
            Kind(type).Place(map, 10, GroundY - 1, Kind(type).Sprites[0]);
            return map;
        }

        private static List<CollisionTile> FindDecorations(Map.Map map) =>
            map.Chunks.SelectMany(c => c.Tiles).Where(t => DecorationKind.IsDecoration(t.TileId)).ToList();

        private static void AssertGone(Map.Map map)
        {
            Assert.Empty(FindDecorations(map));
            Assert.All(map.Chunks.SelectMany(c => c.Tiles).Where(t => t.PlacedItem == null), t => Assert.Equal(Point.Zero, t.MultiTileOffset));
        }

        [Theory]
        [MemberData(nameof(Types))]
        public void Types_AreOnlyForShow(TileType type)
        {
            TestHelper.Initialize();
            var reference = Global.ReferenceTiles[(int)type];
            Assert.Equal((int)type, reference.TileId);
            Assert.False(reference.IsSolid);
            Assert.False(reference.IsOccupied);
            Assert.Equal(0, reference.ContactDamage);
            Assert.Equal(1f, reference.PlayerSpeedFactor);
            Assert.DoesNotContain(Global.ReferenceItems, item => item.IsTile && item.TileId == (int)type);
            Assert.True(ExploredMap.HasColor(type));
            Assert.Equal(new[] { new Point(48, 32), new Point(32, 16), new Point(32, 16), new Point(16, 16), new Point(16, 16) },
                Kind(type).Sprites.Select(sprite => sprite.Rectangle.Size));
        }

        [Fact]
        public void Sprites_DoNotShareTheAtlasWithAnything()
        {
            TestHelper.Initialize();
            var sprites = DecorationKind.All.Select(kind => kind.Type).Distinct().SelectMany(type => Kind(type).Sprites).ToList();
            foreach (var sprite in sprites)
            {
                Assert.InRange(sprite.Rectangle.Right, 1, 96);
                Assert.DoesNotContain(Global.AtlasMap.Values, other => other.TextureId != sprite.TextureId && other.Rectangle.Intersects(sprite.Rectangle));
            }
        }

        [Theory]
        [MemberData(nameof(Types))]
        public void Mining_AnyPart_RemovesAllOfItWithOneBlow_AndGivesNothing(TileType type)
        {
            for (int part = 0; part < 6; part++)
            {
                var map = CreateDecorated(type);
                Assert.Equal(6, FindDecorations(map).Count);
                var tile = map.GetTileAt(10 + part % 3, GroundY - 2 + part / 3);

                var dropped = map.PerformActionOnTile(tile.ChunkId, tile.GlobalId, ToolAction.MineBlock, Global.ReferenceItems[(int)Items.CopperPickaxe]);

                Assert.Empty(dropped);
                Assert.Empty(map.UpdateModifiedTiles());
                AssertGone(map);
            }
        }

        [Theory]
        [InlineData(10)]
        [InlineData(12)]
        public void MiningTheGround_RemovesIt_AndGivesOnlyTheBlock(int x)
        {
            var map = CreateDecorated();
            var dropped = TestHelper.Mine(map, map.GetTileAt(x, GroundY), Global.ReferenceItems[(int)Items.IronPickaxe]);
            Assert.Equal((int)TileType.Stone, Assert.Single(dropped).TileId);
            Assert.Empty(map.UpdateModifiedTiles());
            AssertGone(map);
        }

        [Fact]
        public void HammeringTheGround_RemovesIt()
        {
            var map = CreateDecorated(TileType.Bones, TileType.Sand);
            map.HammerTile(map.GetTileAt(11, GroundY));
            Assert.True(map.GetTileAt(11, GroundY).IsSlope);
            AssertGone(map);
        }

        [Fact]
        public void Blocks_TakeItsPlace()
        {
            var map = CreateDecorated();
            var tile = map.GetTileAt(11, GroundY - 1);
            Assert.True(map.PlaceTile(tile.ChunkId, tile.GlobalId, (int)TileType.Dirt));
            Assert.Equal((int)TileType.Dirt, tile.TileId);
            AssertGone(map);
        }

        [Theory]
        [InlineData("Torch")]
        [InlineData("Wooden Door")]
        [InlineData("Crafting Table")]
        public void Items_TakeItsPlace(string name)
        {
            var map = CreateDecorated();
            var item = Global.ReferenceItems.First(i => i.Name == name);
            var tile = map.GetTileAt(11, GroundY - item.Height);
            Assert.True(map.PlaceItem(tile.ChunkId, tile.GlobalId, item));
            Assert.Same(item, tile.PlacedItem);
            Assert.Empty(FindDecorations(map));
        }

        [Fact]
        public void Sand_FallsThroughIt()
        {
            var map = CreateDecorated();
            map.SetTile(map.GetTileAt(11, 10), (int)TileType.Sand);
            for (int i = 0; i < 20; i++) map.falling.Step();
            Assert.Equal((int)TileType.Sand, map.GetTileAt(11, GroundY - 1).TileId);
            Assert.Empty(map.UpdateModifiedTiles());
            AssertGone(map);
        }

        [Fact]
        public void Tiles_LookTheSameAfterBeingSaved()
        {
            var map = CreateGround();
            int x = 1;
            foreach (var sprite in Kind(TileType.Crystals).Sprites)
            {
                Kind(TileType.Crystals).Place(map, x, GroundY - 1, sprite);
                x += 4;
            }

            var loaded = SaveDataManager.DeserializeChunk(SaveDataManager.SerializeChunk(map.Chunks[0]), 1, map.ChunksPerRow);

            Assert.Equal(12, loaded.Tiles.Count(t => t.TileId == (int)TileType.Crystals));
            Assert.Equal(map.Chunks[0].Tiles.Select(t => (t.TileId, t.MultiTileOffset, t.SourceRectangle)),
                loaded.Tiles.Select(t => (t.TileId, t.MultiTileOffset, t.SourceRectangle == null && t.TileId == 0 ? map.GetTileAt(t.X, t.Y).SourceRectangle : t.SourceRectangle)));
            Assert.Equal(12, loaded.Tiles.Where(t => t.TileId == (int)TileType.Crystals).Select(t => t.SourceRectangle).Distinct().Count());

            // It can still be removed whole
            map.Chunks[0] = loaded;
            map.SetTileAsAir(map.GetTileAt(3, GroundY - 1));
            Assert.Equal(6, FindDecorations(map).Count);
        }

        [Fact]
        public void OneSetOnItsOwn_IsASingleTile()
        {
            var map = CreateGround();
            var tile = map.GetTileAt(5, 5);
            map.SetTile(tile, (int)TileType.Bones);
            tile.InitializeTexture();
            Assert.Equal(new Point(16, 16), tile.SourceRectangle.Value.Size);
            map.SetTileAsAir(tile);
            AssertGone(map);
        }

        [Theory]
        [InlineData(TileType.DirtWithGrass, Layer.Surface, TileType.MossyRocks, TileType.DeadWood)]
        [InlineData(TileType.Sand, Layer.Surface, TileType.SandstoneRocks, TileType.Bones)]
        [InlineData(TileType.Snow, Layer.Surface, TileType.IceRocks)]
        [InlineData(TileType.Stone, Layer.Caverns, TileType.Rubble, TileType.Bones, TileType.MinerRelics)]
        [InlineData(TileType.Stone, Layer.Underground, TileType.Rubble, TileType.Bones, TileType.MinerRelics, TileType.Crystals)]
        [InlineData(TileType.Granite, Layer.Underworld, TileType.GraniteRubble, TileType.Bones, TileType.Crystals)]
        [InlineData(TileType.FungalGrass, Layer.Caverns, TileType.FungalRocks)]
        [InlineData(TileType.StoneBrick, Layer.Surface)]
        public void Scattering_DependsOnTheGroundAndTheLayer(TileType ground, Layer layer, params TileType[] expected)
        {
            var found = new HashSet<TileType>();
            for (int seed = 0; seed < 60; seed++)
            {
                var map = CreateGround(ground, layer);
                int placed = WorldDecorator.ScatterDecorations(map, new Random(seed));
                var decorations = FindDecorations(map);
                Assert.Equal(placed, decorations.Count(t => t.MultiTileOffset == Point.Zero));
                foreach (var tile in decorations) found.Add((TileType)tile.TileId);
            }
            Assert.Equal(expected.OrderBy(t => t), found.OrderBy(t => t));
        }

        [Fact]
        public void Scattering_KeepsOffWaterSlopesReservedColumnsAndOtherChunks()
        {
            for (int seed = 0; seed < 60; seed++)
            {
                var map = CreateGround(TileType.Sand, Layer.Surface);
                var reserved = new bool[map.TilesWide];
                for (int x = 0; x < 20; x++) reserved[x] = true;
                for (int x = 40; x < 50; x++) map.water.SetWater(map.GetTileAt(x, GroundY - 1), WaterManager.Full);
                for (int x = 70; x < 80; x++) Assert.True(Map.Map.SetSlope(map.GetTileAt(x, GroundY), 0));

                WorldDecorator.ScatterDecorations(map, new Random(seed), reserved);

                foreach (var tile in FindDecorations(map))
                {
                    Assert.False(tile.X < 20 || tile.X is >= 40 and < 50 or >= 70 and < 80, $"there is one at {tile.X}");
                    var origin = map.GetTileAt(tile.X + tile.MultiTileOffset.X, tile.Y + tile.MultiTileOffset.Y);
                    Assert.Equal(tile.ChunkId, origin.ChunkId);
                }
            }
        }
    }
}
