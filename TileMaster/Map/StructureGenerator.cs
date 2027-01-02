using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Model;

namespace TileMaster.Map
{
    /// <summary>
    /// Builds a few abandoned buildings on the surface and in the caves of new worlds. See <see cref="Structure"/> for their plans,
    /// and <see cref="HousePlanner"/> for those of the houses.
    /// </summary>
    public static class StructureGenerator
    {
        /// <summary>Columns of the map for each building, on average.</summary>
        private const int ColumnsPerStructure = 384;

        /// <summary>Tiles kept free on each side of the middle of the map, where new players appear.</summary>
        private const int SpawnClearing = 40;

        /// <summary>How far from the spawn the workshop can be, unless there is no place for it there.</summary>
        private const int WorkshopReach = 350;

        /// <summary>Tiles between two buildings, at least.</summary>
        private const int MinDistance = 80;

        /// <summary>Tiles on each side of a building where no trees grow, or their crowns would get into it.</summary>
        private const int TreeMargin = 12;

        private const int MapMargin = 10;

        /// <summary>The ground under a building may not vary more than this. It is only exceeded to get a workshop into the world.</summary>
        private const int MaxUnevenness = 2;
        private const int MaxWorkshopUnevenness = 12;

        /// <summary>The same for houses, which are wider and stand on a base of stone.</summary>
        private const int MaxHouseUnevenness = 4;

        /// <summary>Tiles on each side of a house where the ground may not be higher than its floor, except for a step. It would block the door.</summary>
        private const int HouseClearing = 4;

        /// <summary>How many of the buildings of the surface are ruins instead of houses, from 0 to 1.</summary>
        private const double RuinChance = 0.15;

        /// <summary>Houses designed for each place before settling for a cottage.</summary>
        private const int HouseAttempts = 4;

        /// <summary>How many of the blocks, and of the walls behind them, are missing, from 0 to 1.</summary>
        private const double BlockDecay = 0.2;
        private const double WallDecay = 0.3;

        /// <summary>Tiles of each layer of the caves for each building, on average.</summary>
        private const int TilesPerUndergroundStructure = 25000;

        /// <summary>Tiles between two buildings of the caves, at least: this many to the sides, or this many up or down.</summary>
        private const int UndergroundDistanceX = 50;
        private const int UndergroundDistanceY = 25;

        /// <summary>Random places tried for each building of the caves before giving up on it.</summary>
        private const int UndergroundAttempts = 1000;

        /// <summary>Columns of the caverns of the underworld for each building, on average.</summary>
        private const int ColumnsPerUnderworldStructure = 110;

        /// <summary>How far down from a random place in a cave its floor can be.</summary>
        private const int MaxDrop = 40;

        /// <summary>Tiles around a building of the caves without water, lava or loose blocks, which would get in.</summary>
        private const int UndergroundMargin = 2;

        /// <summary>How far below the floor of a building of the caves the ground can be. It is filled up.</summary>
        private const int MaxFoundation = 3;

        /// <summary>Tiles of ground over a building of the caves, at least.</summary>
        private const int MinCover = 10;

        /// <summary>Height of the entrance of the buildings of the caves.</summary>
        private const int EntranceHeight = 3;

        /// <summary>How many of the buildings of the caves have a light still burning, which is seen from afar, from 0 to 1.</summary>
        private const double LightChance = 0.6;

        /// <summary>How many of the lights of the dungeons are still burning, from 0 to 1. The rest of the places stay dark.</summary>
        private const double DungeonLightChance = 0.4;

        /// <summary>The lights they can have, all of them as likely.</summary>
        private static readonly Items[] Lights = { Items.Torch, Items.Lantern };

        /// <summary>What is hard to find elsewhere. Each chest behind a secret door has one of these, all of them as likely.</summary>
        public static readonly Items[] VaultTreasures =
        {
            Items.ArcaneTome, Items.FireTome, Items.IceTome, Items.SteelSword,
            Items.RingOfVigor, Items.RingOfMight, Items.RingOfSwiftness, Items.RingOfResilience, Items.RingOfPeace, Items.RingOfWar
        };

        /// <summary>The light stands at most this many tiles inside, so that it also lights the cave.</summary>
        private const int MaxLightDepth = 3;

        /// <summary>
        /// Builds the workshop and some other structures. Must be called when the map has all its chunks, before
        /// planting trees and making slopes.
        /// </summary>
        /// <returns>The buildings, with the tiles they cover. The last row is the floor.</returns>
        public static List<(Structure Structure, Rectangle Area)> Generate(Map map, Random random)
        {
            var surface = new int[map.TilesWide];
            for (int x = 0; x < surface.Length; x++) surface[x] = WorldDecorator.FindSurface(map, x);

            var built = new List<(Structure Structure, Rectangle Area)>();
            var workshop = HousePlanner.PlanWorkshop(random);
            for (int unevenness = MaxUnevenness; built.Count == 0 && unevenness <= MaxWorkshopUnevenness; unevenness += 2)
            {
                if (!TryBuild(map, random, workshop, surface, built, unevenness, WorkshopReach))
                {
                    TryBuild(map, random, workshop, surface, built, unevenness, map.TilesWide);
                }
            }

            for (int count = map.TilesWide / ColumnsPerStructure; count > 1; count--)
            {
                if (random.NextDouble() < RuinChance)
                {
                    TryBuild(map, random, Structure.Ruins[random.Next(Structure.Ruins.Length)], surface, built, MaxUnevenness, map.TilesWide);
                    continue;
                }
                bool isBuilt = false;
                for (int attempt = 0; attempt <= HouseAttempts && !isBuilt; attempt++)
                {
                    var house = HousePlanner.Plan(random, isSmall: attempt == HouseAttempts);
                    isBuilt = TryBuild(map, random, house, surface, built, MaxHouseUnevenness, map.TilesWide);
                }
            }
            return built;
        }

        /// <summary>The columns where nothing else may change the surface: those of the buildings and some around them.</summary>
        public static bool[] GetReservedColumns(IEnumerable<(Structure Structure, Rectangle Area)> built, int mapWidth)
        {
            var reserved = new bool[mapWidth];
            foreach (var (_, area) in built)
            {
                int last = Math.Min(reserved.Length, area.Right + TreeMargin);
                for (int x = Math.Max(0, area.Left - TreeMargin); x < last; x++) reserved[x] = true;
            }
            return reserved;
        }

        /// <summary>The areas of the buildings of the caves where nothing else may change the blocks, with their foundations.</summary>
        public static List<Rectangle> GetReservedAreas(IEnumerable<(Structure Structure, Rectangle Area)> built) =>
            built.Select(building =>
            {
                var area = building.Area;
                area.Height += MaxFoundation;
                area.Inflate(UndergroundMargin, UndergroundMargin);
                return area;
            }).ToList();

        /// <summary>Builds a structure at a random place, among all those that are good for it.</summary>
        /// <param name="reach">How far from the spawn it can be, in tiles.</param>
        private static bool TryBuild(Map map, Random random, Structure structure, int[] surface,
            List<(Structure Structure, Rectangle Area)> built, int unevenness, int reach)
        {
            int spawn = map.TilesWide / 2;
            var places = new List<Rectangle>();
            for (int left = MapMargin; left + structure.Width <= map.TilesWide - MapMargin; left++)
            {
                int right = left + structure.Width;
                if (right > spawn - SpawnClearing && left < spawn + SpawnClearing) continue;
                if (right < spawn - reach || left > spawn + reach) continue;
                if (built.Exists(other => left < other.Area.Right + MinDistance && right > other.Area.Left - MinDistance)) continue;
                if (FindFloor(map, surface, left, right, unevenness) is not int floor || floor < structure.Height) continue;
                if (structure.Walls != null && !IsClearOfHills(surface, left, right, floor)) continue;
                places.Add(new Rectangle(left, floor - structure.Height + 1, structure.Width, structure.Height));
            }
            if (places.Count == 0) return false;

            var area = places[random.Next(places.Count)];
            Build(map, structure, area.X, area.Y, random);
            built.Add((structure, area));
            return true;
        }

        /// <summary>Whether the ground next to a house is not in the way of its door.</summary>
        private static bool IsClearOfHills(int[] surface, int left, int right, int floor)
        {
            for (int distance = 1; distance <= HouseClearing; distance++)
            {
                if (surface[left - distance] < floor - 1 || surface[right - 1 + distance] < floor - 1) return false;
            }
            return true;
        }

        /// <summary>The highest row of the ground between two columns, or null if it is too uneven, under water or not natural soil.</summary>
        private static int? FindFloor(Map map, int[] surface, int left, int right, int unevenness)
        {
            int top = int.MaxValue, bottom = 0;
            for (int x = left; x < right; x++)
            {
                top = Math.Min(top, surface[x]);
                bottom = Math.Max(bottom, surface[x]);
                if (bottom - top > unevenness) return null;

                var ground = map.GetTileAt(x, surface[x]);
                if (ground == null || map.GetTileAt(x, surface[x] - 1)?.Water > 0) return null;
                // Not on the thin roof of a cave
                if (map.GetTileAt(x, surface[x] + 1)?.IsSolid != true || map.GetTileAt(x, surface[x] + 2)?.IsSolid != true) return null;
            }
            return top;
        }

        /// <summary>
        /// Builds structures with chests in the caves, each with its entrance at the floor of one. There are some in each layer.
        /// Must be called when the map has all its chunks, before anything grows in the caves.
        /// </summary>
        /// <param name="addBackground">Called with the chunks that are about to be built on, which must have their background after it.</param>
        /// <returns>The buildings, with the tiles they cover. The last row is the floor.</returns>
        public static List<(Structure Structure, Rectangle Area)> GenerateUnderground(Map map, Random random, Action<Chunk> addBackground = null)
        {
            var built = new List<(Structure Structure, Rectangle Area)>();
            foreach (var layer in new[] { Layer.Caverns, Layer.Underground, Layer.Underworld })
            {
                var rows = Enumerable.Range(0, map.TilesHigh).Where(y => map.GetLayer(y) == layer).ToList();
                if (rows.Count == 0) continue;

                // They take turns, so a world has all of them
                var plans = Structure.Underground.Where(plan => plan.Layers.Contains(layer)).ToArray();
                int first = random.Next(plans.Length);
                int count = Math.Max(1, map.TilesWide * rows.Count / TilesPerUndergroundStructure);
                for (int i = 0; i < count; i++)
                {
                    var plan = plans[(first + i) % plans.Length];
                    if (FindCavePlace(map, random, plan, layer, rows[0], rows[^1], built) is not var (area, mirrored)) continue;

                    AddBackgrounds(map, area, addBackground);
                    Build(map, plan, area.X, area.Y, random, mirrored);
                    built.Add((plan, area));
                }
            }
            return built;
        }

        /// <summary>
        /// Builds structures with chests on the floor of the caverns of the underworld, some in each of them.
        /// Must be called at the same time as <see cref="GenerateUnderground"/>.
        /// </summary>
        /// <param name="caverns">The areas of the caverns.</param>
        /// <param name="built">What was built before. Those of the underworld are added to it.</param>
        public static void GenerateUnderworld(Map map, Random random, IEnumerable<Rectangle> caverns, List<(Structure Structure, Rectangle Area)> built, Action<Chunk> addBackground = null)
        {
            int turn = random.Next(Structure.Underworld.Length);
            foreach (var cavern in caverns)
            {
                for (int i = Math.Max(1, cavern.Width / ColumnsPerUnderworldStructure); i > 0; i--)
                {
                    var plan = Structure.Underworld[turn++ % Structure.Underworld.Length];
                    if (FindUnderworldPlace(map, random, plan, cavern, built) is not Rectangle area) continue;

                    AddBackgrounds(map, area, addBackground);
                    Build(map, plan, area.X, area.Y, random);
                    built.Add((plan, area));
                }
            }
        }

        /// <summary>Looks for a stretch of floor that is dry and even enough, and with room over it. Its lowest parts are filled up.</summary>
        private static Rectangle? FindUnderworldPlace(Map map, Random random, Structure structure, Rectangle cavern, List<(Structure Structure, Rectangle Area)> built)
        {
            for (int attempt = 0; attempt < UndergroundAttempts; attempt++)
            {
                int left = random.Next(cavern.Left, Math.Max(cavern.Left + 1, cavern.Right - structure.Width)), highest = int.MaxValue, lowest = 0;
                bool isGood = true;
                for (int x = left; x < left + structure.Width && isGood; x++)
                {
                    // From the middle down, so it is not over the ceiling
                    int y = cavern.Center.Y;
                    while (y < cavern.Bottom + MaxFoundation && map.GetTileAt(x, y) is { IsSolid: false, Water: 0 }) y++;
                    isGood = map.GetTileAt(x, y) is { IsSolid: true };
                    highest = Math.Min(highest, y);
                    lowest = Math.Max(lowest, y);
                }
                if (!isGood || lowest - highest > MaxFoundation) continue;

                var area = new Rectangle(left, highest - structure.Height + 1, structure.Width, structure.Height);
                var surroundings = area;
                surroundings.Inflate(UndergroundDistanceX, UndergroundDistanceY);
                if (built.Exists(other => other.Area.Intersects(surroundings))) continue;
                if (IsClear(map, area)) return area;
            }
            return null;
        }

        /// <summary>Whether there is nothing in an area but its last row, and one more row over it.</summary>
        private static bool IsClear(Map map, Rectangle area)
        {
            for (int x = area.Left; x < area.Right; x++)
            {
                for (int y = area.Top - 1; y < area.Bottom - 1; y++)
                {
                    if (map.GetTileAt(x, y) is not { IsSolid: false, Water: 0, PlacedItem: null }) return false;
                }
            }
            return true;
        }

        private static void AddBackgrounds(Map map, Rectangle area, Action<Chunk> addBackground)
        {
            if (addBackground == null) return;
            for (int chunkY = area.Top / Global.ChunkSize; chunkY <= (area.Bottom - 1) / Global.ChunkSize; chunkY++)
                for (int chunkX = area.Left / Global.ChunkSize; chunkX <= (area.Right - 1) / Global.ChunkSize; chunkX++)
                    addBackground(map.Chunks[chunkY * map.ChunksPerRow + chunkX]);
        }

        /// <summary>Looks for a place in a layer where the entrance of a structure is at the floor of a cave. The rest can be in the rock.</summary>
        private static (Rectangle Area, bool Mirrored)? FindCavePlace(Map map, Random random, Structure structure, Layer layer, int firstRow, int lastRow,
            List<(Structure Structure, Rectangle Area)> built)
        {
            for (int attempt = 0; attempt < UndergroundAttempts; attempt++)
            {
                int x = random.Next(map.TilesWide), floor = random.Next(firstRow, lastRow + 1);
                if (map.GetTileAt(x, floor).IsSolid) continue;
                int lowest = Math.Min(lastRow, floor + MaxDrop);
                while (floor <= lowest && !map.GetTileAt(x, floor).IsSolid) floor++;
                if (floor > lowest) continue;

                // Where the player stands in front of the entrance
                if (!Enumerable.Range(1, EntranceHeight).All(up => map.GetTileAt(x, floor - up) is { IsSolid: false, Water: 0 })) continue;

                bool mirrored = random.Next(2) == 0;
                foreach (bool side in new[] { mirrored, !mirrored })
                {
                    var area = new Rectangle(side ? x - structure.Width : x + 1, floor - structure.Height + 1, structure.Width, structure.Height);
                    if (map.GetLayer(area.Top) == layer && CanBuildInCave(map, area, built)) return (area, side);
                }
            }
            return null;
        }

        private static bool CanBuildInCave(Map map, Rectangle area, List<(Structure Structure, Rectangle Area)> built)
        {
            if (area.Left < MapMargin || area.Right > map.TilesWide - MapMargin || area.Bottom > map.TilesHigh - MapMargin) return false;

            var surroundings = area;
            surroundings.Inflate(UndergroundDistanceX, UndergroundDistanceY);
            if (built.Exists(other => other.Area.Intersects(surroundings))) return false;

            var around = area;
            around.Inflate(UndergroundMargin, UndergroundMargin);
            for (int x = around.Left; x < around.Right; x++)
            {
                for (int y = around.Top; y < around.Bottom; y++)
                {
                    var tile = map.GetTileAt(x, y);
                    if (tile == null || tile.Water > 0 || tile.PlacedItem != null || tile.MultiTileOffset != Point.Zero) return false;
                    if (WorldGeneration.Geode.IsQuartz(tile.TileId) || tile.TileId == (int)TileType.DungeonBrick) return false; // geodes and dungeons are left untouched
                    if (FallingBlockManager.Falls(tile.TileId) || tile.TileId == (int)TileType.FungalGrass) return false;
                }
            }

            for (int x = area.Left; x < area.Right; x++)
            {
                if (!Enumerable.Range(area.Bottom - 1, MaxFoundation + 1).Any(y => map.GetTileAt(x, y)?.IsSolid == true)) return false;
                if (area.Top < WorldDecorator.FindSurface(map, x) + MinCover) return false;
            }
            return true;
        }

        /// <summary>Builds a worn down structure with its top left corner at a tile.</summary>
        /// <param name="mirrored">Whether it faces the other side, or null for any of them. Houses are always built as they were designed.</param>
        public static void Build(Map map, Structure structure, int left, int top, Random random, bool? mirrored = null)
        {
            if (structure.Walls != null)
            {
                var chest = HouseBuilder.Build(map, structure, left, top, random);
                if (chest != null) FillChest(map.containers.GetContainer(chest.ContainerId.Value), map.GetLayer(chest.Y), random);
                return;
            }

            int floor = top + structure.Height - 1;
            bool isMirrored = mirrored ?? random.Next(2) == 0;
            int middle = left + structure.Width / 2;
            var ground = (TileType?)map.GetTileAt(middle, structure.IsUnderground ? floor + 1 : WorldDecorator.FindSurface(map, middle))?.TileId;
            bool onSand = ground == TileType.Sand || (structure.IsUnderground && ground == TileType.Sandstone);
            bool onAsh = ground is TileType.Ash or TileType.AshGrass or TileType.Basalt;
            var block = onSand ? TileType.SandstoneBrick : onAsh ? TileType.BasaltBrick : structure.Block;
            var roof = onSand ? TileType.SandstoneBrick : onAsh ? TileType.BasaltBrick : structure.Roof;

            var blocks = new Dictionary<Point, TileType>();
            var walls = new HashSet<Point>();
            var items = new List<(Item Item, Point Tile)>();
            for (int row = 0; row < structure.Height; row++)
            {
                for (int column = 0; column < structure.Width; column++)
                {
                    char symbol = structure.Rows[row][column];
                    if (symbol == ' ') continue;

                    var tile = new Point(left + (isMirrored ? structure.Width - 1 - column : column), top + row);
                    if (Structure.PlacedItems.TryGetValue(symbol, out var itemId))
                    {
                        var item = Global.ReferenceItems[(int)itemId];
                        // The mirrored tile is the top right one of the item
                        items.Add((item, isMirrored ? new Point(tile.X - item.Width + 1, tile.Y) : tile));
                    }

                    bool isFloor = tile.Y == floor;
                    if (symbol is '#' or 'R' or '=' && (isFloor || random.NextDouble() >= BlockDecay))
                    {
                        blocks[tile] = symbol == 'R' ? roof : symbol == '=' ? TileType.WoodenPlatform : block;
                    }
                    // Rooms in the caves are dug out of the rock. Where a block is missing, the rock stays
                    if (structure.IsUnderground && symbol != '#' && symbol != 'R') map.SetTileAsAir(map.GetTileAt(tile.X, tile.Y));
                    if (symbol != '#' && symbol != 'R' && random.NextDouble() >= WallDecay) walls.Add(tile);
                }
            }

            var standing = FindStanding(blocks.Keys, walls, floor);
            foreach (var (tile, type) in blocks)
            {
                if (standing.Contains(tile)) map.SetTile(map.GetTileAt(tile.X, tile.Y), (int)type);
            }
            foreach (var tile in walls)
            {
                if (standing.Contains(tile) && map.GetBackgroundTileAt(tile.X, tile.Y) is BackgroundTile wall) map.SetBackgroundTile(wall, (int)block);
            }

            // Down to the ground, where it is lower
            for (int x = left; x < left + structure.Width; x++)
            {
                if (!blocks.ContainsKey(new Point(x, floor))) continue;
                for (int y = floor + 1; map.GetTileAt(x, y) is CollisionTile below && !below.IsSolid; y++) map.SetTile(below, (int)block);
            }

            if (structure.IsUnderground) RemoveLooseSpikes(map, new Rectangle(left, top, structure.Width, structure.Height));

            foreach (var (item, tile) in items)
            {
                var target = map.GetTileAt(tile.X, tile.Y);
                if (map.PlaceItem(target.ChunkId, target.GlobalId, item) && item.IsContainer) FillChest(map.containers.GetContainer(target.ContainerId.Value), map.GetLayer(tile.Y), random);
            }

            if (structure.IsUnderground && random.NextDouble() < LightChance)
            {
                int inside = random.Next(MaxLightDepth);
                // On the floor, which is always there
                var target = map.GetTileAt(isMirrored ? left + structure.Width - 1 - inside : left + inside, floor - 1);
                map.PlaceItem(target.ChunkId, target.GlobalId, Global.ReferenceItems[(int)Lights[random.Next(Lights.Length)]]);
            }
        }

        /// <summary>The blocks and walls that are still joined to the floor, so nothing is left in the air.</summary>
        internal static HashSet<Point> FindStanding(IReadOnlyCollection<Point> blocks, IEnumerable<Point> walls, int floor)
        {
            var all = new HashSet<Point>(blocks.Concat(walls));
            var standing = new HashSet<Point>();
            var pending = new Queue<Point>();
            void Visit(Point tile)
            {
                if (all.Contains(tile) && standing.Add(tile)) pending.Enqueue(tile);
            }

            foreach (var tile in blocks)
            {
                if (tile.Y == floor) Visit(tile);
            }
            while (pending.TryDequeue(out var tile))
            {
                Visit(new Point(tile.X - 1, tile.Y));
                Visit(new Point(tile.X + 1, tile.Y));
                Visit(new Point(tile.X, tile.Y - 1));
                Visit(new Point(tile.X, tile.Y + 1));
            }
            return standing;
        }

        /// <summary>Removes the stalactites and stalagmites in and around an area that lost the block they grew from.</summary>
        private static void RemoveLooseSpikes(Map map, Rectangle area)
        {
            area.Inflate(1, 1);
            for (int x = area.Left; x < area.Right; x++)
            {
                for (int y = area.Top; y < area.Bottom; y++)
                {
                    var tile = map.GetTileAt(x, y);
                    int rootSide = SpikeAutotile.GetRootSide(tile?.TileId);
                    if (rootSide != 0 && !SpikeAutotile.CanHold(map.GetTileAt(x, y + rootSide), rootSide)) map.SetTileAsAir(tile);
                }
            }
        }

        /// <summary>
        /// Puts the chests and the lights into the dungeons. Must be called at the same time as <see cref="GenerateUnderground"/>.
        /// </summary>
        /// <param name="addBackground">Called with the chunks where something is placed, which must have their background after it.</param>
        public static void FurnishDungeons(Map map, Random random, IEnumerable<WorldGeneration.Dungeon> dungeons, Action<Chunk> addBackground = null)
        {
            bool Place(Point place, Items item)
            {
                var reference = Global.ReferenceItems[(int)item];
                AddBackgrounds(map, new Rectangle(place.X, place.Y, reference.Width, reference.Height), addBackground);
                var target = map.GetTileAt(place.X, place.Y);
                return map.PlaceItem(target.ChunkId, target.GlobalId, reference);
            }

            foreach (var dungeon in dungeons)
            {
                if (dungeon.Throne is Point throne) Place(throne, Items.BoneThrone);
                foreach (var chest in dungeon.Chests)
                {
                    if (Place(chest, Items.Chest)) FillChest(map.containers.GetContainer(map.GetTileAt(chest.X, chest.Y).ContainerId.Value), map.GetLayer(chest.Y), random);
                }
                foreach (var vault in dungeon.Vaults)
                {
                    Place(vault.Door, Items.SecretDoor);
                    if (Place(vault.Chest, Items.Chest)) FillVaultChest(map.containers.GetContainer(map.GetTileAt(vault.Chest.X, vault.Chest.Y).ContainerId.Value), random);
                }
                foreach (var light in dungeon.Lights)
                {
                    if (random.NextDouble() < DungeonLightChance) Place(light, Lights[random.Next(Lights.Length)]);
                }
            }
        }

        /// <summary>A treasure, and the best loot at any depth.</summary>
        private static void FillVaultChest(Entity.Container container, Random random)
        {
            container.Items[0] = new InventoryItem(Global.ReferenceItems[(int)VaultTreasures[random.Next(VaultTreasures.Length)]], 1);
            var loot = Global.LootTiers[^1].Roll(random);
            for (int slot = 0; slot < loot.Count; slot++) container.Items[slot + 1] = loot[slot];
        }

        private static void FillChest(Entity.Container container, Layer layer, Random random)
        {
            var loot = LootTier.Find(Global.LootTiers, layer).Roll(random);
            for (int slot = 0; slot < loot.Count; slot++) container.Items[slot] = loot[slot];
        }
    }
}
