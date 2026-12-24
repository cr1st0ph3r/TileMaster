using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System.Reflection;
using System.Runtime.CompilerServices;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class DebuffTests : IDisposable
    {
        private const int GroundRow = 60;
        private const int Tile = 16;
        private const int PlayerHeight = 42;
        private const int Fps = 60;

        private readonly GameState _previousState = Game._state;
        private readonly int _previousGroundLevel = Global.GroundLevel;

        public DebuffTests()
        {
            Game._state = GameState.Running;
            Global.GroundLevel = GroundRow;
        }

        public void Dispose()
        {
            Game._state = _previousState;
            Global.GroundLevel = _previousGroundLevel;
        }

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
            var map = TestHelper.CreateTestMap(6, 4);
            for (int y = 0; y < Global.MapHeight; y++)
                for (int x = 0; x < Global.MapWidth; x++)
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
            if (frozen) player.AddDebuff(Debuff.Frozen, 10f);
            Run(player, map, 1f, key);
            return Math.Abs(player.GetPosition().X - 40 * Tile);
        }

        private static float JumpHeight(bool frozen)
        {
            var map = CreateMap();
            var player = new TestPlayer();
            if (frozen) player.AddDebuff(Debuff.Frozen, 10f);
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
            player.AddDebuff(Debuff.Frozen, 2f);

            Run(player, map, 1.8f);
            Assert.InRange(player.Debuffs[Debuff.Frozen], 0.1f, 0.3f);
            Run(player, map, 0.4f);
            Assert.Empty(player.Debuffs);

            float x = player.GetPosition().X;
            Run(player, map, 1f, Keys.D);
            Assert.Equal(WalkDistance(false, Keys.D), player.GetPosition().X - x, 5f);
        }

        [Fact]
        public void AddingItAgain_StartsItOver_ButNeverMakesItShorterOrStronger()
        {
            var player = new TestPlayer();
            player.AddDebuff(Debuff.Frozen, 4f);
            player.AddDebuff(Debuff.Frozen, 1f);
            Assert.Equal(4f, Assert.Single(player.Debuffs).Value);

            Run(player, CreateMap(), 2f);
            player.AddDebuff(Debuff.Frozen, 4f);
            Assert.Equal(4f, player.Debuffs[Debuff.Frozen]);
        }

        [Fact]
        public void Respawn_ClearsDebuffs()
        {
            var player = new TestPlayer();
            player.AddDebuff(Debuff.Frozen, 4f);
            player.Respawn();
            Assert.Empty(player.Debuffs);
        }

        [Theory]
        [InlineData(Mobs.IceSlime, true)]
        [InlineData(Mobs.Slime, false)]
        [InlineData(Mobs.SandSlime, false)]
        public void OnlyIceSlimes_FreezeThePlayer_WhenTheyHit(Mobs mob, bool freezes)
        {
            var reference = DataLoader.LoadMobs(DataLoader.LoadItems(null))[(int)mob];
            var player = new TestPlayer();
            var mobs = new MobManager(CreateMap(), player, null, new Random(1));
            mobs.Spawn(reference, player.GetPosition() + new Vector2(0, PlayerHeight - reference.HitboxHeight));

            mobs.Update(Frame(), Rectangle.Empty, new Rectangle(0, 0, 10000, 10000));

            Assert.Equal(player.MaxHealth - reference.AttackPower, player.Health);
            Assert.Equal(freezes, player.Debuffs.ContainsKey(Debuff.Frozen));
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

            Assert.Empty(player.Debuffs);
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
        public void EveryDebuff_HasAnEffect()
        {
            Assert.All(Enum.GetValues<Debuff>(), debuff => Assert.NotNull(DebuffEffect.For(debuff)));
        }
    }
}
