using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using Xunit;

namespace TileMaster.Test
{
    public class MiningTests
    {
        private const int X = 5, Y = 5;

        private readonly Map.Map _map = TestHelper.CreateTestMap();
        private readonly List<(int TileId, Point Position)> _hits = new List<(int TileId, Point Position)>();

        public MiningTests() => _map.BlockHit += (tileId, position) => _hits.Add((tileId, position));

        private static Item Pickaxe => Global.ReferenceItems[(int)Items.Pickaxe];

        private int CountBlows(Tile tile)
        {
            for (int blows = 1; blows <= 100; blows++)
            {
                if (_map.PerformActionOnTile(tile.ChunkId, tile.GlobalId, ToolAction.MineBlock, Pickaxe).Count > 0) return blows;
            }
            return -1;
        }

        [Theory]
        [InlineData(TileType.Dirt, 2)]
        [InlineData(TileType.Clay, 2)]
        [InlineData(TileType.Mud, 2)]
        [InlineData(TileType.Sand, 2)]
        [InlineData(TileType.Snow, 2)]
        [InlineData(TileType.WoodenBlock, 2)]
        [InlineData(TileType.Stone, 3)]
        [InlineData(TileType.Ice, 3)]
        [InlineData(TileType.TreeTrunk, 3)]
        [InlineData(TileType.Granite, 4)]
        [InlineData(TileType.StoneBrick, 4)]
        [InlineData(TileType.IronOre, 4)]
        [InlineData(TileType.CopperOre, 3)]
        [InlineData(TileType.TinOre, 3)]
        [InlineData(TileType.VoidOre, 7)]
        public void HarderBlocks_TakeMoreBlows(TileType type, int expected)
        {
            var tile = _map.GetTileAt(X, Y);
            _map.SetTile(tile, (int)type);
            Assert.Equal(expected, CountBlows(tile));

            // World generation makes its tiles with this constructor instead
            var chunk = _map.GetChunk(tile.ChunkId);
            var generated = new CollisionTile(Global.ReferenceTiles[(int)type], X, Y, tile.LocalId, tile.GlobalId) { ChunkId = tile.ChunkId };
            chunk.Tiles[System.Array.IndexOf(chunk.Tiles, (CollisionTile)tile)] = generated;
            Assert.Same(generated, _map.GetTileAt(X, Y));
            Assert.Equal(expected, CountBlows(generated));
        }

        [Fact]
        public void NoSolidBlock_BreaksWithOneBlow()
        {
            Assert.All(Global.ReferenceTiles.Where(tile => tile.IsSolid), tile => Assert.True(tile.Hardness > Pickaxe.ToolPower, tile.Name));
        }

        [Theory]
        [InlineData(Items.Torch, 1)]
        [InlineData(Items.Chest, 3)]
        public void PlacedItems_HaveTheirOwnHardness(Items item, int expected)
        {
            for (int x = X - 1; x <= X + 2; x++) _map.SetTile(_map.GetTileAt(x, Y + 2), (int)TileType.Stone);
            var definition = Global.ReferenceItems[(int)item];
            var tile = _map.GetTileAt(X, Y + 2 - definition.Height);
            Assert.True(_map.PlaceItem(tile.ChunkId, tile.GlobalId, definition));

            Assert.Equal(expected, CountBlows(tile));
            Assert.Empty(_hits); // not a block
        }

        [Fact]
        public void EveryBlowToABlock_IsAnnounced()
        {
            var tile = _map.GetTileAt(X, Y);
            _map.SetTile(tile, (int)TileType.DirtWithGrass);
            var position = new Point(X, Y);

            // The first one takes the grass, the last one breaks the block
            Assert.Equal(3, CountBlows(tile));
            Assert.Equal(new[] { ((int)TileType.DirtWithGrass, position), ((int)TileType.Dirt, position), ((int)TileType.Dirt, position) }, _hits);

            // Then there isn't anything left to hit
            _map.PerformActionOnTile(tile.ChunkId, tile.GlobalId, ToolAction.MineBlock, Pickaxe);
            Assert.Equal(3, _hits.Count);
        }

        [Fact]
        public void RemovingABlockFromTheBackground_IsAnnouncedToo()
        {
            var tile = _map.GetTileAt(X, Y);
            _map.SetBackgroundTile(tile.ChunkId, tile.GlobalId, (int)TileType.Clay);

            Assert.Single(_map.RemoveBackgroundTile(tile.GlobalId));
            Assert.Equal(((int)TileType.Clay, new Point(X, Y)), Assert.Single(_hits));
        }

        [Theory]
        [InlineData(TileType.Dirt, Sound.DigDirt)]
        [InlineData(TileType.DirtWithGrass, Sound.DigDirt)]
        [InlineData(TileType.Clay, Sound.DigDirt)]
        [InlineData(TileType.Mud, Sound.DigDirt)]
        [InlineData(TileType.Stone, Sound.MineRock)]
        [InlineData(TileType.Granite, Sound.MineRock)]
        [InlineData(TileType.Sandstone, Sound.MineRock)]
        [InlineData(TileType.Stalactite, Sound.MineRock)]
        [InlineData(TileType.Stalagmite, Sound.MineRock)]
        [InlineData(TileType.IronOre, Sound.MineRock)]
        [InlineData(TileType.CopperOre, Sound.MineRock)]
        [InlineData(TileType.TinOre, Sound.MineRock)]
        [InlineData(TileType.StoneBrick, Sound.MineRock)]
        [InlineData(TileType.SandstoneBrick, Sound.MineRock)]
        [InlineData(TileType.ClayBrick, Sound.MineRock)]
        [InlineData(TileType.MudBrick, Sound.MineRock)]
        [InlineData(TileType.RoofTiles, Sound.MineRock)]
        [InlineData(TileType.RedMoss, Sound.MineRock)]
        [InlineData(TileType.GreenMoss, Sound.MineRock)]
        [InlineData(TileType.PurpleMoss, Sound.MineRock)]
        [InlineData(TileType.TealMoss, Sound.MineRock)]
        [InlineData(TileType.BlueMoss, Sound.MineRock)]
        [InlineData(TileType.LavaMoss, Sound.MineRock)]
        [InlineData(TileType.WoodenBlock, null)]
        [InlineData(TileType.Sand, null)]
        public void DirtlikeAndRocklikeBlocks_ShareTheirSounds(TileType type, Sound? expected)
        {
            Assert.Equal(expected, SoundManager.GetHitSound((int)type));
        }
    }
}
