using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Map;
using Xunit;

namespace TileMaster.Test
{
    public class CactusTests
    {
        private const int GroundY = 45;
        private const int X = 48;

        private readonly Map.Map _map = TestHelper.CreateTestMap(3, 2);

        public CactusTests()
        {
            for (int x = 0; x < Global.MapWidth; x++)
            {
                Set(x, GroundY + 1, TileType.Stone);
                Set(x, GroundY, TileType.Sand);
            }
        }

        private void Set(int x, int y, TileType type) => _map.SetTile(_map.GetTileAt(x, y), (int)type);

        private int CountCactus() => _map.Chunks.Sum(c => c.Tiles.Count(t => t.TileId == (int)TileType.Cactus));

        private bool Plant(int x, int y)
        {
            var tile = _map.GetTileAt(x, y);
            return _map.PlaceTile(tile.ChunkId, tile.GlobalId, Global.ReferenceItems[(int)Items.Cactus].TileId);
        }

        private List<Entity.Item> Mine(int x, int y) =>
            _map.PerformActionOnTile(_map.GetTileAt(x, y).ChunkId, _map.GetTileAt(x, y).GlobalId, ToolAction.MineBlock);

        [Theory]
        [InlineData(GroundY)]
        [InlineData(GroundY - 1)]
        public void Segment_GrowsIntoAWholeCactus_OnlyAfterEnoughTime(int y)
        {
            Assert.True(Plant(X, y));
            Assert.Equal((int)TileType.Cactus, _map.GetTileAt(X, GroundY - 1).TileId);

            _map.saplings.Update(SaplingManager.MinGrowTime - 1);
            Assert.Equal(1, CountCactus());

            _map.saplings.Update(SaplingManager.MaxGrowTime);
            int grown = CountCactus();
            Assert.True(grown >= 3);
            Assert.Empty(_map.saplings.TimeLeft);

            // it is a normal cactus, that gives more segments and doesn't grow again
            _map.saplings.Update(SaplingManager.MaxGrowTime);
            Assert.Equal(grown, CountCactus());
            int dropped = Mine(X, GroundY - 1).Count + _map.UpdateModifiedTiles().Where(f => f.Item.Id == (int)Items.Cactus).Sum(f => f.Quantity);
            Assert.Equal(grown, dropped);
            Assert.Equal(0, CountCactus());
        }

        [Fact]
        public void Segment_NeedsFlatDrySand_AwayFromOtherCacti()
        {
            Assert.False(Plant(X, GroundY - 2)); // in the air

            Set(X, GroundY, TileType.DirtWithGrass);
            Assert.False(Plant(X, GroundY - 1));
            Set(X, GroundY, TileType.Sand);

            _map.water.SetWater(_map.GetTileAt(X, GroundY - 1), WaterManager.Full);
            Assert.False(Plant(X, GroundY));
            _map.water.SetWater(_map.GetTileAt(X, GroundY - 1), 0);

            Assert.True(Plant(X, GroundY));
            Assert.False(Plant(X, GroundY));     // already there
            Assert.False(Plant(X, GroundY - 2)); // on top of it
            Assert.False(Plant(X + 1, GroundY));
            Assert.True(Plant(X + 2, GroundY));

            Assert.True(Map.Map.SetSlope(_map.GetTileAt(X + 10, GroundY), 0));
            Assert.False(Plant(X + 10, GroundY));
        }

        [Fact]
        public void Segment_WithoutRoom_WaitsForIt()
        {
            Assert.True(Plant(X, GroundY));
            Set(X, GroundY - 2, TileType.Stone);
            _map.saplings.Update(SaplingManager.MaxGrowTime);
            Assert.Equal(1, CountCactus());

            Set(X, GroundY - 2, TileType.Air);
            _map.saplings.Update(SaplingManager.RetryTime);
            Assert.True(CountCactus() >= 3);
        }

        [Fact]
        public void MinedSegment_IsGivenBack_AndForgotten()
        {
            Assert.True(Plant(X, GroundY));
            Assert.Equal((int)Items.Cactus, Assert.Single(Mine(X, GroundY - 1)).Id);
            Assert.Empty(_map.saplings.TimeLeft);
        }

        [Fact]
        public void WhatIsLeftOfACutCactus_DoesNotGrow()
        {
            Assert.True(FeatureGenerator.PlantCactus(_map, X, GroundY - 1, new Random(1)));
            Mine(X, GroundY - 2);
            Assert.Equal(1, CountCactus());

            _map.saplings.Update(SaplingManager.MaxGrowTime);
            Assert.Equal(1, CountCactus());
        }

        private static readonly GameTime Frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0));

        [Theory]
        [InlineData(0, true)]
        [InlineData(3, false)]
        public void Cactus_HurtsThePlayer_OnceForEachTimeItIsImmune(int tilesAway, bool hurts)
        {
            Assert.True(Plant(X, GroundY));
            int damage = hurts ? Global.ReferenceTiles[(int)TileType.Cactus].ContactDamage : 0;
            var player = new LavaTests.TestPlayer();
            player.SetPosition(Vector2.Zero); // it has no size before
            player.SetPosition(new Vector2((X + tilesAway) * Global.TileSize, GroundY * Global.TileSize - player.GetRectangle().Height));

            player.Update(Frame, _map, new KeyboardState());
            Assert.Equal(player.MaxHealth - damage, player.Health);
            for (int i = 0; i < 60; i++) player.Update(Frame, _map, new KeyboardState());
            Assert.Equal(player.MaxHealth - 2 * damage, player.Health);
        }

        [Fact]
        public void Cactus_HurtsMobs_AndTheyDoNotAppearInIt()
        {
            var previousState = Game._state;
            Game._state = GameState.Running;
            try
            {
                Assert.True(Plant(X, GroundY));
                var mob = new Mob();
                mob.Load(null, Vector2.Zero, Data.DataLoader.LoadMobs(Data.DataLoader.LoadItems(null))[(int)Mobs.Slime]);
                mob.SetPosition(new Vector2(X * Global.TileSize, GroundY * Global.TileSize - mob.GetRectangle().Height));
                var bounds = mob.GetRectangle();

                mob.Update(Frame, _map);
                Assert.Equal(mob.MaxHealth - Global.ReferenceTiles[(int)TileType.Cactus].ContactDamage, mob.Health);

                var manager = new MobManager(_map, new Player(), null);
                Assert.False(manager.CanSpawnAt(bounds, 1f));
                Set(X, GroundY - 1, TileType.Air);
                Assert.True(manager.CanSpawnAt(bounds, 1f));
            }
            finally
            {
                Game._state = previousState;
            }
        }

        [Fact]
        public void Cactus_DoesNotHurtSandSlimes_ButLavaDoes()
        {
            var previousState = Game._state;
            Game._state = GameState.Running;
            try
            {
                Assert.True(Plant(X, GroundY));
                var mob = new Mob();
                mob.Load(null, Vector2.Zero, Data.DataLoader.LoadMobs(Data.DataLoader.LoadItems(null))[(int)Mobs.SandSlime]);
                var position = new Vector2(X * Global.TileSize, GroundY * Global.TileSize - mob.GetRectangle().Height);
                mob.SetPosition(position);
                Assert.True(_map.GetContactDamage(mob.GetRectangle()) > 0);

                mob.Update(Frame, _map);
                Assert.Equal(mob.MaxHealth, mob.Health);

                Set(X, GroundY - 1, TileType.Air);
                _map.water.SetWater(_map.GetTileAt(X, GroundY - 1), WaterManager.Full, lava: true);
                mob.SetPosition(position);
                mob.Update(Frame, _map);
                Assert.True(mob.Health < mob.MaxHealth);
            }
            finally
            {
                Game._state = previousState;
            }
        }

        [Fact]
        public void ContactDamage_FollowsTheDrawnShape()
        {
            Assert.True(Plant(X, GroundY));
            int left = X * Global.TileSize, top = (GroundY - 1) * Global.TileSize;

            Assert.Equal(0, _map.GetContactDamage(new Rectangle(left - 17, top, 20, 16)));
            Assert.True(_map.GetContactDamage(new Rectangle(left - 16, top, 20, 16)) > 0);
            Assert.Equal(0, _map.GetContactDamage(new Rectangle(left, top - 17, 16, 20)));
        }

        [Theory]
        [InlineData(Items.GreenTorch, null, 3)]
        [InlineData(Items.CactusSword, "Crafting Table", 1)]
        public void Cactus_IsUsedInCrafts(Items output, string station, int quantity)
        {
            var player = new Player();
            player.AddItem(Global.ReferenceItems[(int)Items.Cactus], output == Items.GreenTorch ? 1 : 8);
            if (output == Items.GreenTorch) player.AddItem(Global.ReferenceItems[(int)Items.Torch], 3);
            var crafting = new CraftingManager();
            var recipe = Assert.Single(crafting.GetAvailableRecipes(player, station), r => r.OutputItemId == (int)output);

            Assert.True(crafting.Craft(player, recipe));
            var left = Assert.Single(player.ActionBar.Values.Concat(player.Inventory.Values), i => i?.Item != null);
            Assert.Equal(((int)output, quantity), (left.Item.Id, left.Quantity));
        }
    }
}
