using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class DoorTests : IDisposable
    {
        private const int Tile = 16;
        private const int GroundRow = 60;
        private const int DoorX = 100;
        private const int DoorTop = GroundRow - 3;

        private static readonly Rectangle Screen = new Rectangle(80 * Tile, 45 * Tile, 40 * Tile, 20 * Tile);
        private static readonly Rectangle Persistence = new Rectangle(50 * Tile, 25 * Tile, 92 * Tile, 60 * Tile);

        private readonly GameState _previousState = Game._state;
        private readonly List<ReferenceMob> _previousMobs = Global.ReferenceMobs;
        private readonly Map.Map _map = TestHelper.CreateTestMap(6, 4);

        public DoorTests()
        {
            Game._state = GameState.Running;
            Global.ReferenceMobs = DataLoader.LoadMobs(DataLoader.LoadItems(null));
            foreach (var mob in Global.ReferenceMobs) mob.Spawn = null;
            for (int y = GroundRow; y < GroundRow + 4; y++)
                for (int x = 0; x < Global.MapWidth; x++) Set(x, y, TileType.Stone);
        }

        public void Dispose()
        {
            Game._state = _previousState;
            Global.ReferenceMobs = _previousMobs;
        }

        private class StillPlayer : Player
        {
            protected override bool HasHitbox => true;
        }

        private static Item Door => Global.ReferenceItems[(int)Items.WoodenDoor];

        private void Set(int x, int y, TileType type) => _map.SetTile(_map.GetTileAt(x, y), (int)type);

        private bool Place(int x, int y) => _map.PlaceItem(_map.GetTileAt(x, y).ChunkId, _map.GetTileAt(x, y).GlobalId, Door);

        private bool[] Closed => Enumerable.Range(DoorTop, 3).Select(y => _map.GetTileAt(DoorX, y).IsOccupied).ToArray();

        private static readonly bool[] AllClosed = { true, true, true };
        private static readonly bool[] AllOpen = { false, false, false };

        private static GameTime Frame => new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0));

        /// <summary>A cabin wall that goes up from the door, too high to jump over.</summary>
        private void BuildWallOverDoor()
        {
            for (int y = DoorTop - 12; y < DoorTop; y++) Set(DoorX, y, TileType.WoodenBlock);
        }

        private MobManager SpawnAtDoor(Mobs mob, bool fromRight, Difficulty difficulty, out Mob spawned)
        {
            var player = new StillPlayer { IsOnSolidBlock = true };
            player.SetPosition(new Vector2((DoorX + (fromRight ? -6 : 6)) * Tile, GroundRow * Tile - 42));
            var mobs = new MobManager(_map, player, null) { Difficulty = difficulty };
            var reference = Global.ReferenceMobs[(int)mob];
            spawned = mobs.Spawn(reference, new Vector2((DoorX + (fromRight ? 6 : -6)) * Tile, GroundRow * Tile - reference.HitboxHeight), holdsItem: false);
            return mobs;
        }

        private static bool IsThrough(Mob mob, bool fromRight) =>
            fromRight ? mob.GetRectangle().Right <= DoorX * Tile : mob.GetRectangle().Left >= (DoorX + 1) * Tile;

        /// <returns>Seconds until the mob got through the doorway, or null if it didn't.</returns>
        private float? RunUntilThrough(MobManager mobs, Mob mob, bool fromRight, int seconds)
        {
            for (int i = 0; i < seconds * 60; i++)
            {
                mobs.Update(Frame, Screen, Persistence);
                if (IsThrough(mob, fromRight)) return i / 60f;
            }
            return null;
        }

        [Fact]
        public void Door_IsMadeAtTheCraftingTableFromWood()
        {
            var player = new Player();
            player.AddItem(Global.ReferenceItems[(int)Items.Wood], 6);
            var crafting = new CraftingManager();

            var recipe = Assert.Single(crafting.GetAvailableRecipes(player, "Crafting Table"), r => r.Name == "Wooden Door");

            Assert.True(crafting.Craft(player, recipe));
            Assert.Equal((int)Items.WoodenDoor, player.ActionBar[0].Item.Id);
        }

        [Theory]
        [InlineData(DoorTop)]
        [InlineData(DoorTop + 1)]
        [InlineData(DoorTop + 2)]
        public void Door_StandsOnTheFloorWhereverTheDoorwayIsClicked_AndIsClosed(int row)
        {
            Assert.True(Place(DoorX, row));

            Assert.Equal(Items.WoodenDoor, (Items)_map.GetTileAt(DoorX, DoorTop).PlacedItem.Id);
            Assert.Equal(AllClosed, Closed);
            Assert.False(_map.GetTileAt(DoorX, DoorTop).IsSolid); // light passes
        }

        [Fact]
        public void Door_NeedsThreeFreeTilesAndAFloor()
        {
            Assert.False(Place(DoorX, DoorTop - 10));
            Set(DoorX, DoorTop, TileType.WoodenBlock);
            Assert.False(Place(DoorX, DoorTop + 1));
        }

        [Fact]
        public void Door_OpensAndCloses_FromAnyOfItsTiles()
        {
            Place(DoorX, DoorTop);

            Assert.True(_map.ToggleDoor(_map.GetTileAt(DoorX, DoorTop + 2)));
            Assert.Equal(AllOpen, Closed);
            Assert.True(_map.ToggleDoor(_map.GetTileAt(DoorX, DoorTop + 1)));
            Assert.Equal(AllClosed, Closed);
        }

        [Fact]
        public void Door_DoesNotCloseOnSomeone()
        {
            _map.falling.IsAreaInUse = area => area.Contains(DoorX * Tile + 5, GroundRow * Tile - 5);

            Assert.True(Place(DoorX, DoorTop));
            Assert.Equal(AllOpen, Closed);
            Assert.False(_map.ToggleDoor(_map.GetTileAt(DoorX, DoorTop)));
            Assert.Equal(AllOpen, Closed);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void MiningADoor_GivesItBackAndClearsTheWay(bool isClosed)
        {
            Place(DoorX, DoorTop);
            if (!isClosed) _map.ToggleDoor(_map.GetTileAt(DoorX, DoorTop));

            var dropped = TestHelper.Mine(_map, _map.GetTileAt(DoorX, DoorTop + 1), Global.ReferenceItems[(int)Items.Pickaxe]);

            Assert.Equal("Wooden Door", Assert.Single(dropped).Name);
            Assert.Equal(AllOpen, Closed);
            Assert.True(Place(DoorX, DoorTop));
        }

        [Fact]
        public void TallGrass_IsClearedByTheDoor_AndDoesNotGrowThroughIt()
        {
            Set(DoorX, GroundRow, TileType.DirtWithGrass);
            Set(DoorX, GroundRow - 1, TileType.TallGrass);
            Assert.True(Place(DoorX, DoorTop));

            for (int i = 0; i < 300; i++) _map.grass.GrowGrass(_map.GetTileAt(DoorX, GroundRow).ChunkId);

            Assert.Equal((int)TileType.Air, _map.GetTileAt(DoorX, GroundRow - 1).TileId);
            Assert.Equal(AllClosed, Closed);
        }

        [Theory]
        [InlineData(true, 30)] // the whole door in one chunk
        [InlineData(false, 30)]
        [InlineData(true, 33)] // from row 30 to 32, in two chunks
        public void Door_IsTheSameAfterReloading(bool isClosed, int ground)
        {
            var map = TestHelper.CreateTestMap();
            const int X = 10;
            int top = ground - 3;
            map.SetTile(map.GetTileAt(X, ground), (int)TileType.Stone);
            Assert.True(map.PlaceItem(1, map.GetTileAt(X, top).GlobalId, Door));
            if (!isClosed) map.ToggleDoor(map.GetTileAt(X, top));

            SaveDataManager.SaveGame(new WorldData { WorldWidth = 2, WorldHeight = 2 }, new Dictionary<int, Chunk> { { 1, map.Chunks[0] }, { 3, map.Chunks[2] } });

            for (int y = top; y < ground; y++)
            {
                var tile = SaveDataManager.LoadChunk(y < Global.ChunkSize ? 1 : 3).Tiles[y % Global.ChunkSize * Global.ChunkSize + X];
                Assert.Equal(isClosed, tile.IsOccupied);
                Assert.Equal(y == top, tile.PlacedItem?.IsDoor == true);
                Assert.Equal(new Point(0, top - y), tile.MultiTileOffset);
            }
        }

        public static TheoryData<Mobs, bool, Difficulty> Attackers()
        {
            var data = new TheoryData<Mobs, bool, Difficulty>();
            foreach (bool fromRight in new[] { false, true })
            {
                data.Add(Mobs.Zombie, fromRight, Difficulty.Peaceful);
                data.Add(Mobs.Zombie, fromRight, Difficulty.Easy);
                data.Add(Mobs.Zombie, fromRight, Difficulty.Normal);
                data.Add(Mobs.Slime, fromRight, Difficulty.Normal);
                data.Add(Mobs.Slime, fromRight, Difficulty.Hard);
            }
            return data;
        }

        [Theory]
        [MemberData(nameof(Attackers))]
        public void ClosedDoor_KeepsMobsOut_AndAnOpenOneDoesNot(Mobs mob, bool fromRight, Difficulty difficulty)
        {
            BuildWallOverDoor();
            Place(DoorX, DoorTop);
            var mobs = SpawnAtDoor(mob, fromRight, difficulty, out var spawned);

            Assert.Null(RunUntilThrough(mobs, spawned, fromRight, 20));
            Assert.Equal(AllClosed, Closed);

            _map.ToggleDoor(_map.GetTileAt(DoorX, DoorTop));
            Assert.NotNull(RunUntilThrough(mobs, spawned, fromRight, 15));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void OnHard_ZombiesDestroyTheClosedDoor(bool fromRight)
        {
            BuildWallOverDoor();
            Place(DoorX, DoorTop);
            var mobs = SpawnAtDoor(Mobs.Zombie, fromRight, Difficulty.Hard, out var zombie);

            float? seconds = RunUntilThrough(mobs, zombie, fromRight, 20);

            Assert.InRange(seconds ?? -1f, 7f, 14f); // eight blows, one per second, and the way there
            Assert.Null(_map.GetTileAt(DoorX, DoorTop).PlacedItem);
            Assert.Equal(AllOpen, Closed);
            Assert.True(Place(DoorX, DoorTop)); // nothing is left in the way
        }

        [Fact]
        public void OnHard_ZombiesLeaveOpenDoorsAlone()
        {
            Place(DoorX, DoorTop);
            _map.ToggleDoor(_map.GetTileAt(DoorX, DoorTop));
            var mobs = SpawnAtDoor(Mobs.Zombie, false, Difficulty.Hard, out var zombie);

            Assert.NotNull(RunUntilThrough(mobs, zombie, false, 10));
            Assert.NotNull(_map.GetTileAt(DoorX, DoorTop).PlacedItem);
            Assert.Equal(0, _map.GetTileAt(DoorX, DoorTop).MiningProgress);
        }

        [Fact]
        public void ClosedDoor_StopsThePlayersWay()
        {
            Place(DoorX, DoorTop);
            var player = new StillPlayer();
            player.SetPosition(new Vector2((DoorX - 2) * Tile, GroundRow * Tile - 42));
            player.UpdateGridPosition();
            bool CanWalkRight()
            {
                player.SetPosition(new Vector2(DoorX * Tile - player.GetRectangle().Width, GroundRow * Tile - 42));
                player.UpdateGridPosition();
                return Helper.InputHelper.HandleMovingRight(player, _map, new KeyboardState(Keys.D));
            }

            Assert.False(CanWalkRight());
            _map.ToggleDoor(_map.GetTileAt(DoorX, DoorTop));
            Assert.True(CanWalkRight());
        }
    }
}
