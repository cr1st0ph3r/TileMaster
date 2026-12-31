using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.Model;
using TileMaster.UI;
using TileMaster.WorldGeneration;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>The fight in the great hall, as it is built in new worlds. What all bosses do is tested with the giant slime.</summary>
    public class SkeletonKingTests : IDisposable
    {
        private const int Tile = 16;
        private const int HallX = 20;
        private const int HallY = 20;
        private static readonly GameTime Frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60f));
        private static readonly Rectangle Everywhere = new Rectangle(-100000, -100000, 200000, 200000);
        private static readonly Rectangle Hall = new Rectangle(HallX * Tile, HallY * Tile, DungeonPrefab.GreatHall.Width * Tile, DungeonPrefab.GreatHall.Height * Tile);
        private static readonly int Floor = (HallY + DungeonPrefab.GreatHall.Height - 1) * Tile;

        private readonly Map.Map _map = TestHelper.CreateTestMap(6, 5, -100);
        private readonly TestPlayer _player = new TestPlayer();
        private readonly List<ReferenceMob> _previousMobs = Global.ReferenceMobs;
        private readonly List<string> _messages = new List<string>();
        private readonly MobManager _mobs;
        private readonly ReferenceMob _king;
        private readonly Tile _throne;

        public SkeletonKingTests()
        {
            Global.ReferenceMobs = DataLoader.LoadMobs(Global.ReferenceItems);
            _king = Global.ReferenceMobs[(int)Mobs.SkeletonKing];

            // The hall with all of its ways out open, and room to fall behind each of them
            var rows = DungeonPrefab.GreatHall.Rows;
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    if ("#=v".Contains(rows[y][x])) _map.SetTile(_map.GetTileAt(HallX + x, HallY + y), (int)(rows[y][x] == '#' ? TileType.DungeonBrick : TileType.WoodenPlatform));
            int row = Array.FindIndex(rows, line => line.Contains('B'));
            _throne = _map.GetTileAt(HallX + rows[row].IndexOf('B'), HallY + row);
            Assert.True(_map.PlaceItem(_throne.ChunkId, _throne.GlobalId, Global.ReferenceItems[(int)Items.BoneThrone]));

            _map.Notified += (text, _, _) => _messages.Add(text);
            _player.SetPosition(Vector2.Zero); // it has no size before
            PlacePlayer(4);
            _mobs = new MobManager(_map, _player, null, new Random(1));
        }

        public void Dispose() => Global.ReferenceMobs = _previousMobs;

        // Without graphics there is no texture to tell that it has one
        private class TestPlayer : Player
        {
            protected override bool HasHitbox => true;
        }

        /// <param name="column">In the hall, like <paramref name="row"/>: what the player stands on.</param>
        private void PlacePlayer(int column, int row = 14)
        {
            _player.Teleport(new Vector2((HallX + column) * Tile, (HallY + row) * Tile - _player.GetRectangle().Height));
            _player.IsOnSolidBlock = true;
        }

        /// <summary>The player can be hurt again at once, at full health.</summary>
        private void Heal()
        {
            _player.Respawn(_player.GetPosition());
            _player.IsOnSolidBlock = true;
        }

        private static void Weaken(Mob mob) => mob.TakeDamage(mob.MaxHealth / 2 + mob.Defense, Vector2.Zero);

        private Mob Wake()
        {
            _mobs.Wake(_throne);
            return _mobs.Mobs.Single(mob => mob.IsBoss);
        }

        private List<(Item Item, int Quantity, Vector2 Position)> Run(float seconds, Action each = null)
        {
            var drops = new List<(Item, int, Vector2)>();
            for (int i = 0; i < seconds * 60; i++)
            {
                drops.AddRange(_mobs.Update(Frame, Everywhere, Everywhere));
                each?.Invoke();
            }
            return drops;
        }

        private bool RunUntil(Func<bool> isDone, float seconds)
        {
            for (int i = 0; i < seconds * 60 && !isDone(); i++) _mobs.Update(Frame, Everywhere, Everywhere);
            return isDone();
        }

        [Fact]
        public void IsABoss_TwiceAsTallAsItsGuards()
        {
            var guard = Global.ReferenceMobs[(int)Mobs.ArmoredSkeleton];
            Assert.True(_king.IsBoss);
            Assert.Null(_king.Spawn);
            Assert.Equal(guard.HitboxHeight * 2, _king.HitboxHeight);
            Assert.Equal((600, 32, 40, 12), (_king.Health, _king.AttackPower, _king.Charge.Damage, _king.Defense));
            // It doesn't fit through the ways out
            Assert.True(_king.HitboxHeight > DungeonOpening.Size * Tile);
        }

        [Fact]
        public void SleepsUntilThePlayerTouchesTheThrone()
        {
            var actions = new PlayerActions(_map, _player, new ProjectileManager(_map, _player, _mobs.Mobs), null);
            actions.ThroneTouched += _mobs.Wake;
            void Touch(int x, int y) => Assert.Null(actions.Interact(new MapCursor(_map, new Vector2((x + 0.5f) * Tile, (y + 0.5f) * Tile))));

            Run(20f);
            Assert.Empty(_mobs.Mobs);
            Assert.True(_map.IsPlacedItemActive(_throne));

            Touch(_throne.X + 3, _throne.Y + 4); // from too far away
            Assert.Empty(_mobs.Mobs);

            PlacePlayer(13);
            Touch(_throne.X + 3, _throne.Y + 4);
            var king = Assert.Single(_mobs.Mobs);
            Assert.Equal("Skeleton King", king.Name);
            Assert.Equal(Floor, king.GetRectangle().Bottom);
            Assert.False(_map.IsPlacedItemActive(_throne)); // it is empty now

            Touch(_throne.X, _throne.Y);
            Assert.Single(_mobs.Mobs);
        }

        [Fact]
        public void HurtsNobody_WhileItGetsUp()
        {
            PlacePlayer(17);
            Wake();
            Run(MobManager.WakeTime - 0.1f);
            Assert.Equal(_player.MaxHealth, _player.Health);
            Run(2f);
            Assert.True(_player.Health < _player.MaxHealth);
        }

        [Fact]
        public void DoesNotGetUp_WhileThereIsAnotherBoss()
        {
            _mobs.Spawn(Global.ReferenceMobs[(int)Mobs.GiantSlime], new Vector2((HallX + 4) * Tile, Floor - 80));
            _mobs.Wake(_throne);
            Assert.DoesNotContain(_mobs.Mobs, mob => mob.Name == "Skeleton King");
        }

        [Fact]
        public void DefeatOfThePlayer_PutsItBackOnTheThrone()
        {
            Wake();
            _mobs.Clear(); // what the game does when the player respawns
            Assert.True(_map.IsPlacedItemActive(_throne));
            Run(1f);
            Assert.NotNull(_throne.PlacedItem);
            Wake();
        }

        [Fact]
        public void Throne_IsGoneForGood_OnceItIsDefeated()
        {
            var king = Wake();
            king.TakeDamage(100000, Vector2.Zero);
            Run(0.1f);

            Assert.Empty(_mobs.Mobs);
            for (int x = 0; x < 4; x++)
                for (int y = 0; y < 5; y++)
                {
                    var tile = _map.GetTileAt(_throne.X + x, _throne.Y + y);
                    Assert.True(tile.PlacedItem == null && tile.MultiTileOffset == Point.Zero);
                }
            Assert.Equal(1, _player.Records.Defeated[(int)Mobs.SkeletonKing]);
            Assert.Equal(1, Achievement.All.Single(achievement => achievement.Id == "Regicide").GetProgress(_player));
        }

        [Fact]
        public void Throne_CrumblesLater_IfItsPartOfTheMapIsNotLoaded()
        {
            var king = Wake();
            king.TakeDamage(100000, Vector2.Zero);
            int index = _throne.ChunkId - 1;
            var chunk = _map.Chunks[index];
            _map.Chunks[index] = null;
            Run(0.1f);
            Assert.NotNull(_throne.PlacedItem);

            _map.Chunks[index] = chunk;
            Assert.False(_map.IsPlacedItemActive(_throne));
            _mobs.Wake(_throne);
            Assert.Empty(_mobs.Mobs);
            Run(0.1f);
            Assert.Null(_throne.PlacedItem);
        }

        [Fact]
        public void KingOfACommand_LeavesTheThroneAlone()
        {
            var other = _mobs.Spawn(_king, new Vector2((HallX + 4) * Tile, Floor - _king.HitboxHeight));
            Assert.True(_map.IsPlacedItemActive(_throne));
            other.TakeDamage(100000, Vector2.Zero);
            Run(0.1f);
            Assert.NotNull(_throne.PlacedItem);
        }

        [Fact]
        public void Throne_CannotBeBroken()
        {
            Assert.Empty(TestHelper.Mine(_map, _throne, Global.ReferenceItems[(int)Items.VoidPickaxe]));
            var strongest = Global.ReferenceItems.Where(item => item.Explosive is { Creates: null }).OrderBy(item => item.Explosive.Power).Last();
            for (int i = 0; i < 5; i++) _map.Explode(new Vector2((_throne.X + 2) * Tile, (_throne.Y + 3) * Tile), strongest.Explosive);
            Assert.NotNull(_throne.PlacedItem);
            Assert.All(Enumerable.Range(0, 4), x => Assert.NotEqual(x == 0, _map.GetTileAt(_throne.X + x, _throne.Y).MultiTileOffset != Point.Zero));
        }

        /// <summary>A king that stands where it is needed, and is ready to attack.</summary>
        private Mob PlaceKing(int column, float swingCooldown = 0f, float chargeCooldown = 1000f)
        {
            var king = _mobs.Spawn(_king, new Vector2((HallX + column) * Tile, Floor - _king.HitboxHeight));
            king.IsOnSolidBlock = true;
            king.SwingCooldown = swingCooldown;
            king.ChargeCooldown = chargeCooldown;
            return king;
        }

        [Theory]
        [InlineData(1)]
        [InlineData(-1)]
        public void Sword_ReachesFurtherThanItsBody_AfterAWarning(int side)
        {
            PlacePlayer(24);
            var player = _player.GetRectangle();
            var king = PlaceKing(24);
            // Two tiles between them
            king.Teleport(new Vector2(side > 0 ? player.Left - 2 * Tile - _king.HitboxWidth : player.Right + 2 * Tile, king.GetPosition().Y));
            Run(0.1f);
            Assert.Equal(MobAction.RaisingSword, king.Action);
            Run(_king.Swing.WindUp - 0.15f);
            Assert.Equal(_player.MaxHealth, _player.Health);
            Run(0.2f);
            Assert.Equal(MobAction.Swinging, king.Action);
            Assert.Equal(_player.MaxHealth - 32, _player.Health);
            Assert.False(king.GetRectangle().Intersects(player));
        }

        [Fact]
        public void Sword_Misses_IfThePlayerGetsAway()
        {
            PlacePlayer(24);
            var king = PlaceKing(20);
            Assert.True(RunUntil(() => king.Action == MobAction.RaisingSword, 1f));
            PlacePlayer(31);
            Run(_king.Swing.WindUp + MobSwing.Duration);
            Assert.Equal(_player.MaxHealth, _player.Health);
        }

        [Theory]
        [InlineData(30, 4)]
        [InlineData(4, 28)]
        public void Charge_HitsHarder_AndEndsAtTheWall_WithTheKingStunned(int playerColumn, int kingColumn)
        {
            PlacePlayer(playerColumn);
            var king = PlaceKing(kingColumn, chargeCooldown: 0f);
            float start = king.GetPosition().X;
            Run(_king.Charge.WindUp - 0.1f);
            Assert.Equal(MobAction.Bracing, king.Action);
            Assert.InRange(king.GetPosition().X, start - 4f, start + 4f);

            Assert.True(RunUntil(() => _player.Health < _player.MaxHealth, 2f));
            Assert.Equal(_player.MaxHealth - 40, _player.Health);
            Assert.Equal(MobAction.Charging, king.Action);

            Assert.True(RunUntil(() => king.Action == MobAction.Stunned, 2f));
            float wall = king.GetPosition().X;
            Heal();
            PlacePlayer(playerColumn > 18 ? 33 : 1); // against it
            Assert.True(king.GetRectangle().Intersects(_player.GetRectangle()));
            Run(_king.Charge.StunSeconds - 0.1f);
            Assert.Equal((MobAction.Stunned, wall, _player.MaxHealth), (king.Action, king.GetPosition().X, _player.Health));
            Run(0.3f);
            Assert.NotEqual(MobAction.Stunned, king.Action);
            Assert.True(_player.Health < _player.MaxHealth);
        }

        [Fact]
        public void Charge_PassesUnderAPlayerOnABalcony()
        {
            PlacePlayer(28);
            var king = PlaceKing(4, chargeCooldown: 0f);
            Run(0.1f);
            Assert.Equal(MobAction.Bracing, king.Action);
            PlacePlayer(28, 8);
            Assert.True(RunUntil(() => king.Action == MobAction.Stunned, 4f));
            Assert.Equal(_player.MaxHealth, _player.Health);
        }

        [Fact]
        public void ComesBackToCharge_EveryFewSeconds()
        {
            var king = Wake();
            var starts = new List<float>();
            bool wasBracing = false;
            float time = 0f;
            Run(60f, () =>
            {
                Heal();
                PlacePlayer(king.GetRectangle().Center.X > Hall.Center.X ? 3 : 32);
                time += 1 / 60f;
                if (king.Action == MobAction.Bracing && !wasBracing) starts.Add(time);
                wasBracing = king.Action == MobAction.Bracing;
            });
            Assert.InRange(starts.Count, 4, 7);
            Assert.All(starts.Zip(starts.Skip(1)), pair => Assert.InRange(pair.Second - pair.First, 8f, 14f));
        }

        [Fact]
        public void BelowHalfItsHealth_IsFaster_AndCallsForHelp()
        {
            _player.Equipment.Clear();
            var king = PlaceKing(16, swingCooldown: 1000f);
            Run(30f, Heal);
            Assert.Equal(king, Assert.Single(_mobs.Mobs));
            Assert.False(king.IsEnraged);
            float chargeSpeed = king.ChargeSpeed;

            Weaken(king);
            Assert.True(king.IsEnraged);
            Assert.True(king.ChargeSpeed > chargeSpeed * 1.2f);
            Run(0.1f);
            Assert.Single(_messages, text => text.Contains("burn"));

            var kinds = new HashSet<string>();
            for (int i = 0; i < 20; i++)
            {
                Run(_king.Summon.Interval + 5f, Heal); // it finishes an attack first
                var helpers = _mobs.Mobs.Where(mob => mob != king).ToList();
                Assert.InRange(helpers.Count, 1, 3);
                kinds.UnionWith(helpers.Select(mob => mob.Name));
                foreach (var mob in helpers.Take(2)) mob.TakeDamage(100000, Vector2.Zero);
            }
            Assert.Equal(new[] { "Armored Skeleton", "Skeleton Archer" }, kinds.OrderBy(name => name));
            Assert.Single(_messages, text => text.Contains("burn"));
        }

        [Fact]
        public void WalksFaster_WhenItIsEnraged()
        {
            float Walk(bool isEnraged)
            {
                _mobs.Clear();
                var king = PlaceKing(3, swingCooldown: 1000f);
                if (isEnraged) Weaken(king);
                PlacePlayer(32);
                float start = king.GetPosition().X;
                Run(2f);
                return king.GetPosition().X - start;
            }
            Assert.InRange(Walk(true) / Walk(false), 1.3f, 1.4f);
        }

        /// <summary>Wherever the player goes, also out of the hall, through the ways in the ceiling and in the floor too.</summary>
        [Theory]
        [InlineData(17, 2)]
        [InlineData(17, -1)]
        [InlineData(16, 5)]
        [InlineData(17, 17)]
        [InlineData(-6, 14)]
        [InlineData(40, 14)]
        [InlineData(-3, 8)]
        public void NeverLeavesTheHall(int column, int row)
        {
            var king = Wake();
            Weaken(king);
            foreach (int start in new[] { 2, 17, 30 })
            {
                king.Teleport(new Vector2((HallX + start) * Tile, Floor - _king.HitboxHeight));
                Run(40f, () =>
                {
                    Heal();
                    PlacePlayer(column, row);
                    foreach (var helper in _mobs.Mobs.Where(mob => mob != king)) helper.TakeDamage(100000, Vector2.Zero);
                    var bounds = king.GetRectangle();
                    Assert.True(Hall.Contains(bounds) && bounds.Bottom <= Floor, $"{bounds} is out of {Hall}");
                });
            }
        }

        /// <summary>No balcony is a safe place to shoot from.</summary>
        [Theory]
        [InlineData(3, 8)]
        [InlineData(32, 8)]
        [InlineData(17, 8)]
        [InlineData(10, 11)]
        [InlineData(17, 5)]
        [InlineData(17, 2)]
        public void ReachesThePlayer_OnEveryBalcony(int column, int row)
        {
            Wake();
            PlacePlayer(column, row);
            Assert.True(RunUntil(() => _player.Health < _player.MaxHealth, 45f));
        }

        [Fact]
        public void HitsOfThePlayer_HardlyPushIt()
        {
            var king = PlaceKing(16);
            king.TakeDamage(20, new Vector2(600f, -200f));
            Assert.InRange(king.velocity.X, 1f, 120f);
            Assert.Equal(king.MaxHealth - 8, king.Health);
        }

        [Fact]
        public void Leaves_WhatItShould()
        {
            _player.ReachAge(Age.Iron);
            const int Fights = 400;
            var found = new Dictionary<string, int>();
            for (int i = 0; i < Fights; i++)
            {
                PlaceKing(16).TakeDamage(100000, Vector2.Zero);
                var drops = _mobs.Update(Frame, Everywhere, Everywhere);
                Assert.InRange(drops.Where(drop => drop.Item.Name == "Iron Ore").Sum(drop => drop.Quantity), 5, 10);
                Assert.InRange(drops.Where(drop => drop.Item.Name == "Mana Potion").Sum(drop => drop.Quantity), 2, 3);
                foreach (var drop in drops) found[drop.Item.Name] = found.GetValueOrDefault(drop.Item.Name) + 1;
            }
            Assert.InRange(found["King's Greatsword"] / (float)Fights, 0.4f, 0.6f);
            Assert.InRange(found["Crown of the Skeleton King"] / (float)Fights, 0.17f, 0.33f);
        }

        [Fact]
        public void Greatsword_IsSlow_AndHitsHarderThanIron()
        {
            var sword = Global.ReferenceItems[(int)Items.KingsGreatsword];
            var iron = Global.ReferenceItems[(int)Items.IronSword];
            Assert.True(sword.WeaponDamage > iron.WeaponDamage && sword.UseTime > iron.UseTime && sword.SwingTime > iron.SwingTime);
            Assert.True(sword.WeaponDamage < Global.ReferenceItems[(int)Items.VoidSword].WeaponDamage);
        }

        [Theory]
        [InlineData(Mobs.ArmoredSkeleton, 6)]
        [InlineData(Mobs.SkeletonKing, 6)]
        [InlineData(Mobs.Zombie, 0)]
        public void Crown_ProtectsFromSkeletons(Mobs kind, int less)
        {
            var crown = Global.ReferenceItems[(int)Items.CrownOfTheSkeletonKing];
            var reference = Global.ReferenceMobs[(int)kind];
            _player.Equipment[0] = new InventoryItem(crown, 1);
            PlacePlayer(4);
            _mobs.Spawn(reference, new Vector2((HallX + 4) * Tile, Floor - reference.HitboxHeight));
            Run(0.05f);
            Assert.Equal(Math.Max(1, reference.AttackPower - less - crown.Defense), _player.MaxHealth - _player.Health);
            Assert.Contains("-6 damage from skeletons", BonusDetails.Describe(crown));
        }

        [Fact]
        public void Crown_AlsoProtectsFromArrows()
        {
            _player.Equipment[0] = new InventoryItem(Global.ReferenceItems[(int)Items.CrownOfTheSkeletonKing], 1);
            var shot = new List<Projectile>();
            _mobs.Thrown += shot.Add;
            var archer = Global.ReferenceMobs[(int)Mobs.SkeletonArcher];
            PlacePlayer(4);
            _mobs.Spawn(archer, new Vector2((HallX + 15) * Tile, Floor - archer.HitboxHeight));
            Assert.True(RunUntil(() => shot.Count > 0, 3f));
            Assert.Equal(archer.Throw.Damage - 6, shot[0].Damage);
        }

        [Fact]
        public void Almanac_TellsHowItFights()
        {
            var stats = MobDetails.For(_king, Global.ReferenceItems, Difficulty.Normal, Age.Iron).Stats;
            Assert.Contains("Found: asleep on a bone throne", stats);
            Assert.Contains("Charges (40 damage), but walls stun it", stats);
            Assert.Contains("Faster below 50% health", stats);
        }

        [Theory]
        [InlineData("\"Swing\": { \"Reach\": 0, \"Interval\": 1, \"WindUp\": 1 }", "Swing")]
        [InlineData("\"Charge\": { \"Damage\": 1, \"Speed\": 0, \"Interval\": 1, \"WindUp\": 1, \"StunSeconds\": 1 }", "Charge")]
        [InlineData("\"Rage\": { \"BelowHealth\": 1, \"SpeedFactor\": 2 }", "Rage")]
        [InlineData("\"Summon\": { \"Mobs\": [ \"A\" ], \"Interval\": 1, \"MaxAlive\": 1, \"OnlyEnraged\": true }", "OnlyEnraged")]
        public void MistakesInTheData_AreReported(string property, string expected)
        {
            var error = Assert.Throws<InvalidDataException>(() => DataLoader.ParseMobs($"[{{ \"Name\": \"A\", {property} }}]", Global.ReferenceItems));
            Assert.Contains(expected, error.Message);
        }

        /// <summary>The names of thrones refer to mobs, which are read after the items.</summary>
        [Fact]
        public void EveryThrone_HasABossThatExists()
        {
            Assert.All(Global.ReferenceItems.Where(item => item.InteractionType == InteractionType.Throne), item =>
            {
                Assert.True(Global.ReferenceMobs.Single(mob => mob.Name == item.Boss).IsBoss);
                Assert.True(item.IsUnbreakable);
            });
        }
    }
}
