using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;

namespace TileMaster.Manager
{
    /// <summary>
    /// The wires of the world and what they connect: a plate that is stepped on, a lever that is pulled, or a chest that is opened, sends a signal through every wire in its tile,
    /// which activates what it finds on the way, like traps and doors. Wires of the same color connect at the four sides of a tile, in front of
    /// blocks or not, and those of different colors never do.
    /// </summary>
    /// <remarks>To add something that reacts to signals, see <see cref="Activate"/>.</remarks>
    public class WiringManager
    {
        public static readonly IReadOnlyList<WireColor> Colors = Enum.GetValues<WireColor>();

        /// <summary>How long a trap needs before it works again, in seconds.</summary>
        public const float TrapCooldown = 2f;
        /// <summary>Seconds between the signal and the explosion of an explosive trap, to get away.</summary>
        public const float TrapFuse = 0.7f;
        /// <summary>How high a pressure plate is, in pixels.</summary>
        public const int PlateHeight = 3;
        /// <summary>The part at each side of a pressure plate that doesn't react, in pixels.</summary>
        private const int PlateMargin = 2;

        private static readonly Point[] _sides = { new Point(0, -1), new Point(0, 1), new Point(-1, 0), new Point(1, 0) };

        private readonly Map.Map _map;
        private HashSet<Point> _pressed = new HashSet<Point>();
        /// <summary>The traps that were just used, with the seconds left until they work again.</summary>
        private readonly Dictionary<Point, float> _cooling = new Dictionary<Point, float>();

        /// <summary>The explosive traps that got a signal, with the seconds left until they go off.</summary>
        private readonly Dictionary<Point, float> _fuses = new Dictionary<Point, float>();

        /// <summary>Something stepped on a pressure plate.</summary>
        public event Action<Point> PlatePressed;
        /// <summary>Someone pulled a lever.</summary>
        public event Action<Point> LeverPulled;
        /// <summary>A trap shoots a dart: its tile, and in which direction.</summary>
        public event Action<Point, Point> DartShot;
        /// <summary>A trap lets go of its boulder: where the middle of it is, in world pixels.</summary>
        public event Action<Vector2> BoulderReleased;
        /// <summary>An explosive trap got a signal, and goes off after <see cref="TrapFuse"/>.</summary>
        public event Action<Point> FuseLit;
        /// <summary>An explosive trap goes off. Its tile is already empty.</summary>
        public event Action<Point> TrapExploded;

        public WiringManager(Map.Map map)
        {
            _map = map;
        }

        public static bool IsPlate(int? tileId) => tileId == (int)TileType.PressurePlate;

        /// <summary>Whether a tile is a block that does something when it gets a signal, see <see cref="Activate"/>.</summary>
        public static bool IsTrap(int? tileId) => tileId is (int)TileType.DartTrap or (int)TileType.PiercingDartTrap or (int)TileType.BoulderTrap or (int)TileType.ExplosiveTrap;

        /// <summary>Whether a wire in a tile has something to send a signal from or to.</summary>
        public bool IsDevice(CollisionTile tile) =>
            IsPlate(tile.TileId) || IsTrap(tile.TileId) || tile.PlacedItem?.IsLever == true || _map.FindDoor(tile) != null || _map.GetMasterTile(tile)?.PlacedItem?.IsContainer == true;

        public static bool HasWire(CollisionTile tile, WireColor color) => tile != null && (tile.Wires & GetBit(color)) != 0;

        private static ushort GetBit(WireColor color) => (ushort)(1 << (int)color);

        /// <returns>False if the map isn't loaded there, or there already is a wire of that color.</returns>
        public bool Lay(Point position, WireColor color)
        {
            var tile = _map.GetTileAt(position.X, position.Y);
            if (tile == null || HasWire(tile, color)) return false;
            SetWires(tile, (ushort)(tile.Wires | GetBit(color)));
            return true;
        }

        /// <returns>False if there is no wire of that color.</returns>
        public bool Cut(Point position, WireColor color)
        {
            var tile = _map.GetTileAt(position.X, position.Y);
            if (!HasWire(tile, color)) return false;
            SetWires(tile, (ushort)(tile.Wires & ~GetBit(color)));
            return true;
        }

        private void SetWires(CollisionTile tile, ushort wires)
        {
            tile.Wires = wires;
            // Otherwise they are lost when the chunk is unloaded
            var chunk = _map.GetChunk(tile.ChunkId);
            if (chunk != null) chunk.HasBeenModified = true;
        }

        /// <param name="walkers">Everyone who can step on a plate.</param>
        public void Update(GameTime step, IEnumerable<Entity.Entity> walkers)
        {
            foreach (var (trap, left) in _cooling.ToList())
            {
                float rest = left - (float)step.ElapsedGameTime.TotalSeconds;
                if (rest > 0f) _cooling[trap] = rest;
                else _cooling.Remove(trap);
            }

            BurnFuses((float)step.ElapsedGameTime.TotalSeconds);

            var pressed = new HashSet<Point>();
            foreach (var walker in walkers)
            {
                if (walker.Health > 0) AddPlatesUnder(walker.GetRectangle(), pressed);
            }
            var before = _pressed;
            _pressed = pressed;
            // Only when it goes down, not all the time while someone stands on it
            foreach (var plate in pressed.Where(plate => !before.Contains(plate)))
            {
                PlatePressed?.Invoke(plate);
                Signal(plate);
            }
        }

        private void AddPlatesUnder(Rectangle body, HashSet<Point> plates)
        {
            // Who stands on a floor can be a pixel inside it
            int y = (body.Bottom - 2) / Global.TileSize;
            if (body.Bottom <= (y + 1) * Global.TileSize - PlateHeight) return;

            for (int x = body.Left / Global.TileSize; x <= (body.Right - 1) / Global.TileSize; x++)
            {
                int left = x * Global.TileSize;
                if (body.Right <= left + PlateMargin || body.Left >= left + Global.TileSize - PlateMargin) continue;
                if (IsPlate(_map.GetTileAt(x, y)?.TileId)) plates.Add(new Point(x, y));
            }
        }

        /// <summary>Flips the lever at a tile, which sends a signal each time.</summary>
        public void Pull(Point position)
        {
            if (_map.GetTileAt(position.X, position.Y) is not { PlacedItem.IsLever: true } tile) return;

            tile.IsLeverPulled = !tile.IsLeverPulled;
            if (_map.GetChunk(tile.ChunkId) is Map.Chunk chunk) chunk.HasBeenModified = true;
            LeverPulled?.Invoke(position);
            Signal(position);
        }

        /// <summary>Sends the signal of a chest that was just opened, from all of its tiles.</summary>
        public void OpenChest(Tile chest)
        {
            if (chest.PlacedItem is not { IsContainer: true } item) return;
            Signal((from y in Enumerable.Range(chest.Y, item.Height) from x in Enumerable.Range(chest.X, item.Width) select new Point(x, y)).ToArray());
        }

        /// <summary>
        /// Sends a signal through the wires of every color in a tile, or in all the tiles of an item. What is connected reacts once, even if
        /// several of them lead there. It doesn't get to where the map isn't loaded.
        /// </summary>
        public void Signal(params Point[] sources)
        {
            var reached = new HashSet<Point>();
            foreach (var source in sources)
            {
                foreach (var color in Colors) reached.UnionWith(FindConnected(source, color));
            }
            reached.ExceptWith(sources);

            // A door has several tiles, and must not open and close again
            var doors = reached.Select(position => _map.FindDoor(_map.GetTileAt(position.X, position.Y))).OfType<Tile>().ToHashSet();
            foreach (var position in reached) Activate(position);
            foreach (var door in doors) _map.ToggleDoor(door);
        }

        /// <summary>The tiles whose wire of a color is connected to that of a tile, with that tile. None if it has no such wire.</summary>
        public HashSet<Point> FindConnected(Point source, WireColor color)
        {
            var found = new HashSet<Point>();
            if (!HasWire(_map.GetTileAt(source.X, source.Y), color)) return found;

            found.Add(source);
            var next = new Queue<Point>(found);
            while (next.TryDequeue(out var position))
            {
                foreach (var side in _sides)
                {
                    var other = position + side;
                    if (HasWire(_map.GetTileAt(other.X, other.Y), color) && found.Add(other)) next.Enqueue(other);
                }
            }
            return found;
        }

        /// <summary>What a signal does to a block. Most of them do nothing.</summary>
        private void Activate(Point position)
        {
            switch ((TileType)_map.GetTileAt(position.X, position.Y).TileId)
            {
                case TileType.DartTrap:
                case TileType.PiercingDartTrap:
                    ShootDarts(position);
                    break;
                case TileType.BoulderTrap:
                    ReleaseBoulder(position);
                    break;
                case TileType.ExplosiveTrap:
                    if (_fuses.TryAdd(position, TrapFuse)) FuseLit?.Invoke(position);
                    break;
            }
        }

        /// <summary>Shoots a dart out of every side of a trap that isn't covered.</summary>
        private void ShootDarts(Point trap)
        {
            if (_cooling.ContainsKey(trap)) return;

            foreach (var side in _sides)
            {
                if (_map.GetTileAt(trap.X + side.X, trap.Y + side.Y) is not { IsOccupied: false }) continue;
                _cooling[trap] = TrapCooldown;
                DartShot?.Invoke(trap, side);
            }
        }

        /// <summary>The trap is gone with its boulder. It waits if there is no room for it below.</summary>
        private void ReleaseBoulder(Point trap)
        {
            if (Boulder.FindStart(_map, trap) is not Vector2 start) return;
            _map.UseUpTrap(_map.GetTileAt(trap.X, trap.Y));
            BoulderReleased?.Invoke(start);
        }

        /// <summary>Those that were mined meanwhile don't go off.</summary>
        private void BurnFuses(float seconds)
        {
            foreach (var (trap, left) in _fuses.ToList())
            {
                _fuses[trap] = left - seconds;
                if (left > seconds) continue;

                _fuses.Remove(trap);
                if (_map.GetTileAt(trap.X, trap.Y) is not { TileId: (int)TileType.ExplosiveTrap } tile) continue;
                _map.UseUpTrap(tile);
                TrapExploded?.Invoke(trap);
            }
        }

        /// <summary>How much a boulder hurts, before the defense and the difficulty. It is slower than a dart, and worse.</summary>
        public static int GetBoulderDamage(Layer layer) => 2 * GetDartDamage(layer);

        /// <summary>How much the dart of a trap hurts, before the defense and the difficulty. One that pierces does half the damage.</summary>
        public static int GetDartDamage(Layer layer, bool pierces) => pierces ? GetDartDamage(layer) / 2 : GetDartDamage(layer);

        /// <summary>How much a dart hurts, before the defense and the difficulty. The traps of the deep layers are worse.</summary>
        public static int GetDartDamage(Layer layer) => layer switch
        {
            Layer.Underground => 30,
            Layer.Underworld => 40,
            _ => 20
        };
    }
}
