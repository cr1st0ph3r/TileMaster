using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System.Reflection;
using System.Runtime.CompilerServices;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class StatusEffectTests
    {
        private const int GroundRow = 60;
        private const int Tile = 16;
        private const int PlayerHeight = 42;
        private const int Fps = 60;

        private class TestPlayer : Player
        {
            public TestPlayer()
            {
                // Physics only needs the size of the texture, which can't be created without a graphics device
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                Texture = (Texture2D)RuntimeHelpers.GetUninitializedObject(typeof(Texture2D));
                GC.SuppressFinalize(Texture);
                typeof(Texture2D).GetField("width", flags)!.SetValue(Texture, 32);
                typeof(Texture2D).GetField("height", flags)!.SetValue(Texture, PlayerHeight);
                var animations = new[] { "Idle", "Walk", "Jump", "Fall" }.ToDictionary(name => name, _ => new Animation(Texture, 1));
                typeof(Player).GetField("_animations", flags)!.SetValue(this, animations);
                _animationManager = new AnimationManager(animations["Idle"]);
                SetPosition(new Vector2(40 * Tile, GroundRow * Tile - PlayerHeight));
            }
        }

        private static Map.Map CreateMap(TileType ground = TileType.Snow)
        {
            var map = TestHelper.CreateTestMap(6, 4, GroundRow);
            for (int y = 0; y < map.TilesHigh; y++)
                for (int x = 0; x < map.TilesWide; x++)
                {
                    var tile = map.GetTileAt(x, y);
                    if (y >= GroundRow)
                    {
                        tile.TileId = (int)ground;
                        tile.IsOccupied = tile.IsSolid = true;
                    }
                    tile.SetColor(255, 255, 255);
                }
            return map;
        }

        private static GameTime Frame(float seconds = 1f / Fps) => new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(seconds));

        private static void Run(Player player, Map.Map map, float seconds, params Keys[] keys)
        {
            for (int i = 0; i < seconds * Fps; i++) player.Update(Frame(), map, new KeyboardState(keys));
        }

        private static ReferenceMob IceSlime => DataLoader.LoadMobs(DataLoader.LoadItems(null))[(int)Mobs.IceSlime];

        private static float WalkDistance(bool frozen, Keys key)
        {
            var map = CreateMap();
            var player = new TestPlayer();
            if (frozen) player.AddEffect(StatusEffect.Frozen, 10f);
            Run(player, map, 1f, key);
            return Math.Abs(player.GetPosition().X - 40 * Tile);
        }

        private static float JumpHeight(bool frozen)
        {
            var map = CreateMap();
            var player = new TestPlayer();
            if (frozen) player.AddEffect(StatusEffect.Frozen, 10f);
            Run(player, map, 0.1f);
            float start = player.GetPosition().Y, highest = start;
            for (int i = 0; i < Fps; i++)
            {
                player.Update(Frame(), map, new KeyboardState(Keys.Space));
                highest = Math.Min(highest, player.GetPosition().Y);
            }
            return start - highest;
        }

        [Theory]
        [InlineData(Keys.A)]
        [InlineData(Keys.D)]
        public void Frozen_HalvesTheWalkingSpeed(Keys key)
        {
            Assert.InRange(WalkDistance(true, key) / WalkDistance(false, key), 0.45f, 0.52f);
        }

        [Fact]
        public void Frozen_HalvesTheHeightOfJumps_WhichStillReachABlock()
        {
            float frozen = JumpHeight(true);
            Assert.InRange(frozen / JumpHeight(false), 0.45f, 0.58f);
            Assert.True(frozen > Tile + 4, $"{frozen} px");
        }

        [Fact]
        public void Debuff_WearsOff_AlsoWhileStandingStill()
        {
            var map = CreateMap();
            var player = new TestPlayer();
            player.AddEffect(StatusEffect.Frozen, 2f);

            Run(player, map, 1.8f);
            Assert.InRange(player.Effects[StatusEffect.Frozen], 0.1f, 0.3f);
            Run(player, map, 0.4f);
            Assert.Empty(player.Effects);

            float x = player.GetPosition().X;
            Run(player, map, 1f, Keys.D);
            Assert.Equal(WalkDistance(false, Keys.D), player.GetPosition().X - x, 5f);
        }

        [Fact]
        public void AddingItAgain_StartsItOver_ButNeverMakesItShorterOrStronger()
        {
            var player = new TestPlayer();
            player.AddEffect(StatusEffect.Frozen, 4f);
            player.AddEffect(StatusEffect.Frozen, 1f);
            Assert.Equal(4f, Assert.Single(player.Effects).Value);

            Run(player, CreateMap(), 2f);
            player.AddEffect(StatusEffect.Frozen, 4f);
            Assert.Equal(4f, player.Effects[StatusEffect.Frozen]);
        }

        [Fact]
        public void Respawn_ClearsDebuffs()
        {
            var player = new TestPlayer();
            player.AddEffect(StatusEffect.Frozen, 4f);
            player.Respawn(Vector2.Zero);
            Assert.Empty(player.Effects);
        }

        [Theory]
        [InlineData(Mobs.IceSlime, true)]
        [InlineData(Mobs.FrozenZombie, true)]
        [InlineData(Mobs.EvilSnowman, true)]
        [InlineData(Mobs.QuartzGuardian, false)]
        [InlineData(Mobs.Zombie, false)]
        [InlineData(Mobs.Slime, false)]
        [InlineData(Mobs.SandSlime, false)]
        public void OnlyMobsOfTheTundra_FreezeThePlayer_WhenTheyHit(Mobs mob, bool freezes)
        {
            var reference = DataLoader.LoadMobs(DataLoader.LoadItems(null))[(int)mob];
            var player = new TestPlayer();
            var mobs = new MobManager(CreateMap(), player, null, new Random(1));
            mobs.Spawn(reference, player.GetPosition() + new Vector2(0, PlayerHeight - reference.HitboxHeight));

            mobs.Update(Frame(), Rectangle.Empty, new Rectangle(0, 0, 10000, 10000));

            Assert.Equal(player.MaxHealth - reference.AttackPower, player.Health);
            Assert.Equal(freezes, player.Effects.ContainsKey(StatusEffect.Frozen));
        }

        [Fact]
        public void SandSlime_BreaksTheArmor_For8Seconds_AfterItsFirstHit()
        {
            var items = DataLoader.LoadItems(null);
            var reference = DataLoader.LoadMobs(items)[(int)Mobs.SandSlime];
            var player = new TestPlayer();
            // The chest slot
            player.Equipment[1] = new InventoryItem(items.Single(item => item.Id == (int)Items.IronChestplate), 1);
            int defense = player.Defense;
            Assert.True(defense > 1);
            var mobs = new MobManager(CreateMap(), player, null, new Random(1));
            mobs.Spawn(reference, player.GetPosition() + new Vector2(0, PlayerHeight - reference.HitboxHeight));

            mobs.Update(Frame(), Rectangle.Empty, new Rectangle(0, 0, 10000, 10000));

            Assert.Equal(player.MaxHealth - (reference.AttackPower - defense), player.Health);
            Assert.Equal(8f, player.Effects[StatusEffect.BrokenArmor]);
            Assert.Equal(defense / 2, player.Defense);

            Run(player, CreateMap(), 8.1f);
            Assert.Equal(defense, player.Defense);
        }

        [Fact]
        public void BrokenArmor_HalvesTheDefenseOfPotionsToo_OnlyOnce_AndHitsHurtMore()
        {
            var player = new TestPlayer();
            player.AddEffect(StatusEffect.Ironskin, 20f);
            Assert.Equal(4, player.Defense);
            player.AddEffect(StatusEffect.BrokenArmor, 8f);
            player.AddEffect(StatusEffect.BrokenArmor, 8f);
            Assert.Equal(2, player.Defense);

            player.TakeDamage(10, Vector2.Zero);
            Assert.Equal(player.MaxHealth - 8, player.Health);
        }

        [Fact]
        public void IceSlime_DoesNotFreeze_WhileThePlayerIsImmune()
        {
            var reference = IceSlime;
            var player = new TestPlayer();
            player.TakeDamage(1, Vector2.Zero);
            var mobs = new MobManager(CreateMap(), player, null, new Random(1));
            mobs.Spawn(reference, player.GetPosition() + new Vector2(0, PlayerHeight - reference.HitboxHeight));

            mobs.Update(Frame(), Rectangle.Empty, new Rectangle(0, 0, 10000, 10000));

            Assert.Empty(player.Effects);
        }

        [Theory]
        [InlineData(TileType.Snow, true)]
        [InlineData(TileType.Ice, true)]
        [InlineData(TileType.Dirt, false)]
        [InlineData(TileType.Sand, false)]
        public void IceSlime_OnlyAppearsInTheTundraForest(TileType ground, bool appears)
        {
            var screen = new Rectangle(80 * Tile, 45 * Tile, 32 * Tile, 20 * Tile);
            var persistence = new Rectangle(50 * Tile, 25 * Tile, 92 * Tile, 60 * Tile);
            var map = CreateMap(ground);
            var reference = IceSlime;
            bool found = Enumerable.Range(0, 20).Any(seed =>
                new MobManager(map, null, null, new Random(seed)).TryFindSpawnPosition(reference, screen, persistence, out _));
            Assert.Equal(appears, found);
        }

        [Theory]
        [InlineData("\"Seconds\": 0, \"Type\": \"Frozen\"")]
        [InlineData("\"Type\": \"Frozen\"")]
        [InlineData("\"Seconds\": 4, \"Type\": \"Frosty\"")]
        public void InvalidDebuffs_AreReported(string debuff)
        {
            string json = $"[{{ \"Id\": 0, \"Name\": \"Test\", \"HitDebuff\": {{ {debuff} }} }}]";
            Assert.ThrowsAny<Exception>(() => DataLoader.ParseMobs(json, new List<Item>()));
        }

        [Fact]
        public void Swiftness_SpeedsUpWalking_AlsoWhileFrozen()
        {
            float Walk(params StatusEffect[] effects)
            {
                var player = new TestPlayer();
                foreach (var effect in effects) player.AddEffect(effect, 10f);
                Run(player, CreateMap(), 1f, Keys.D);
                return player.GetPosition().X - 40 * Tile;
            }

            Assert.InRange(Walk(StatusEffect.Swiftness) / Walk(), 1.2f, 1.3f);
            Assert.InRange(Walk(StatusEffect.Swiftness, StatusEffect.Frozen) / Walk(), 0.58f, 0.67f);
        }

        [Fact]
        public void Ironskin_AddsDefense_ButNotAgainstFalls()
        {
            var player = new TestPlayer();
            player.AddEffect(StatusEffect.Ironskin, 1f);
            Assert.Equal(4, player.Defense);
            player.TakeDamage(10, Vector2.Zero);
            Assert.Equal(player.MaxHealth - 6, player.Health);

            Run(player, CreateMap(), 1.1f);
            Assert.Equal(0, player.Defense);
        }

        [Fact]
        public void LavaWard_StopsLava_UntilItEnds()
        {
            var map = CreateMap();
            for (int x = 35; x < 46; x++)
                for (int y = GroundRow - 4; y < GroundRow; y++) map.water.SetWater(map.GetTileAt(x, y), WaterManager.Full, true);
            var player = new TestPlayer();
            player.AddEffect(StatusEffect.LavaWard, 1f);

            Run(player, map, 0.8f);
            Assert.Equal(player.MaxHealth, player.Health);
            Run(player, map, 0.4f);
            Assert.True(player.Health < player.MaxHealth);
        }

        [Fact]
        public void Glow_GivesLight_WithNothingInTheHand()
        {
            var player = new TestPlayer();
            Assert.Empty(player.GetLights());
            player.AddEffect(StatusEffect.Glow, 1f);
            Assert.Equal(1f, Assert.Single(player.GetLights()).Item.LightIntensity);
            Run(player, CreateMap(), 1.1f);
            Assert.Empty(player.GetLights());
        }

        [Theory]
        [InlineData(0.2f, "1")]
        [InlineData(59f, "59")]
        [InlineData(59.5f, "1:00")]
        [InlineData(124.1f, "2:05")]
        public void Bar_ShowsTheTimeLeft(float seconds, string expected)
        {
            Assert.Equal(expected, UI.EffectBar.FormatTime(seconds));
        }

        [Fact]
        public void Bar_WithEveryEffect_FitsBetweenTheWindows()
        {
            int free = UI.WindowLayout.Crafting(1366).X - UI.WindowLayout.Inventory(1366).X - UI.WindowLayout.SlotWindowWidth;
            Assert.InRange(UI.EffectBar.GetWidth(Enum.GetValues<StatusEffect>().Length), 1, free);
        }

        [Fact]
        public void Bar_PutsTheEffectsThatDontFit_InARowAbove()
        {
            Assert.Equal(UI.EffectBar.GetHeight(1), UI.EffectBar.GetHeight(6));
            Assert.Equal(new Point(0, 0), UI.EffectBar.GetBoxPosition(0, 6));
            Assert.Equal(new Point(0, 0), UI.EffectBar.GetBoxPosition(6, 7));
            Assert.Equal(new Point(0, UI.EffectBar.GetHeight(7) - UI.EffectBar.GetHeight(1)), UI.EffectBar.GetBoxPosition(0, 7));
        }

        [Fact]
        public void EveryEffect_HasRules()
        {
            Assert.All(Enum.GetValues<StatusEffect>(), effect => Assert.NotNull(StatusEffectRules.For(effect)));
        }
    }
}
