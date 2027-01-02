using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>The stitched monster of the nightmares and his shock, the essence that nightmares leave, and what is made of it.</summary>
    public class StitchedMonsterTests : IDisposable
    {
        private const int Tile = 16;
        private const int GroundRow = 60;
        private const int PlayerX = 96;
        private static readonly GameTime Frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0));
        private static readonly Rectangle Everywhere = new Rectangle(-100000, -100000, 200000, 200000);
        private static readonly Rectangle Screen = new Rectangle(80 * Tile, 45 * Tile, 32 * Tile, 20 * Tile);
        private static readonly Rectangle Persistence = new Rectangle(50 * Tile, 25 * Tile, 92 * Tile, 60 * Tile);

        private readonly Map.Map _map = TestHelper.CreateTestMap(6, 4, 80);
        private readonly TestPlayer _player = new TestPlayer();
        private readonly MobManager _mobs;
        private readonly List<ReferenceMob> _all = DataLoader.LoadMobs(Global.ReferenceItems);
        private readonly List<string> _messages = new List<string>();
        private readonly List<ReferenceMob> _previousMobs = Global.ReferenceMobs;

        public StitchedMonsterTests()
        {
            for (int x = 0; x < _map.TilesWide; x++)
                for (int y = GroundRow; y < _map.TilesHigh; y++) _map.SetTile(_map.GetTileAt(x, y), (int)(y == GroundRow ? TileType.DirtWithGrass : TileType.Dirt));
            foreach (var chunk in _map.Chunks) foreach (var tile in chunk.Tiles) tile.SetColor(98, 98, 98);
            // Those that appear on their own are picked from here
            Global.ReferenceMobs = _all;
            _map.dayNight.TimeOfDay = 0.9f;
            _map.Notified += (message, _, _) => _messages.Add(message);
            _mobs = new MobManager(_map, _player, null, new Random(1));
            _player.SetPosition(Vector2.Zero); // it has no size before
            _player.SetPosition(new Vector2(PlayerX * Tile, GroundRow * Tile - _player.GetRectangle().Height));
        }

        public void Dispose() => Global.ReferenceMobs = _previousMobs;

        // Without graphics there is no texture to tell that it has one
        private class TestPlayer : Player
        {
            protected override bool HasHitbox => true;
            public int Shocks { get; private set; }

            public override void AddEffect(StatusEffect effect, float seconds)
            {
                if (effect == StatusEffect.Shocked) Shocks++;
                base.AddEffect(effect, seconds);
            }
        }

        private ReferenceMob Monster => _all[(int)Mobs.StitchedMonster];

        private Mob Place(int x) => _mobs.Spawn(Monster, new Vector2(x * Tile, GroundRow * Tile - Monster.HitboxHeight));

        private bool RunUntil(Func<bool> isDone, float seconds)
        {
            for (int i = 0; i < seconds * 60; i++)
            {
                _mobs.Update(Frame, Everywhere, Everywhere);
                if (isDone()) return true;
            }
            return false;
        }

        [Fact]
        public void He_OnlyAppearsDuringNightmares_OnTheSurface()
        {
            bool CanAppear() => Enumerable.Range(0, 30).Any(_ => _mobs.TryFindSpawnPosition(Monster, Screen, Persistence, out Vector2 _));

            Assert.False(CanAppear());
            _map.events.Start(WorldEvent.Nightmare);
            Assert.True(CanAppear());
            _map.GroundLevel = -50; // now these are caves
            Assert.False(CanAppear());
        }

        [Fact]
        public void He_ChargesAtThePlayer_AndWallsStunHim()
        {
            for (int y = GroundRow - 8; y < GroundRow; y++) _map.SetTile(_map.GetTileAt(PlayerX + 8, y), (int)TileType.Stone);
            var monster = Place(PlayerX - 12);
            monster.ChargeCooldown = 0;
            Assert.True(RunUntil(() => monster.Action == MobAction.Charging, 2f));
            int health = _player.Health;
            Assert.True(RunUntil(() => monster.Action == MobAction.Stunned, 3f));
            Assert.Equal(health - Monster.Charge.Damage, _player.Health);
        }

        [Fact]
        public void He_IsFaster_WhenBadlyHurt()
        {
            var monster = Place(PlayerX - 20);
            float speed = monster.ChargeSpeed;
            monster.TakeDamage(monster.MaxHealth / 2 + monster.Defense + 1, Vector2.Zero);
            Assert.True(monster.IsEnraged);
            Assert.Equal(speed * 1.5f, monster.ChargeSpeed, 0.1f);
            RunUntil(() => false, 0.1f);
            Assert.Contains("The eyes of the Stitched Monster burn!", _messages);
        }

        [Theory]
        [InlineData(false, 400, 600)]
        [InlineData(true, 1000, 1000)]
        public void Shock_AlwaysHitsWhoIsWet(bool isWet, int min, int max)
        {
            if (isWet) foreach (var chunk in _map.Chunks) foreach (var tile in chunk.Tiles.Where(tile => !tile.IsOccupied)) _map.water.SetWater(tile, WaterManager.Full, false);
            Assert.Equal(isWet, _player.IsTooWetToBurn(_map));
            var random = new Random(1);
            for (int i = 0; i < 1000; i++) Monster.HitDebuff.Apply(_player, _map, random);
            Assert.InRange(_player.Shocks, min, max);
        }

        [Fact]
        public void Shock_SlowsThePlayerDown()
        {
            _player.AddEffect(StatusEffect.Shocked, 1f);
            Assert.Equal(0.4f, _player.ActiveBonuses.SpeedFactor);
            Assert.Equal(0.5f, _player.JumpHeightFactor);
        }

        /// <summary>How much essence a thousand of them leave.</summary>
        private int CountEssence(Mobs kind)
        {
            for (int i = 0; i < 1000; i++) _mobs.Spawn(_all[(int)kind], new Vector2(20, 20) * Tile, holdsItem: false).TakeTrapDamage(10000, Vector2.Zero);
            int count = _mobs.Update(Frame, Everywhere, Everywhere).Where(drop => drop.Item.Id == (int)Items.NightmareEssence).Sum(drop => drop.Quantity);
            _mobs.Clear();
            return count;
        }

        [Fact]
        public void Enemies_LeaveEssence_OnlyDuringNightmares()
        {
            Assert.Equal(0, CountEssence(Mobs.Zombie));
            _map.events.Start(WorldEvent.Nightmare);
            Assert.InRange(CountEssence(Mobs.Zombie), 70, 130);
            Assert.Equal(0, CountEssence(Mobs.Snail));
            // These have it among their own drops, and don't get another chance
            Assert.InRange(CountEssence(Mobs.Witch), 250, 350);
            Assert.InRange(CountEssence(Mobs.StitchedMonster), 2800, 3200);
        }

        [Fact]
        public void Potion_BringsANightmare_AndIsKeptWhileOneIsOnItsWay()
        {
            _map.dayNight.TimeOfDay = 0.5f;
            _map.events.Update(1);
            var none = new List<Mob>();
            var actions = new PlayerActions(_map, _player, new ProjectileManager(_map, _player, none), new BombManager(_map, _player, none), new Random(1));
            _player.Inventory[0] = new InventoryItem(Global.ReferenceItems[(int)Items.NightmarePotion], 3);
            for (int i = 0; i < 2; i++)
            {
                _player.UseCooldown = 0;
                actions.UseFromSlot(_player.Inventory, 0);
            }
            Assert.Equal(2, _player.Inventory[0].Quantity);
            Assert.Equal(new[] { "The next dusk will bring a nightmare", "A nightmare is already on its way." }, _messages);
            _map.dayNight.TimeOfDay = 0.9f;
            _map.events.Update(1);
            Assert.Equal(WorldEvent.Nightmare, _map.events.Current);
        }

        private void HangDreamcatcher(int x)
        {
            var tile = _map.GetTileAt(x, GroundRow - 1);
            Assert.True(_map.PlaceItem(tile.ChunkId, tile.GlobalId, Global.ReferenceItems[(int)Items.Dreamcatcher]));
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(1)]
        public void Dreamcatcher_ReachesTheSameOnBothSides(int side)
        {
            HangDreamcatcher(PlayerX);
            Vector2 At(float tiles) => new Vector2(PlayerX + 0.5f + side * tiles, GroundRow - 0.5f) * Tile;
            Assert.True(_map.IsNearDreamcatcher(At(Map.Map.DreamcatcherRange - 0.1f)));
            Assert.False(_map.IsNearDreamcatcher(At(Map.Map.DreamcatcherRange + 0.1f)));
            Assert.False(_map.IsNearWarmth(At(0)));
        }

        [Fact]
        public void Dreamcatcher_KeepsEnemiesAway_AlsoInNightmares_ButNotCritters()
        {
            _map.events.Start(WorldEvent.Nightmare);
            int Count(MobType type)
            {
                int count = 0;
                for (int i = 0; i < 300; i++)
                {
                    _mobs.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(10)), Screen, Persistence);
                    count += _mobs.Mobs.Count(mob => mob.MobType == type);
                    _mobs.Clear();
                }
                return count;
            }
            Assert.True(Count(MobType.Enemy) > 0);
            _player.AddEffect(StatusEffect.Dreamless, 1f);
            Assert.Equal(0, Count(MobType.Enemy));
            Assert.True(Count(MobType.Critter) > 0);
        }
    }
}
