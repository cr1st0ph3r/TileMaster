using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System.Reflection;
using System.Runtime.CompilerServices;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.Model;
using TileMaster.WorldGeneration;
using Xunit;

namespace TileMaster.Test
{
    public class LavaTests
    {
        private const int Full = WaterManager.Full;
        private const int Floor = 25;

        /// <summary>A map with a stone floor and walls at columns 4 and 11, up to 5 tiles high.</summary>
        private static Map.Map CreateBox()
        {
            var map = TestHelper.CreateTestMap();
            for (int x = 0; x < Global.MapWidth; x++) Put(map, x, Floor, TileType.Stone);
            for (int y = Floor - 5; y < Floor; y++)
            {
                Put(map, 4, y, TileType.Stone);
                Put(map, 11, y, TileType.Stone);
            }
            return map;
        }

        private static void Put(Map.Map map, int x, int y, TileType type) => map.SetTile(map.GetTileAt(x, y), (int)type);

        /// <summary>A player that can be updated without graphics.</summary>
        internal class TestPlayer : Player
        {
            public TestPlayer()
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                Texture = (Texture2D)RuntimeHelpers.GetUninitializedObject(typeof(Texture2D));
                GC.SuppressFinalize(Texture);
                typeof(Texture2D).GetField("width", flags).SetValue(Texture, 32);
                typeof(Texture2D).GetField("height", flags).SetValue(Texture, 48);
                var animations = new[] { "Idle", "Walk", "Jump", "Fall" }.ToDictionary(name => name, _ => new Animation(Texture, 1));
                typeof(Player).GetField("_animations", flags).SetValue(this, animations);
                _animationManager = new AnimationManager(animations["Idle"]);
            }
        }

        private static void Settle(Map.Map map)
        {
            for (int i = 0; i < 20000 && map.water.AwakeCount > 0; i++) map.water.Step();
            Assert.Equal(0, map.water.AwakeCount);
        }

        [Fact]
        public void Lava_FlowsLikeWater_AndStaysLava()
        {
            var map = CreateBox();
            for (int y = 10; y < 13; y++) Put(map, 7, y, TileType.Lava);

            Settle(map);

            for (int x = 5; x <= 10; x++)
            {
                Assert.InRange(map.GetTileAt(x, Floor - 1).Water, Full / 2 - 10, Full / 2 + 10);
                Assert.True(map.GetTileAt(x, Floor - 1).IsLava);
            }
            Assert.Equal(6, map.Chunks.Sum(chunk => chunk.Tiles.Count(tile => tile.IsLava)));
        }

        [Theory]
        [InlineData(TileType.Lava, TileType.Water)]
        [InlineData(TileType.Water, TileType.Lava)]
        public void LavaThatTouchesWater_TurnsToStone(TileType left, TileType right)
        {
            var map = CreateBox();
            Put(map, 5, Floor - 1, left);
            Put(map, 6, Floor - 1, right);

            Settle(map);

            Assert.Equal((int)TileType.Stone, map.GetTileAt(left == TileType.Lava ? 5 : 6, Floor - 1).TileId);
            Assert.DoesNotContain(map.Chunks.SelectMany(chunk => chunk.Tiles), tile => tile.IsLava);
            Assert.InRange(map.Chunks.Sum(chunk => chunk.Tiles.Sum(tile => tile.Water)), Full * 9 / 10, Full);
        }

        [Fact]
        public void LavaWhereSomethingStands_DoesNotTurnToStone()
        {
            var map = CreateBox();
            map.water.IsAreaInUse = area => area.Contains(new Point(5 * Global.TileSize, (Floor - 1) * Global.TileSize));
            Put(map, 5, Floor - 1, TileType.Lava);
            Put(map, 6, Floor - 1, TileType.Water);

            Settle(map);

            Assert.Equal((int)TileType.Air, map.GetTileAt(5, Floor - 1).TileId);
            Assert.False(map.GetTileAt(5, Floor - 1).IsLava);
        }

        [Fact]
        public void PlacingABlock_ReplacesTheLava()
        {
            var map = CreateBox();
            Put(map, 5, Floor - 1, TileType.Lava);
            Put(map, 5, Floor - 1, TileType.Stone);

            Assert.Equal(0, map.GetTileAt(5, Floor - 1).Water);
            Assert.False(map.GetTileAt(5, Floor - 1).IsLava);
        }

        [Fact]
        public void SaveAndLoad_KeepsLavaAndWaterApart()
        {
            var map = CreateBox();
            Put(map, 5, 5, TileType.Lava);
            Put(map, 8, 5, TileType.Water);
            map.GetTileAt(5, 5).Water = 1234;

            SaveDataManager.SaveGame(new WorldData { WorldWidth = Global.MapWidth, WorldHeight = Global.MapHeight },
                new Dictionary<int, Chunk> { { 1, map.GetChunk(1) } });
            var tiles = SaveDataManager.LoadChunk(1).Tiles;

            var lava = tiles[Map.Map.GlobalToLocalIndex(5, 5)];
            var water = tiles[Map.Map.GlobalToLocalIndex(8, 5)];
            Assert.Equal((1234, true), (lava.Water, lava.IsLava));
            Assert.Equal((Full, false), (water.Water, water.IsLava));
        }

        [Fact]
        public void Lava_LightsWhatIsAroundIt()
        {
            var map = CreateBox();
            Put(map, 7, Floor - 1, TileType.Lava);
            for (int x = 0; x < Global.MapWidth; x++)
                for (int y = 0; y < 8; y++) Put(map, x, y, TileType.Stone); // no sunlight

            map.tileShadeMgr.ComputeLighting(new Rectangle(0, 0, Global.MapWidth, Global.MapHeight), Layer.Underground, 0, Color.White);

            var near = map.GetTileAt(8, Floor - 1).GetLight();
            Assert.True(near.R > 200 && near.R > near.G && near.G > near.B, $"{near}");
        }

        [Fact]
        public void MovingLava_IsLitAgainOnlyAFewTimesASecond()
        {
            var map = CreateBox();
            var view = new Rectangle(0, 0, Global.MapWidth, Global.MapHeight);
            double lastPass = -1;
            // Whether an update starts a pass, which lights a tile that was painted black before
            bool IsLit(double seconds)
            {
                var tile = map.GetTileAt(7, 5);
                tile.SetColor(0, 0, 0);
                map.tileShadeMgr.Update(new GameTime(TimeSpan.FromSeconds(seconds), TimeSpan.Zero), Layer.Underground, view, Color.White);
                Assert.True(SpinWait.SpinUntil(() => !map.tileShadeMgr.IsUpdating, 5000));
                if (tile.GetLight().R == 0) return false;
                lastPass = seconds;
                return true;
            }
            Assert.True(IsLit(10));

            int passes = 0;
            for (int step = 1; step <= 30; step++)
            {
                map.water.SetWater(map.GetTileAt(6, Floor - 1), step % 2 * Full, lava: true);
                if (IsLit(10 + step / 30.0)) passes++;
            }
            Assert.InRange(passes, 3, 4);

            // The last change is never missed, and everything else is lit at once
            map.water.SetWater(map.GetTileAt(8, Floor - 1), Full, lava: true);
            Assert.True(IsLit(lastPass + TileShadeManager.LavaIntervalSeconds));
            Assert.False(IsLit(lastPass + 1));
            map.tileShadeMgr.MarkDirty();
            Assert.True(IsLit(lastPass + 0.01));
        }

        [Theory]
        [InlineData(TileType.Lava, true)]
        [InlineData(TileType.Water, false)]
        public void Lava_BurnsThePlayer(TileType liquid, bool burns)
        {
            var map = CreateBox();
            for (int x = 5; x <= 10; x++) Put(map, x, Floor - 1, liquid);
            var player = new TestPlayer();
            player.SetPosition(Vector2.Zero); // it has no size before
            player.SetPosition(new Vector2(7 * Global.TileSize, Floor * Global.TileSize - player.GetRectangle().Height));
            var frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0));

            player.Update(frame, map, new KeyboardState());
            Assert.Equal(burns ? player.MaxHealth - Entity.Entity.LavaDamage : player.MaxHealth, player.Health);

            // once for every time it is immune, not every frame
            for (int i = 0; i < 60; i++) player.Update(frame, map, new KeyboardState());
            Assert.Equal(burns ? player.MaxHealth - 2 * Entity.Entity.LavaDamage : player.MaxHealth, player.Health);
        }

        [Fact]
        public void Lava_BurnsMobs()
        {
            var previousState = Game._state;
            Game._state = GameState.Running;
            try
            {
                var map = CreateBox();
                for (int x = 5; x <= 10; x++) Put(map, x, Floor - 1, TileType.Lava);
                var mob = new Mob();
                mob.Load(null, Vector2.Zero, Data.DataLoader.LoadMobs(Data.DataLoader.LoadItems(null))[(int)Mobs.Slime]);
                mob.SetPosition(new Vector2(7 * Global.TileSize, Floor * Global.TileSize - mob.GetRectangle().Height));

                mob.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0)), map);

                Assert.Equal(Math.Max(0, mob.MaxHealth - Entity.Entity.LavaDamage), mob.Health);
            }
            finally
            {
                Game._state = previousState;
            }
        }

        [Fact]
        public void IsTouchingLava_FollowsTheSurface()
        {
            var map = CreateBox();
            map.water.SetWater(map.GetTileAt(5, Floor - 1), Full / 2, lava: true);
            int surface = Floor * Global.TileSize - Global.TileSize / 2;

            Assert.False(map.IsTouchingLava(new Rectangle(5 * Global.TileSize, surface - 10, 10, 10)));
            Assert.True(map.IsTouchingLava(new Rectangle(5 * Global.TileSize, surface - 9, 10, 10)));
            Assert.False(map.IsTouchingLava(new Rectangle(6 * Global.TileSize, surface - 9, 10, 10)));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        public void GeneratedWorld_HasLavaOnlyInTheDepths(int seed)
        {
            var world = WorldGenerator.Generate(
                new WorldGenContext(seed, 48 * Global.ChunkSize, 24 * Global.ChunkSize, Global.GroundLevel, Global.RockLevel),
                WorldGenerator.CreateDefaultPasses());
            int lava = 0;
            for (int x = 0; x < world.Width; x++)
            {
                for (int y = 0; y < world.Height; y++)
                {
                    if (!world.Lava[x, y]) continue;
                    lava++;
                    Assert.True(y >= world.LavaLevel, $"lava at row {y}, above {world.LavaLevel}");
                    Assert.True(world.Water[x, y] > 0);
                    Assert.Equal((int)TileType.Air, world.Tiles[x, y]);
                }
            }
            Assert.True(lava > 1000, $"{lava} tiles of lava");
        }
    }
}
