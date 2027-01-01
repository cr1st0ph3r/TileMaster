using Microsoft.Xna.Framework;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.Model;
using TileMaster.WorldGeneration;
using Xunit;
using Xunit.Abstractions;

namespace TileMaster.Test
{
    /// <summary>The secret doors, and the rooms behind them in new dungeons.</summary>
    public class SecretDoorTests
    {
        private const int Floor = 20;
        private const int DoorX = 23;
        private const int DoorTop = Floor - 3;

        private readonly ITestOutputHelper _output;

        public SecretDoorTests(ITestOutputHelper output) => _output = output;

        private static Item Door => Global.ReferenceItems[(int)Items.SecretDoor];

        /// <summary>A tunnel of dungeon brick, 3 tiles high, that is closed by the door.</summary>
        private static Map.Map CreateTunnel()
        {
            var map = TestHelper.CreateTestMap(2, 2, groundLevel: -100);
            foreach (var tile in map.Chunks.SelectMany(chunk => chunk.Tiles))
            {
                if (tile.Y < DoorTop || tile.Y >= Floor || tile.X is 5 or 45) map.SetTile(tile, (int)TileType.DungeonBrick);
            }
            var target = map.GetTileAt(DoorX, DoorTop);
            Assert.True(map.PlaceItem(target.ChunkId, target.GlobalId, Door));
            return map;
        }

        private static bool IsClosed(Map.Map map, Point door) =>
            Assert.Single(Enumerable.Range(0, 3).Select(down => map.GetTileAt(door.X, door.Y + down).IsOccupied).Distinct());

        [Theory]
        [InlineData(4321, 48, 24)]
        [InlineData(201, 48, 24)]
        [InlineData(99, 48, 24)]
        public void NewDungeons_HaveRoomsBehindThem_ThatTheirLeverOpens(int seed, int width, int height)
        {
            TestHelper.Initialize();
            var world = WorldGenerator.Generate(
                new WorldGenContext(seed, width * Global.ChunkSize, height * Global.ChunkSize, Global.GroundLevel, Global.RockLevel), WorldGenerator.CreateDefaultPasses());
            var map = TestHelper.CreateTestMap(width, height, Global.GroundLevel);
            map.TracksChanges = false;
            for (int x = 0; x < world.Width; x++)
                for (int y = 0; y < world.Height; y++)
                    if (world.Tiles[x, y] != (int)TileType.Air) map.SetTile(map.GetTileAt(x, y), world.Tiles[x, y]);
            TestHelper.CopyWalls(world, map);
            StructureGenerator.FurnishDungeons(map, new Random(seed), world.Dungeons);
            WorldDecorator.AddCaveSlopes(map, new Random(seed));
            WorldDecorator.HangCobwebs(map, new Random(seed));

            var levers = SecretDoorWirer.Generate(map, new Random(seed), world.Dungeons);
            var chests = TrapGenerator.TrapChests(map, new Random(seed));
            var traps = TrapGenerator.Generate(map, new Random(seed), world.Dungeons);

            var vaults = world.Dungeons.SelectMany(dungeon => dungeon.Vaults).ToList();
            Assert.NotEmpty(vaults);
            Assert.Equal(vaults, levers.Select(lever => lever.Vault));
            int others = 0;
            map.wiring.DartShot += (_, _) => others++;
            map.wiring.BoulderReleased += _ => others++;
            map.wiring.FuseLit += _ => others++;

            foreach (var (vault, lever, color) in levers)
            {
                _output.WriteLine($"{vault.Room.Prefab.Name} {vault.Room.Area} at the {vault.Host.Prefab.Name}, door {vault.Door}, lever {lever} {color}, in its room: {vault.Host.Area.Contains(lever)}");
                Assert.True(IsClosed(map, vault.Door));
                Assert.False(CanGetOut(map, vault));

                map.wiring.Pull(lever);
                Assert.All(vaults, other => Assert.Equal(other != vault, IsClosed(map, other.Door)));
                Assert.True(CanGetOut(map, vault));
                map.wiring.Pull(lever);

                var chest = map.GetTileAt(vault.Chest.X, vault.Chest.Y);
                var loot = map.containers.GetContainer(chest.ContainerId!.Value).Items.Values.Where(slot => slot != null).ToList();
                Assert.Contains(loot[0].ItemId, StructureGenerator.VaultTreasures.Select(item => (int)item));
                Assert.Contains(loot[1].ItemId, Global.LootTiers[^1].OneOf.Select(item => item.ItemId));
            }
            Assert.Equal(0, others);

            // And no plate opens them
            Assert.All(traps, trap =>
            {
                map.wiring.Signal(trap.Plate);
                Assert.All(vaults, vault => Assert.True(IsClosed(map, vault.Door)));
            });
            Assert.All(chests, trap =>
            {
                map.wiring.OpenChest(map.GetTileAt(trap.Chest.X, trap.Chest.Y));
                Assert.All(vaults, vault => Assert.True(IsClosed(map, vault.Door)));
            });
        }

        /// <summary>Whether something open leads from a vault to the room with its door.</summary>
        private static bool CanGetOut(Map.Map map, DungeonVault vault)
        {
            var start = new Point(vault.Room.Area.Center.X, vault.Room.Area.Bottom - 2);
            var seen = new HashSet<Point> { start };
            var queue = new Queue<Point>(seen);
            while (queue.TryDequeue(out var place))
            {
                foreach (var side in new[] { new Point(0, 1), new Point(0, -1), new Point(1, 0), new Point(-1, 0) })
                {
                    var next = place + side;
                    if (map.GetTileAt(next.X, next.Y).IsOccupied || !seen.Add(next)) continue;
                    if (vault.Host.Area.Contains(next) && next.X != vault.Door.X) return true;
                    queue.Enqueue(next);
                }
            }
            return false;
        }

        [Fact]
        public void RightClick_DoesNotOpenIt()
        {
            var map = CreateTunnel();
            var player = new Player();
            player.Teleport(new Vector2(DoorX - 3, DoorTop) * Global.TileSize);
            player.UpdateGridPosition(map);
            var actions = new PlayerActions(map, player, new ProjectileManager(map, player, new List<Mob>()), new BombManager(map, player, new List<Mob>()));

            Assert.Null(actions.Interact(new MapCursor(map, new Vector2(DoorX + 0.5f, DoorTop + 1.5f) * Global.TileSize)));

            Assert.True(IsClosed(map, new Point(DoorX, DoorTop)));
        }

        [Fact]
        public void Light_OnlyGetsThroughWhileItIsOpen_AndTheMapShowsAWall()
        {
            var map = CreateTunnel();
            var torch = new LightSource(DoorX - 2, DoorTop + 1, Global.ReferenceItems[(int)Items.Torch]);
            byte Shine()
            {
                map.tileShadeMgr.ComputeLighting(new Rectangle(0, 0, 64, 64), Layer.Caverns, 0, Color.Black, new[] { torch });
                return map.GetTileAt(DoorX + 2, DoorTop + 1).GetLight().R;
            }
            Assert.Equal(0, Shine());
            var explored = new ExploredMap();
            explored.Reset(64, 64);
            explored.Reveal(map, new Rectangle(0, 0, 64, 64));
            Assert.Equal(explored.GetColor(DoorX - 2, Floor), explored.GetColor(DoorX, DoorTop + 1));

            map.ToggleDoor(map.GetTileAt(DoorX, DoorTop));
            Assert.True(Shine() > 50);
        }

        /// <summary>The background is lit through walls, which would show the room and what is in it.</summary>
        [Fact]
        public void RoomBehindIt_StaysBlack_UntilItIsOpen_OrSomeoneShinesInside()
        {
            var map = CreateTunnel();
            foreach (var wall in map.Chunks.SelectMany(chunk => chunk.BackgroundTiles)) wall.TileId = (int)TileType.DungeonBrick;
            var inside = new Point(DoorX + 3, DoorTop + 1);
            // Above the tunnel, a cave of the same size without a door
            for (int x = DoorX - 3; x < DoorX + 10; x++)
                for (int y = DoorTop - 7; y < DoorTop - 4; y++) map.SetTile(map.GetTileAt(x, y), (int)TileType.Air);

            (int Room, int Cave) Shine(int x)
            {
                var torch = new LightSource(x, DoorTop + 1, Global.ReferenceItems[(int)Items.Torch]);
                map.tileShadeMgr.ComputeLighting(new Rectangle(0, 0, 64, 64), Layer.Caverns, 0, Color.Black, new[] { torch });
                return (map.GetBackgroundTileAt(inside.X, inside.Y).GetLight().R, map.GetBackgroundTileAt(DoorX, DoorTop - 6).GetLight().R);
            }

            // The tunnel in front of the door is a dead end too, so make it as big as a dungeon
            for (int x = 6; x < DoorX; x++)
                for (int y = 30; y < 50; y++) map.SetTile(map.GetTileAt(x, y), (int)TileType.Air);
            for (int y = Floor; y < 30; y++) map.SetTile(map.GetTileAt(8, y), (int)TileType.Air);

            var closed = Shine(DoorX - 2);
            Assert.Equal(0, closed.Room);
            Assert.True(closed.Cave > 20, "other caves can be seen through their walls");
            Assert.Equal(0, map.GetBackgroundTileAt(inside.X, DoorTop - 1).GetLight().R); // the edge, which is blended with it
            var explored = new ExploredMap();
            explored.Reset(64, 64);
            explored.Reveal(map, new Rectangle(0, 0, 64, 64));
            Assert.False(explored.IsExplored(inside.X, inside.Y));

            Assert.True(Shine(inside.X + 2).Room > 50);

            map.ToggleDoor(map.GetTileAt(DoorX, DoorTop));
            Assert.True(Shine(DoorX - 2).Room > 50);
        }

        [Fact]
        public void RoomBehindIt_IsSeen_WhenThereIsAnotherWayIn()
        {
            var map = CreateTunnel();
            // Through the floor at both sides, and around
            for (int x = DoorX - 4; x <= DoorX + 4; x++)
                for (int y = Floor; y < 50; y++)
                    if (y > 24 || x == DoorX - 4 || x == DoorX + 4) map.SetTile(map.GetTileAt(x, y), (int)TileType.Air);
            var torch = new LightSource(DoorX - 2, DoorTop + 1, Global.ReferenceItems[(int)Items.Torch]);

            map.tileShadeMgr.ComputeLighting(new Rectangle(0, 0, 64, 64), Layer.Caverns, 0, Color.Black, new[] { torch });

            Assert.True(map.GetBackgroundTileAt(DoorX + 2, DoorTop + 1).GetLight().R > 20);
        }

        [Theory]
        [InlineData(Items.BronzePickaxe, false)]
        [InlineData(Items.IronPickaxe, true)]
        public void ItIsAsToughAsTheWall(Items pickaxe, bool breaks)
        {
            var map = CreateTunnel();
            var dropped = TestHelper.Mine(map, map.GetTileAt(DoorX, DoorTop + 1), Global.ReferenceItems[(int)pickaxe]);
            Assert.Equal(breaks ? 1 : 0, dropped.Count(item => item.Id == Door.Id));
            Assert.Equal(!breaks, IsClosed(map, new Point(DoorX, DoorTop)));
        }

        [Fact]
        public void Bombs_DoNotBreakIt()
        {
            var map = CreateTunnel();
            map.Explode(new Vector2(DoorX - 1, DoorTop + 1.5f) * Global.TileSize, Global.ReferenceItems[(int)Items.Bomb].Explosive);
            Assert.True(IsClosed(map, new Point(DoorX, DoorTop)));
            Assert.Equal(Door, map.GetTileAt(DoorX, DoorTop).PlacedItem);
        }
    }
}
