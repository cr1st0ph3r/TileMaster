using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Helper;
using TileMaster.UI;

namespace TileMaster.Manager
{
    /// <summary>
    /// Items that were dropped, e.g. by mined blocks and defeated mobs. They fall to the ground and wait there
    /// until the player comes near with room for them, and then fly to the player. Lava that covers more than half of a tile destroys them, except while they fly.
    /// Also the hearts and mana stars of defeated enemies (<see cref="Orb"/>), which come from further away and are used at once instead of going into the inventory.
    /// </summary>
    public class PickupManager
    {
        /// <summary>How near the hitbox of the player has to be to pick something up, in pixels.</summary>
        public static readonly int PickupRange = 2 * Global.TileSize;

        /// <summary>The same for hearts and mana stars.</summary>
        public static readonly int OrbRange = 2 * PickupRange;

        /// <summary>How much health a heart gives, and how much mana a star.</summary>
        public const int OrbAmount = 20;

        private const float InitialSpeed = 100f;
        private const float Acceleration = 500f;
        private const float MaxFallSpeed = 400f;
        /// <summary>Half the size the items are drawn at.</summary>
        public const int HalfSize = 8;

        private class PickupEntity
        {
            public Vector2 Position;
            /// <summary>Before the last update.</summary>
            public Vector2 PreviousPosition;
            /// <summary>Where it began to fly to the player.</summary>
            public Vector2 FlightStart;
            public Player Target;
            /// <summary>Null for an <see cref="Orb"/>.</summary>
            public Item ItemRef;
            /// <summary>Null for an item.</summary>
            public Orb? Orb;
            public int Quantity;
            public Enchantment? Enchantment;
            /// <summary>Towards the player, or down while on the ground.</summary>
            public float Speed;
            public bool IsOnGround;

            public bool IsNear => PickupManager.IsNear(Target, GetBounds(Position), Orb == null ? PickupRange : OrbRange);
            /// <summary>Orbs always have it: they are used up even if the player needs nothing anymore.</summary>
            public bool HasRoom => Orb != null || Target.GetRoomFor(ItemRef) > 0;
        }

        private readonly List<PickupEntity> _pickups = new List<PickupEntity>();
        // The game is saved and loaded on other threads
        private readonly object _lock = new object();

        /// <summary>Raised each time an item gets to the player and into the inventory, with how many of it did.</summary>
        public event Action<Player, Item, int> PickedUp;

        /// <summary>Raised when an item falls to the ground on its way because there is no room left for it.</summary>
        public event Action<Item> InventoryFull;

        /// <summary>Raised when a heart or a mana star gets to the player, with how much it gave. That is 0 if nothing was missing.</summary>
        public event Action<Orb, int> OrbUsed;

        /// <param name="enchantment">That of the item, or null.</param>
        public void Spawn(Vector2 startPos, Item item, int quantity, Player target, Enchantment? enchantment = null)
        {
            Add(new PickupEntity { Position = startPos, Target = target, ItemRef = item, Quantity = quantity, Enchantment = enchantment });
        }

        /// <summary>Leaves a heart or a mana star.</summary>
        public void Spawn(Vector2 startPos, Orb orb, Player target) =>
            Add(new PickupEntity { Position = startPos, Target = target, Orb = orb, Quantity = 1 });

        private void Add(PickupEntity pickup)
        {
            bool isNear = pickup.IsNear;
            pickup.PreviousPosition = pickup.Position;
            pickup.FlightStart = pickup.Position;
            pickup.Speed = isNear ? InitialSpeed : 0f;
            pickup.IsOnGround = !isNear;
            lock (_lock) _pickups.Add(pickup);
        }

        /// <summary>The hearts and mana stars that the player didn't get yet. They are not saved.</summary>
        public List<Orb> GetOrbs()
        {
            lock (_lock) return _pickups.Where(p => p.Orb != null).Select(p => p.Orb.Value).ToList();
        }

        /// <summary>The items that are not in the inventory yet, to be saved.</summary>
        public List<GroundItem> GetItems()
        {
            lock (_lock)
            {
                return _pickups.Where(p => p.Orb == null).Select(p => new GroundItem { X = p.Position.X, Y = p.Position.Y, Stack = new InventoryItem(p.ItemRef, p.Quantity) { Enchantment = p.Enchantment } }).ToList();
            }
        }

        /// <summary>Replaces all items with saved ones, which can be null.</summary>
        public void SetItems(List<GroundItem> items, Player target)
        {
            lock (_lock)
            {
                _pickups.Clear();
                if (items == null) return;
                _pickups.AddRange(items.Select(i => new PickupEntity
                {
                    Position = new Vector2(i.X, i.Y),
                    PreviousPosition = new Vector2(i.X, i.Y),
                    Target = target,
                    ItemRef = i.Stack.Item,
                    Quantity = i.Stack.Quantity,
                    Enchantment = i.Stack.Enchantment,
                    IsOnGround = true
                }));
            }
        }

        public void Update(GameTime gameTime, Map.Map map)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            lock (_lock)
            {
                for (int i = _pickups.Count - 1; i >= 0; i--)
                {
                    var pickup = _pickups[i];
                    pickup.PreviousPosition = pickup.Position;
                    if (pickup.IsOnGround) UpdateOnGround(pickup, dt, map);
                    else Fly(pickup, dt, map);

                    if (pickup.Quantity <= 0) _pickups.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Lets everything that is flying to the player fall to the ground. Must be called before a player who died is moved to the
        /// spawn point, or it would follow.
        /// </summary>
        public void DropFlying(Map.Map map)
        {
            lock (_lock)
            {
                foreach (var pickup in _pickups.Where(pickup => !pickup.IsOnGround))
                {
                    // Items fly through blocks. Don't leave it inside of one
                    if (IsSolidAt(map, pickup.Position)) pickup.Position = pickup.PreviousPosition = pickup.FlightStart;
                    pickup.IsOnGround = true;
                    pickup.Speed = 0f;
                }
            }
        }

        private void Fly(PickupEntity pickup, float dt, Map.Map map)
        {
            // Aim for center of player
            Vector2 center = GetCenter(pickup.Target);
            if (!pickup.HasRoom)
            {
                // Items fly through blocks. Don't leave it inside of one
                if (IsSolidAt(map, pickup.Position)) pickup.Position = center;
                pickup.IsOnGround = true;
                pickup.Speed = 0f;
                InventoryFull?.Invoke(pickup.ItemRef);
                return;
            }

            Vector2 direction = center - pickup.Position;
            if (direction.Length() < 20f) // Close enough to "pickup"
            {
                OnPickup(pickup);
                return;
            }

            direction.Normalize();
            pickup.Speed += Acceleration * dt;
            pickup.Position += direction * pickup.Speed * dt;
        }

        private static void UpdateOnGround(PickupEntity pickup, float dt, Map.Map map)
        {
            if (IsInLava(pickup, map))
            {
                pickup.Quantity = 0;
                return;
            }

            if (pickup.IsNear && pickup.HasRoom)
            {
                pickup.IsOnGround = false;
                pickup.FlightStart = pickup.Position;
                pickup.Speed = InitialSpeed;
                return;
            }

            // It falls again if the block below is removed. One placed over the item holds it
            if (IsSolidAt(map, pickup.Position)) return;

            pickup.Speed = MathHelper.Min(pickup.Speed + Acceleration * dt, MaxFallSpeed);
            // Less than a tile at a time, to not go through the floor when the game stutters
            float step = MathHelper.Min(pickup.Speed * dt, Global.TileSize / 2f);
            Vector2 bottom = pickup.Position + new Vector2(0f, HalfSize + step);
            var tile = GetTile(map, bottom);
            if (tile == null)
            {
                // The chunk below is not loaded, or it is the end of the map
                pickup.Speed = 0f;
            }
            else if (IsSolidAt(map, bottom) || (PlatformHelper.IsPlatform(tile) && pickup.Position.Y + HalfSize <= tile.Y * Global.TileSize))
            {
                float height = SlopeCollisionHelper.GetSlopeHeightAt(tile, bottom.X - tile.X * Global.TileSize);
                pickup.Position.Y = (tile.Y + 1) * Global.TileSize - height - HalfSize;
                pickup.Speed = 0f;
            }
            else
            {
                pickup.Position.Y += step;
            }
        }

        // In pixels, as it is drawn: lava that settles at half of a tile can have a few units more than that
        private static readonly int MinLavaDepth = Global.TileSize / 2 + 1;

        // Only the middle, which is also what falls: an item on the shore can overlap the lava next to it
        private static bool IsInLava(PickupEntity pickup, Map.Map map) =>
            map.IsTouchingLava(new Rectangle((int)pickup.Position.X, (int)pickup.Position.Y - HalfSize, 1, 2 * HalfSize), MinLavaDepth);

        /// <summary>Whether something is close enough for the player to pick it up.</summary>
        /// <param name="bounds">Where it is, in world pixels.</param>
        public static bool IsNear(Player player, Rectangle bounds) => IsNear(player, bounds, PickupRange);

        private static bool IsNear(Player player, Rectangle bounds, int range)
        {
            var size = player.GetRectangle().Size;
            var reach = new Rectangle(player.GetPosition().ToPoint(), size);
            reach.Inflate(range, range);
            return reach.Intersects(bounds);
        }

        private static Rectangle GetBounds(Vector2 center) =>
            new Rectangle((int)center.X - HalfSize, (int)center.Y - HalfSize, 2 * HalfSize, 2 * HalfSize);

        private static Vector2 GetCenter(Player player) =>
            player.GetPosition() + new Vector2(player.GetRectangle().Width / 2f, player.GetRectangle().Height / 2f);

        private static CollisionTile GetTile(Map.Map map, Vector2 position) =>
            map.GetTileAt((int)(position.X / Global.TileSize), (int)(position.Y / Global.TileSize));

        private static bool IsSolidAt(Map.Map map, Vector2 position)
        {
            var tile = GetTile(map, position);
            if (tile == null || !tile.IsOccupied) return false;

            float height = SlopeCollisionHelper.GetSlopeHeightAt(tile, position.X - tile.X * Global.TileSize);
            return position.Y >= (tile.Y + 1) * Global.TileSize - height;
        }

        /// <param name="alpha">How far between the last two updates they are drawn, see <see cref="FixedStepClock.Alpha"/>.</param>
        public void Draw(SpriteBatch spriteBatch, Map.Map map, float alpha)
        {
            lock (_lock)
            {
                foreach (var pickup in _pickups)
                {
                    // Draw centered at Position
                    var tex = pickup.Orb is Orb orb ? ItemIcons.Get("UI" + orb) : ItemIcons.Get(pickup.ItemRef);
                    Rectangle dest = GetBounds(Vector2.Lerp(pickup.PreviousPosition, pickup.Position, alpha));

                    spriteBatch.Draw(tex.Texture, dest, tex.Bounds, map.GetLightAt(pickup.Position));
                }
            }
        }

        private void OnPickup(PickupEntity pickup)
        {
            if (pickup.Orb is Orb orb)
            {
                pickup.Quantity = 0;
                int restored = orb == Orb.Heart ? pickup.Target.RestoreHealth(OrbAmount) : pickup.Target.RestoreMana(OrbAmount);
                OrbUsed?.Invoke(orb, restored);
                return;
            }

            // What doesn't fit falls to the ground on the next update
            int left = pickup.Target.AddItem(pickup.ItemRef, pickup.Quantity, pickup.Enchantment);
            int added = pickup.Quantity - left;
            pickup.Quantity = left;
            PickedUp?.Invoke(pickup.Target, pickup.ItemRef, added);
        }
    }
}
