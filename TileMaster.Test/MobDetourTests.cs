using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.MobMovement;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>Mobs that can't get to the player go a few tiles away and come back, instead of waiting in one place.</summary>
    public class MobDetourTests : IDisposable
    {
        private const int GroundRow = 60;
        private const int Tile = 16;

        private readonly List<ReferenceMob> _previousMobs = Global.ReferenceMobs;

        public MobDetourTests()
        {
            Global.ReferenceMobs = DataLoader.LoadMobs(DataLoader.LoadItems(null));
        }

        public void Dispose()
        {
            Global.ReferenceMobs = _previousMobs;
        }

        private class StillPlayer : Player
        {
            protected override bool HasHitbox => true;
        }

        private static StillPlayer PlayerAt(int column, int groundRow)
        {
            var player = new StillPlayer { IsOnSolidBlock = true };
            player.SetPosition(new Vector2(column * Tile, groundRow * Tile - 42));
            return player;
        }

        private static Map.Map CreateMap()
        {
            var map = TestHelper.CreateTestMap(6, 4);
            for (int y = GroundRow; y < map.TilesHigh; y++)
                for (int x = 0; x < map.TilesWide; x++) SetGround(map, x, y);
            return map;
        }

        private static void SetGround(Map.Map map, int x, int y)
        {
            var tile = map.GetTileAt(x, y);
            tile.TileId = (int)TileType.Dirt;
            tile.IsOccupied = tile.IsSolid = true;
        }

        private static Mob Spawn(Map.Map map, Mobs mob, int column, Player target)
        {
            var reference = Global.ReferenceMobs[(int)mob];
            var spawned = new MobManager(map, target, null).Spawn(reference, new Vector2(column * Tile, GroundRow * Tile - reference.HitboxHeight));
            spawned.Target = target;
            return spawned;
        }

        private static float Column(Mob mob) => mob.GetPosition().X / Tile;

        /// <summary>Runs the mob, and returns how many times it started a detour, and how far from a column it got on them.</summary>
        private static (int Detours, float Farthest) Run(Mob mob, Map.Map map, float column, float seconds, int fps = 60)
        {
            int detours = 0;
            float farthest = 0f;
            bool was = mob.Movement.IsOnDetour;
            for (int i = 0; i < seconds * fps; i++)
            {
                mob.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / fps)), map);
                bool isOnDetour = mob.Movement.IsOnDetour;
                if (isOnDetour && !was) detours++;
                if (isOnDetour) farthest = Math.Max(farthest, Math.Abs(Column(mob) - column));
                was = isOnDetour;
            }
            return (detours, farthest);
        }

        [Theory]
        [InlineData(Mobs.Slime, 30)]
        [InlineData(Mobs.Slime, 240)]
        [InlineData(Mobs.RedSlime, 60)]
        [InlineData(Mobs.Zombie, 30)]
        [InlineData(Mobs.Zombie, 240)]
        public void AboveThePlayer_GoesAwayAndComesBack(Mobs kind, int fps)
        {
            var map = CreateMap();
            // In a cave under the mob
            var mob = Spawn(map, kind, 90, PlayerAt(90, GroundRow + 15));

            Assert.Equal(0, Run(mob, map, 90, Movement.StuckTime - 0.5f, fps).Detours);
            var (detours, farthest) = Run(mob, map, 90, 30, fps);

            Assert.True(detours >= 2, $"{detours} detours");
            Assert.InRange(farthest, Movement.MinDetourTiles - 1, Movement.MaxDetourTiles + 5);
        }

        [Theory]
        [InlineData(Mobs.Slime, false)]
        [InlineData(Mobs.Slime, true)]
        [InlineData(Mobs.Zombie, false)]
        [InlineData(Mobs.Zombie, true)]
        public void BehindAWallTooHigh_GoesAwayFromIt(Mobs kind, bool fromRight)
        {
            var map = CreateMap();
            for (int i = 1; i <= 12; i++) SetGround(map, 90, GroundRow - i);
            var mob = Spawn(map, kind, fromRight ? 93 : 86, PlayerAt(fromRight ? 70 : 110, GroundRow));

            var (detours, farthest) = Run(mob, map, 90, 30);

            Assert.True(detours >= 2, $"{detours} detours");
            Assert.True(farthest >= Movement.MinDetourTiles, $"only {farthest} tiles away");
            Assert.Equal(fromRight, Column(mob) > 90);
        }

        [Theory]
        [InlineData(Mobs.Slime)]
        [InlineData(Mobs.PurpleSlime)]
        [InlineData(Mobs.Zombie)]
        public void OnTheWay_MakesNoDetour(Mobs kind)
        {
            var map = CreateMap();
            var mob = Spawn(map, kind, 20, PlayerAt(180, GroundRow));

            Assert.Equal(0, Run(mob, map, 20, 12).Detours);
        }

        [Fact]
        public void TouchingThePlayer_MakesNoDetour()
        {
            var map = CreateMap();
            var mob = Spawn(map, Mobs.Zombie, 90, PlayerAt(90, GroundRow));

            Assert.Equal(0, Run(mob, map, 90, 10).Detours);
        }

        [Fact]
        public void LeavingAtDawn_MakesNoDetour()
        {
            var map = CreateMap();
            for (int i = 1; i <= 12; i++) SetGround(map, 90, GroundRow - i);
            var mob = Spawn(map, Mobs.Zombie, 86, PlayerAt(110, GroundRow));
            mob.IsRetreating = true;

            Assert.Equal(0, Run(mob, map, 90, 10).Detours);
        }
    }
}
