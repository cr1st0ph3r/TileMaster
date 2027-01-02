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

        private readonly List<(int TileId, Point Position)> _broken = new List<(int TileId, Point Position)>();

        public MiningTests()
        {
            _map.BlockHit += (tileId, position) => _hits.Add((tileId, position));
            _map.BlockBroken += (tileId, position) => _broken.Add((tileId, position));
        }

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
        [InlineData(TileType.CopperOre, 3)]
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

        /// <summary>Each ore gives the pickaxe that mines the next one.</summary>
        [Theory]
        [InlineData(TileType.CopperOre, null, Items.Pickaxe, 3)]
        [InlineData(TileType.TinOre, Items.Pickaxe, Items.CopperPickaxe, 2)]
        [InlineData(TileType.IronOre, Items.CopperPickaxe, Items.BronzePickaxe, 2)]
        [InlineData(TileType.VoidOre, Items.BronzePickaxe, Items.IronPickaxe, 3)]
        public void Ores_NeedThePickaxeOfTheMetalBefore(TileType ore, Items? tooWeak, Items weakest, int blows)
        {
            var messages = new List<string>();
            _map.Notified += (message, color, seconds) => messages.Add(message);
            var tile = _map.GetTileAt(X, Y);
            _map.SetTile(tile, (int)ore);
            var needed = Global.ReferenceItems[(int)weakest];

            if (tooWeak is Items weak)
            {
                Assert.Empty(TestHelper.Mine(_map, tile, Global.ReferenceItems[(int)weak]));
                Assert.Equal((int)ore, tile.TileId);
                Assert.Equal(0, tile.MiningProgress); // or a better one would finish it sooner
                Assert.All(messages, message => Assert.Equal($"You need at least the {needed.Name.ToLower()} to mine this!", message));
                Assert.NotEmpty(messages);
                Assert.NotEmpty(_hits); // it still sounds
            }

            for (int i = 1; i < blows; i++) Assert.Empty(_map.PerformActionOnTile(tile.ChunkId, tile.GlobalId, ToolAction.MineBlock, needed));
            Assert.Single(_map.PerformActionOnTile(tile.ChunkId, tile.GlobalId, ToolAction.MineBlock, needed));
            Assert.Equal((int)TileType.Air, tile.TileId);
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
            Assert.Empty(_broken);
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
            Assert.Equal(_hits, _broken);
        }

        [Fact]
        public void OnlyTheLastBlow_BreaksTheBlock()
        {
            var tile = _map.GetTileAt(X, Y);
            _map.SetTile(tile, (int)TileType.Ice);

            for (int i = 0; i < 2; i++) _map.PerformActionOnTile(tile.ChunkId, tile.GlobalId, ToolAction.MineBlock, Pickaxe);
            Assert.Empty(_broken);
            _map.PerformActionOnTile(tile.ChunkId, tile.GlobalId, ToolAction.MineBlock, Pickaxe);
            Assert.Equal(((int)TileType.Ice, new Point(X, Y)), Assert.Single(_broken));
            Assert.Equal(3, _hits.Count);

            _map.PerformActionOnTile(tile.ChunkId, tile.GlobalId, ToolAction.MineBlock, Pickaxe);
            Assert.Single(_broken);
        }

        [Theory]
        [InlineData(TileType.Ice, Sound.IceBreak)]
        [InlineData(TileType.Snow, null)]
        [InlineData(TileType.Stone, null)]
        public void Ice_SoundsWhenItBreaks(TileType type, Sound? expected)
        {
            Assert.Equal(expected, SoundManager.GetBreakSound((int)type));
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
