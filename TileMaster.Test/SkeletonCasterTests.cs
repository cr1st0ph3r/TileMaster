using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Model;
using TileMaster.UI;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>The spells of the skeletons that cast fire and ice. How they keep their distance is tested with the archer.</summary>
    public class SkeletonCasterTests
    {
        private const int Tile = 16;
        private const int GroundRow = 40;
        private const int CasterX = 20;
        private static readonly GameTime Frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60f));
        private static readonly Rectangle Everywhere = new Rectangle(-100000, -100000, 200000, 200000);

        private readonly Map.Map _map = TestHelper.CreateTestMap(5, 2);
        private readonly Player _player = new TestPlayer();
        private readonly MobManager _mobs;
        private readonly ProjectileManager _projectiles;
        private readonly List<Projectile> _cast = new List<Projectile>();
        private readonly List<Sound?> _hits = new List<Sound?>();

        public SkeletonCasterTests()
        {
            for (int x = 0; x < _map.TilesWide; x++) _map.SetTile(_map.GetTileAt(x, GroundRow), (int)TileType.DungeonBrick);
            _mobs = new MobManager(_map, _player, null, new Random(1));
            _projectiles = new ProjectileManager(_map, _player, _mobs.Mobs);
            _projectiles.Hit += bolt => _hits.Add(SoundManager.GetImpactSound(bolt.AmmunitionItem));
            _mobs.Thrown += _projectiles.Add;
            _mobs.Thrown += _cast.Add;
        }

        // Without graphics there is no texture to tell that it has one
        private class TestPlayer : Player
        {
            protected override bool HasHitbox => true;
        }

        private static ReferenceMob Get(Mobs type) => DataLoader.LoadMobs(Global.ReferenceItems)[(int)type];

        private Mob Place(ReferenceMob reference, int distance)
        {
            _player.SetPosition(Vector2.Zero); // it has no size before
            _player.SetPosition(new Vector2((CasterX + distance) * Tile, GroundRow * Tile - _player.GetRectangle().Height));
            return _mobs.Spawn(reference, new Vector2(CasterX * Tile, GroundRow * Tile - reference.HitboxHeight));
        }

        private void Run(float seconds)
        {
            for (int i = 0; i < seconds * 60; i++)
            {
                _mobs.Update(Frame, Everywhere, Everywhere);
                _projectiles.Update(Frame);
            }
        }

        [Theory]
        [InlineData(Mobs.SkeletonPyromancer, 14, Items.FireTome, Sound.FireHit)]
        [InlineData(Mobs.SkeletonPyromancer, -20, Items.FireTome, Sound.FireHit)]
        [InlineData(Mobs.SkeletonCryomancer, 14, Items.IceTome, Sound.IceHit)]
        [InlineData(Mobs.SkeletonCryomancer, 22, Items.IceTome, Sound.IceHit)]
        public void Bolts_FlyStraight_Shine_AndHit(Mobs type, int distance, Items tome, Sound sound)
        {
            var reference = Get(type);
            Place(reference, distance);
            Run(Mob.ThrowWindUp + 0.05f);

            var bolt = Assert.Single(_cast);
            Assert.Equal((int)tome, bolt.AmmunitionItem.Id);
            Assert.NotNull(bolt.GetLight());
            Vector2 velocity = bolt.velocity;
            Run(0.2f);
            Assert.Equal(velocity, bolt.velocity);
            Assert.Equal(reference.Throw.Speed, velocity.Length(), 0.5f);

            int before = _player.Health;
            for (int i = 0; i < 120 && _hits.Count == 0; i++) Run(0.001f);
            Assert.Equal(sound, Assert.Single(_hits));
            Assert.Equal(before - reference.Throw.Damage, _player.Health);
        }

        [Fact]
        public void IceBolts_AlwaysFreeze()
        {
            Place(Get(Mobs.SkeletonCryomancer), 14);
            for (int i = 0; i < 240 && _hits.Count == 0; i++) Run(0.001f);
            Assert.Contains(StatusEffect.Frozen, _player.Effects.Keys);
        }

        [Fact]
        public void FireBolts_SetThePlayerOnFire_HalfOfTheTime()
        {
            var fire = Global.ReferenceItems[(int)Items.FireTome];
            var random = new Random(1);
            int burning = 0;
            for (int i = 0; i < 200; i++)
            {
                var player = new TestPlayer();
                player.SetPosition(new Vector2(320, 320));
                var bolt = new Projectile(fire, new Vector2(300, 330), new Vector2(360, 0), 1000, 1, 1) { TargetPlayer = player, Random = random };
                for (int step = 0; step < 30 && bolt.IsActive; step++) bolt.Update(Frame, _map);
                Assert.True(player.Health < player.MaxHealth);
                if (player.IsBurning) burning++;
            }
            Assert.InRange(burning, 75, 125);
        }

        /// <summary>Right after a hit nothing hurts the player, and so nothing freezes them.</summary>
        [Fact]
        public void Bolts_GiveNoDebuff_WhileThePlayerIsImmune()
        {
            _player.SetPosition(new Vector2(320, 320));
            _player.TakeDamage(1, Vector2.Zero);
            var bolt = new Projectile(Global.ReferenceItems[(int)Items.IceTome], new Vector2(310, 330), new Vector2(400, 0), 1000, 10, 1) { TargetPlayer = _player };
            for (int step = 0; step < 10 && bolt.IsActive; step++) bolt.Update(Frame, _map);
            Assert.False(bolt.IsActive);
            Assert.Empty(_player.Effects);
        }

        [Theory]
        [InlineData(Mobs.SkeletonPyromancer)]
        [InlineData(Mobs.SkeletonCryomancer)]
        public void KeepTheirDistance_AndKeepCasting(Mobs type)
        {
            var reference = Get(type);
            var caster = Place(reference, 5);
            caster.SetPosition(caster.GetPosition() + new Vector2(20 * Tile, 0));
            _player.SetPosition(_player.GetPosition() + new Vector2(20 * Tile, 0));
            Run(8f);
            float distance = Math.Abs(caster.GetRectangle().Center.X - _player.GetRectangle().Center.X) / (float)Tile;
            Assert.InRange(distance, reference.Throw.KeepDistance - 1, reference.Throw.KeepDistance + 4);
            Assert.InRange(_cast.Count, 3, 4);
        }

        [Fact]
        public void OnlyFire_DoesNotBurnThePyromancer()
        {
            foreach (var type in new[] { Mobs.SkeletonPyromancer, Mobs.SkeletonCryomancer })
            {
                var caster = Place(Get(type), 14);
                caster.AddEffect(StatusEffect.Burning, 5);
                Assert.Equal(type == Mobs.SkeletonCryomancer, caster.IsBurning);
            }
        }

        [Fact]
        public void Almanac_TellsTheirSpells()
        {
            var fire = MobDetails.For(Get(Mobs.SkeletonPyromancer), Global.ReferenceItems, Difficulty.Normal, Age.Iron).Stats;
            Assert.Contains("Casts: Fire Bolt (14 damage)", fire);
            Assert.Contains(fire, line => line.StartsWith("Hits: 50% chance of ") && line.EndsWith(" for 3 s"));
            var ice = MobDetails.For(Get(Mobs.SkeletonCryomancer), Global.ReferenceItems, Difficulty.Normal, Age.Iron).Stats;
            Assert.Contains("Casts: Ice Bolt (12 damage)", ice);
        }

        [Theory]
        [InlineData("No Such Tome")]
        [InlineData("Torch")]
        public void WrongSpells_AreReported(string spell)
        {
            string json = $$"""[ { "Id": 0, "Name": "Mage", "Throw": { "Name": "Bolt", "Damage": 1, "Speed": 1, "Interval": 1, "MinDistance": 1, "MaxDistance": 2, "Spell": "{{spell}}" } } ]""";
            var error = Assert.Throws<InvalidDataException>(() => DataLoader.ParseMobs(json, Global.ReferenceItems));
            Assert.Contains(spell, error.Message);
        }
    }
}
