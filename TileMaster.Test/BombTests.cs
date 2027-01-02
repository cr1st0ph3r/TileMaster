using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class BombTests
    {
        private static readonly int Size = Global.TileSize;
        private const int Floor = 30;
        private static readonly GameTime Step = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0));

        private readonly Map.Map _map = TestHelper.CreateTestMap(3, 3);
        private readonly Player _player = new Player();
        private readonly List<Mob> _mobs = new();
        private readonly BombManager _bombs;
        private readonly List<Vector2> _explosions = new();

        public BombTests()
        {
            _bombs = new BombManager(_map, _player, _mobs);
            _bombs.Exploded += (center, _) => _explosions.Add(center);
            _player.Teleport(new Vector2(20, Floor - 3) * Size);
        }

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        private static Vector2 Middle(int x, int y) => new Vector2(x + 0.5f, y + 0.5f) * Size;

        private void Fill(TileType type, int left, int top, int right, int bottom)
        {
            for (int y = top; y <= bottom; y++)
                for (int x = left; x <= right; x++) _map.SetTile(_map.GetTileAt(x, y), (int)type);
        }

        private void FillGround(TileType type) => Fill(type, 0, Floor, _map.TilesWide - 1, _map.TilesHigh - 1);

        private int CountAir(int top = 0) =>
            Enumerable.Range(top, _map.TilesHigh - top).Sum(y => Enumerable.Range(0, _map.TilesWide).Count(x => IsAir(x, y)));

        private bool IsAir(int x, int y) => _map.GetTileAt(x, y).TileId == (int)TileType.Air;

        private void Explode(int x, int y, Items bomb = Items.Bomb) => _map.Explode(Middle(x, y), Get(bomb).Explosive);

        private void Run(Bomb bomb, float seconds)
        {
            for (int i = 0; i < Math.Round(seconds * 60); i++) bomb.Update(Step, _map);
        }

        [Fact]
        public void Crater_IsSmallerInHarderBlocks()
        {
            var sizes = new List<int>();
            foreach (var type in new[] { TileType.Dirt, TileType.Stone, TileType.Granite, TileType.VoidGranite })
            {
                FillGround(type);
                Explode(24, Floor - 1);
                sizes.Add(CountAir(Floor));
            }

            Assert.Equal(sizes.OrderByDescending(size => size), sizes);
            Assert.Equal(sizes.Count, sizes.Distinct().Count());
            Assert.True(sizes[0] > 2 * sizes[1], $"dirt {sizes[0]}, stone {sizes[1]}");
            Assert.True(sizes[^1] > 0);
        }

        [Fact]
        public void Crater_IsLopsided_WhereTwoMaterialsMeet()
        {
            Fill(TileType.Dirt, 0, 0, 24, _map.TilesHigh - 1);
            Fill(TileType.Stone, 25, 0, _map.TilesWide - 1, _map.TilesHigh - 1);
            Explode(24, 24);

            int left = Enumerable.Range(0, 24).Count(x => IsAir(x, 24));
            int right = Enumerable.Range(25, 20).Count(x => IsAir(x, 24));
            Assert.True(left > right && right > 0, $"{left} to the left, {right} to the right");
        }

        [Fact]
        public void HardWall_ProtectsWhatIsBehind()
        {
            FillGround(TileType.Dirt);
            Explode(24, 34);
            Assert.True(IsAir(27, 34));

            FillGround(TileType.Dirt);
            Fill(TileType.VoidGranite, 25, Floor, 26, _map.TilesHigh - 1);
            Explode(24, 34);
            Assert.False(IsAir(27, 34));
        }

        [Fact]
        public void Blocks_GiveTheirItems()
        {
            FillGround(TileType.Stone);
            Explode(24, 36);

            var drops = _map.UpdateModifiedTiles();
            Assert.Equal(CountAir(Floor), drops.Where(d => d.Item.Id == (int)Items.Stone).Sum(d => d.Quantity));
        }

        [Fact]
        public void Grass_BreaksAtOnce_AndGivesDirt()
        {
            _map.SetTile(_map.GetTileAt(24, 24), (int)TileType.DirtWithGrass);
            Explode(24, 23);

            Assert.True(IsAir(24, 24));
            Assert.Contains(_map.UpdateModifiedTiles(), d => d.Item.Name == "Dirt");
        }

        [Fact]
        public void Ores_ThatNeedABetterPickaxe_Withstand()
        {
            _map.SetTile(_map.GetTileAt(23, 24), (int)TileType.IronOre);
            _map.SetTile(_map.GetTileAt(25, 24), (int)TileType.VoidOre);
            Explode(24, 24);

            Assert.True(IsAir(23, 24));
            Assert.False(IsAir(25, 24));
        }

        [Fact]
        public void Chest_IsOnlyBrokenWhenEmpty()
        {
            FillGround(TileType.VoidOre);
            var tile = _map.GetTileAt(24, Floor - 2);
            Assert.True(_map.PlaceItem(tile.ChunkId, tile.GlobalId, Global.ReferenceItems.First(i => i.IsContainer)));
            var master = _map.GetMasterTile(tile);
            var chest = _map.containers.GetContainer(master.ContainerId!.Value);
            chest.Items[0] = new InventoryItem(Get(Items.Stone), 1);

            Explode(26, Floor - 3);
            Assert.NotNull(master.PlacedItem);

            chest.Items[0] = null;
            Explode(26, Floor - 3);
            Assert.Null(master.PlacedItem);
            Assert.Contains(_map.UpdateModifiedTiles(), d => d.Item.IsContainer);
        }

        [Fact]
        public void Explosion_AtTheEdgeOfTheMap_IsFine()
        {
            FillGround(TileType.Dirt);
            Explode(0, Floor);
            Explode(_map.TilesWide - 1, _map.TilesHigh - 1);
            Assert.True(IsAir(0, Floor));
        }

        [Fact]
        public void Fuse_StartsWhenItLands_AndLastsThreeSeconds()
        {
            FillGround(TileType.Stone);
            var bomb = new Bomb(Get(Items.Bomb), Middle(24, 10), Vector2.Zero);
            Run(bomb, 0.2f);
            Assert.Null(bomb.FuseLeft);

            while (bomb.FuseLeft == null) bomb.Update(Step, _map);
            Assert.Equal(3f, bomb.FuseLeft);
            Run(bomb, 2.9f);
            Assert.False(bomb.HasGoneOff);
            Assert.Equal(Floor * Size, bomb.GetRectangle().Bottom);
            Run(bomb, 0.2f);
            Assert.True(bomb.HasGoneOff);
        }

        [Fact]
        public void Bomb_FallsFromAWall_AndTheStickyOneStays()
        {
            FillGround(TileType.Stone);
            Fill(TileType.Stone, 28, 0, 28, Floor);
            var bomb = new Bomb(Get(Items.Bomb), Middle(26, 15), new Vector2(500, 0));
            var sticky = new Bomb(Get(Items.StickyBomb), Middle(26, 15), new Vector2(500, 0));
            Run(bomb, 1.5f);
            Run(sticky, 1.5f);

            Assert.Equal(Floor * Size, bomb.GetRectangle().Bottom);
            Assert.True(sticky.IsStuck);
            Assert.Equal(28 * Size, sticky.GetRectangle().Right);
            Assert.True(sticky.GetPosition().Y < 17 * Size);
            Assert.NotNull(sticky.FuseLeft);
        }

        [Fact]
        public void StickyBomb_StaysOnTheCeiling()
        {
            Fill(TileType.Stone, 0, 10, _map.TilesWide - 1, 10);
            var bomb = new Bomb(Get(Items.StickyBomb), Middle(24, 13), new Vector2(0, -500));
            Run(bomb, 1f);
            Assert.Equal(11 * Size, bomb.GetRectangle().Top);
            // The wick points down, away from the ceiling
            Assert.Equal(MathHelper.Pi, bomb.Rotation);
        }

        [Theory]
        [InlineData(Items.Bomb)]
        [InlineData(Items.StickyBomb)]
        public void Bomb_FallsAgain_WhenWhatHeldItIsGone(Items item)
        {
            FillGround(TileType.Stone);
            _map.SetTile(_map.GetTileAt(24, 20), (int)TileType.Dirt);
            var bomb = new Bomb(Get(item), Middle(24, 18), Vector2.Zero);
            Run(bomb, 1f);
            Assert.Equal(20 * Size, bomb.GetRectangle().Bottom);

            _map.SetTileAsAir(_map.GetTileAt(24, 20));
            Run(bomb, 1.5f);
            Assert.Equal(Floor * Size, bomb.GetRectangle().Bottom);
            // It doesn't start over
            Assert.True(bomb.FuseLeft < 1.5f);
        }

        [Theory]
        [InlineData(Items.Bomb)]
        [InlineData(Items.StickyBomb)]
        public void Platform_HoldsBombs(Items item)
        {
            _map.SetTile(_map.GetTileAt(24, 20), (int)TileType.WoodenPlatform);
            var bomb = new Bomb(Get(item), Middle(24, 18), Vector2.Zero);
            Run(bomb, 1.5f);
            Assert.Equal(20 * Size, bomb.GetRectangle().Bottom);
        }

        [Fact]
        public void Wick_GetsShorter()
        {
            FillGround(TileType.Stone);
            var bomb = new Bomb(Get(Items.Bomb), Middle(24, Floor - 1), Vector2.Zero);
            var lengths = new List<int>();
            while (!bomb.HasGoneOff)
            {
                lengths.Add(bomb.GetFrame() / 2);
                bomb.Update(Step, _map);
            }
            Assert.Equal(new[] { 0, 1, 2 }, lengths.Distinct());
        }

        [Fact]
        public void ThrownBomb_GoesOffOnce_AndHurtsThePlayerNearIt()
        {
            FillGround(TileType.Stone);
            _bombs.Throw(Get(Items.Bomb), _player.GetPosition() + new Vector2(8, 200));
            for (int i = 0; i < 60 * 5; i++) _bombs.Update(Step);

            Assert.Single(_explosions);
            Assert.Empty(_bombs.Thrown);
            Assert.InRange(_player.Health, 1, _player.MaxHealth - 20);
            Assert.True(_player.velocity.Y < 0);
        }

        [Fact]
        public void Blast_IsWeakerFurtherAway_AndBehindBlocks()
        {
            float power = Get(Items.Bomb).Explosive.Power;
            float near = Blast.GetForce(_map, Middle(20, 20), Middle(22, 20), power);
            float far = Blast.GetForce(_map, Middle(20, 20), Middle(25, 20), power);
            Assert.True(power > near && near > far && far > 0);
            Assert.Equal(0, Blast.GetForce(_map, Middle(20, 20), Middle(30, 20), power));

            Fill(TileType.Stone, 22, 15, 23, 25);
            Assert.True(Blast.GetForce(_map, Middle(20, 20), Middle(25, 20), power) < far);
        }

        [Fact]
        public void Bomb_IsThrownOncePerClick_AndUsedUp()
        {
            var actions = new PlayerActions(_map, _player, new ProjectileManager(_map, _player, _mobs), _bombs);
            _player.ActionBar[0] = new InventoryItem(Get(Items.Bomb), 2);
            var cursor = new MapCursor(_map, Middle(40, 5));

            actions.UseItem(cursor, 0, false, isClick: true);
            _player.UseCooldown = 0;
            actions.UseItem(cursor, 0, false, isClick: false);

            Assert.Single(_bombs.Thrown);
            Assert.Equal(1, _player.ActionBar[0].Quantity);
        }

        [Fact]
        public void Explosion_FlashesAndEnds()
        {
            var explosions = new ExplosionManager(null, new Random(1));
            explosions.Add(Middle(5, 6), Get(Items.Bomb).Explosive);
            Assert.Equal((5, 6), explosions.GetLights().Select(l => (l.X, l.Y)).Single());

            for (float time = 0; time < ExplosionManager.Duration + 0.1f; time += 1 / 60f) explosions.Update(Step);
            Assert.Equal(0, explosions.Count);
        }

        private void FillFrom(int x, int y, Items bomb) => _map.Fill(Middle(x, y), Get(bomb).Explosive);

        private int Count(TileType type) => Enumerable.Range(0, _map.TilesHigh).Sum(y => Enumerable.Range(0, _map.TilesWide).Count(x => _map.GetTileAt(x, y).TileId == (int)type));

        private int CountWater() => Enumerable.Range(0, _map.TilesHigh).Sum(y => Enumerable.Range(0, _map.TilesWide).Sum(x => _map.GetTileAt(x, y).Water));

        [Theory]
        [InlineData(Items.DirtBomb, TileType.Dirt)]
        [InlineData(Items.StoneBomb, TileType.Stone)]
        [InlineData(Items.StickyDirtBomb, TileType.Dirt)]
        [InlineData(Items.StickyStoneBomb, TileType.Stone)]
        public void BlockBomb_FillsTheSpaceAround(Items bomb, TileType type)
        {
            FillGround(TileType.Granite);
            FillFrom(24, Floor - 1, bomb);

            Assert.Equal(20, Count(type));
            Assert.Equal((int)type, _map.GetTileAt(24, Floor - 1).TileId);
            // A mound, smaller than the crater of a bomb in dirt
            Assert.True(IsAir(24, Floor - 6) && IsAir(19, Floor - 1) && IsAir(29, Floor - 1));
            Assert.Empty(_map.UpdateModifiedTiles());
        }

        [Fact]
        public void WaterBomb_MakesTwentyTilesOfWater()
        {
            FillGround(TileType.Granite);
            FillFrom(24, Floor - 1, Items.WaterBomb);
            Assert.Equal(20 * WaterManager.Full, CountWater());
        }

        [Fact]
        public void BlocksThatDoNotFit_AreDropped_AndStayInsideTheWalls()
        {
            Fill(TileType.Granite, 0, 0, _map.TilesWide - 1, _map.TilesHigh - 1);
            for (int x = 20; x < 25; x++) _map.SetTileAsAir(_map.GetTileAt(x, 20));
            for (int x = 20; x < 25; x++) _map.SetTileAsAir(_map.GetTileAt(x, 22)); // behind a wall
            FillFrom(22, 20, Items.DirtBomb);

            Assert.Equal(5, Count(TileType.Dirt));
            Assert.True(IsAir(22, 22));
            Assert.Equal(15, _map.UpdateModifiedTiles().Where(d => d.Item.Id == (int)Items.Dirt).Sum(d => d.Quantity));
        }

        [Fact]
        public void BlockBomb_LeavesOutWhoStandsThereAndPlacedItems()
        {
            FillGround(TileType.Granite);
            var someone = new Rectangle(20 * Size, (Floor - 3) * Size, Size, 3 * Size);
            _map.falling.IsAreaInUse = area => area.Intersects(someone);
            var torch = _map.GetTileAt(23, Floor - 1);
            Assert.True(_map.PlaceItem(torch.ChunkId, torch.GlobalId, Get(Items.Torch)));
            FillFrom(22, Floor - 1, Items.StoneBomb);

            Assert.Equal(20, Count(TileType.Stone));
            Assert.NotNull(torch.PlacedItem);
            for (int y = Floor - 3; y < Floor; y++) Assert.True(IsAir(20, y));
        }

        [Fact]
        public void BombThatCreates_HurtsNobody()
        {
            FillGround(TileType.Granite);
            _bombs.Throw(Get(Items.DirtBomb), _player.GetPosition() + new Vector2(8, 200));
            for (int i = 0; i < 60 * 5; i++) _bombs.Update(Step);

            Assert.Single(_explosions);
            Assert.Equal(20, Count(TileType.Dirt));
            Assert.Equal(_player.MaxHealth, _player.Health);
        }

        [Fact]
        public void BombsThatCreate_GiveMoreThanTheyCost()
        {
            var recipes = new CraftingManager().Recipes;
            var bombs = Global.ReferenceItems.Where(item => item.Explosive?.Creates != null).ToList();
            Assert.Equal(5, bombs.Count);
            foreach (var bomb in bombs)
            {
                var recipe = recipes.Single(r => r.OutputItemId == bomb.Id);
                if (bomb.Explosive.Sticks)
                {
                    // Made from the one that doesn't stick, and creates as much
                    var plain = bombs.Single(b => b.Explosive.Creates == bomb.Explosive.Creates && !b.Explosive.Sticks);
                    Assert.Equal(new[] { plain.Id, (int)Items.Gel }, recipe.Ingredients.Select(i => i.ItemId));
                    Assert.Equal(plain.Explosive.Amount, bomb.Explosive.Amount);
                    continue;
                }
                var material = recipe.Ingredients.Single(i => i.ItemId != (int)Items.Bomb);
                Assert.True(bomb.Explosive.Amount * recipe.OutputQuantity > material.Quantity, bomb.Name);
            }
        }

        [Theory]
        [InlineData(Items.StickyDirtBomb, TileType.Dirt)]
        [InlineData(Items.StickyStoneBomb, TileType.Stone)]
        public void StickyBlockBomb_BuildsOutFromTheCeiling(Items item, TileType type)
        {
            Fill(TileType.Granite, 0, 10, _map.TilesWide - 1, 10);
            _player.Teleport(new Vector2(24, 15) * Size);
            _bombs.Throw(Get(item), _player.GetPosition() - new Vector2(0, 200));
            for (int i = 0; i < 60 * 5; i++) _bombs.Update(Step);

            Assert.InRange(Assert.Single(_explosions).Y, 11 * Size, 12 * Size);
            Assert.Equal(20, Count(type));
            // It hangs from the ceiling, and nothing went through it
            Assert.Contains(Enumerable.Range(0, _map.TilesWide), x => _map.GetTileAt(x, 11).TileId == (int)type);
            Assert.All(Enumerable.Range(0, _map.TilesWide), x => Assert.True(IsAir(x, 9)));
        }

        [Fact]
        public void WaterBomb_GivesTheEmptyBucketBack()
        {
            var crafting = new CraftingManager();
            _player.AddItem(Get(Items.WaterBucket), 1);
            _player.AddItem(Get(Items.Bomb), 1);
            Assert.True(crafting.Craft(_player, crafting.Recipes.Single(r => r.OutputItemId == (int)Items.WaterBomb)));

            Assert.Equal(1, crafting.GetTotalItemQuantity(_player, (int)Items.WaterBomb));
            Assert.Equal(1, crafting.GetTotalItemQuantity(_player, (int)Items.IronBucket));
            Assert.Equal(0, crafting.GetTotalItemQuantity(_player, (int)Items.WaterBucket));
        }

        [Fact]
        public void ExplosiveThatCreatesNoBlock_IsReported() =>
            Assert.Throws<InvalidDataException>(() => DataLoader.ParseItems("""[{ "Id": 0, "Name": "Dud", "Explosive": { "Power": 1, "Creates": "TallGrass", "Amount": 5 } }]"""));

        [Fact]
        public void ExplosiveWithoutPower_IsReported() =>
            Assert.Throws<InvalidDataException>(() => DataLoader.ParseItems("""[{ "Id": 0, "Name": "Dud", "Explosive": { "Damage": 1 } }]"""));
    }
}
