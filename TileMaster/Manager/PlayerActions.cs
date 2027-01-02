using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Helper;
using TileMaster.Map;
using TileMaster.Model;

namespace TileMaster.Manager
{
    /// <summary>What the player does to the world with the mouse: using the item in the hand, and what is placed in the world.</summary>
    public class PlayerActions
    {
        /// <summary>
        /// Milliseconds between the background blocks the hammer removes. Changing slopes is slower, to not skip the wanted one.
        /// </summary>
        public const int BackgroundHammerTime = 250;
        /// <summary>Seconds that the reason why something can't be done is shown.</summary>
        private const float HintTime = 1.7f;

        private readonly Map.Map _map;
        private readonly Player _player;
        private readonly ProjectileManager _projectiles;
        private readonly BombManager _bombs;
        private readonly FishingManager _fishing;
        private readonly MobManager _mobs;
        private readonly Random _random;

        /// <summary>Raised when the player uses a book, to show its text.</summary>
        public event Action<Item> BookOpened;

        /// <summary>Raised when the player touches a throne, with its tile, to wake who sits there.</summary>
        public event Action<Tile> ThroneTouched;

        /// <summary>Raised when a potion takes the player somewhere else, with the hitbox before and after, in world pixels.</summary>
        public event Action<Rectangle, Rectangle> Teleported;

        /// <param name="mobs">Where the bosses that the player calls appear. Without it, lures do nothing.</param>
        public PlayerActions(Map.Map map, Player player, ProjectileManager projectiles, BombManager bombs, Random random = null, FishingManager fishing = null, MobManager mobs = null)
        {
            _mobs = mobs;
            _map = map;
            _player = player;
            _projectiles = projectiles;
            _bombs = bombs;
            _random = random ?? Random.Shared;
            _fishing = fishing ?? new FishingManager(map, player, _random);
        }

        /// <summary>Whether the pickaxe chooses the block to mine by itself, see <see cref="GetAutoSelected"/>.</summary>
        public bool IsAutoSelecting { get; private set; }

        /// <summary>The color of the wire that the pliers lay and cut.</summary>
        public WireColor WireColor { get; set; }

        public void ToggleAutoSelect()
        {
            IsAutoSelecting = !IsAutoSelecting;
            Hint(IsAutoSelecting ? "Automatic block selection on" : "Automatic block selection off");
        }

        /// <summary>The block that would be mined instead of the one under the cursor.</summary>
        /// <param name="selectedSlot">The selected slot of the action bar.</param>
        /// <returns>Null if the tile under the cursor is used: the mode is off, no pickaxe is in use, or no block is in the way.</returns>
        public MapCursor? GetAutoSelected(MapCursor cursor, int selectedSlot)
        {
            if (!IsAutoSelecting) return null;

            var item = _player.GetItemInSlot(_player.GetSlotInUse(selectedSlot))?.Item;
            bool isPickaxe = item is { IsTool: true, IsTile: false, IsPlaceable: false, ToolAction: ToolAction.MineBlock };
            return isPickaxe ? BlockSelector.Find(_map, _player, cursor, item) : null;
        }

        /// <summary>Uses the item at the cursor or else the selected one, if it is ready.</summary>
        /// <param name="selectedSlot">The selected slot of the action bar.</param>
        /// <param name="onBackground">Whether blocks and the hammer work on the background.</param>
        /// <param name="isClick">Whether the button was just pressed, instead of being held.</param>
        /// <returns>
        /// Whether that was the last item at the cursor. The button has to be released then, or the selected item
        /// would be used next, like a pickaxe on what was just placed.
        /// </returns>
        public bool UseItem(MapCursor cursor, int selectedSlot, bool onBackground, bool isClick)
        {
            int slotIndex = _player.GetSlotInUse(selectedSlot);
            var inUse = _player.GetItemInSlot(slotIndex);
            var item = inUse?.Item;
            if (item == null || _player.UseCooldown > 0) return false;
            cursor = GetAutoSelected(cursor, selectedSlot) ?? cursor;

            try
            {
                // Only blocks and the hammer work on the background. Everything else is used as always
                if (onBackground && item.IsTile && Global.ReferenceTiles[item.TileId].IsSolid)
                {
                    PlaceBackgroundTile(cursor, item, slotIndex);
                }
                else if (onBackground && item.IsTool && item.ToolAction == ToolAction.TransformBlock)
                {
                    RemoveBackgroundTile(cursor, item);
                }
                else if (item.Potion != null)
                {
                    // Once per click, or holding the button would drink the whole stack
                    if (isClick) Drink(item, slotIndex);
                }
                else if (item.Book != null)
                {
                    // Once per click, or it would open again when it is closed with the button down
                    if (isClick) BookOpened?.Invoke(item);
                }
                else if (item.SummonsBoss != null)
                {
                    if (isClick && TryCallBoss(item)) _player.RemoveItemFromSlot(slotIndex, 1);
                }
                else if (item.Companion != null)
                {
                    // Once per click, or it would come and go while the button is held
                    if (isClick) CallCompanion(item);
                }
                else if (item.IsThrown)
                {
                    // Once per click, or holding the button would throw the whole stack
                    if (isClick) Throw(cursor, item, slotIndex);
                }
                else if (item.Sows is TileType grass)
                {
                    SowGrass(cursor, item, grass, slotIndex);
                }
                else if (item.IsTile)
                {
                    PlaceTile(cursor, item, slotIndex);
                }
                else if (item.IsPlaceable)
                {
                    PlaceItem(cursor, item, slotIndex);
                }
                else if (item.IsTool)
                {
                    if (item.ToolAction is not (ToolAction.Bucket or ToolAction.Fish)) UseTool(cursor, item, inUse.Enchantment);
                    // Once per click, or holding the button would fill and empty it, or cast and pull in the line, over and over
                    else if (isClick && item.IsFishingRod) Fish(cursor, item);
                    else if (isClick) UseBucket(cursor, item, slotIndex);
                }
            }
            catch (Exception e)
            {
                _map.Notify($"Error using item:{e.Message}", Color.Red);
            }
            return slotIndex == Player.CursorSlot && _player.CursorItem == null;
        }

        /// <summary>
        /// Uses an item where it is, in the inventory, the action bar or a chest, without taking it in the hand: reads a book,
        /// drinks a potion, calls a boss or a companion, or puts on what can be worn. The others need a place in the world to be used on, so nothing happens.
        /// </summary>
        public void UseFromSlot(Dictionary<int, InventoryItem> slots, int index)
        {
            var stack = slots.GetValueOrDefault(index);
            // An item at the cursor is being moved
            if (stack == null || _player.CursorItem != null) return;

            if (stack.Item.Book != null)
            {
                BookOpened?.Invoke(stack.Item);
            }
            else if (stack.Item.Companion != null)
            {
                CallCompanion(stack.Item);
            }
            else if (_player.UseCooldown <= 0 && (stack.Item.Potion != null && TryDrink(stack.Item) || stack.Item.SummonsBoss != null && TryCallBoss(stack.Item)))
            {
                stack.Quantity--;
                if (stack.Quantity <= 0) slots[index] = null;
            }
            else if (stack.Item.EquipmentType != null && slots != _player.Equipment)
            {
                Wear(slots, index);
            }
        }

        /// <summary>Puts on an item, in a free slot of its kind or else in the first one. What was worn there takes its place.</summary>
        private void Wear(Dictionary<int, InventoryItem> slots, int index)
        {
            var stack = slots[index];
            var places = Enumerable.Range(0, Player.EquipmentSlots.Count).Where(i => Player.EquipmentSlots[i] == stack.Item.EquipmentType).ToList();
            int free = places.FindIndex(i => _player.Equipment.GetValueOrDefault(i) == null);
            int place = places[Math.Max(free, 0)];

            if (stack.Quantity == 1)
            {
                slots[index] = _player.Equipment.GetValueOrDefault(place);
                _player.Equipment[place] = stack;
            }
            else if (free >= 0)
            {
                _player.Equipment[place] = new InventoryItem(stack.Item, 1);
                stack.Quantity--;
            }
        }

        /// <summary>
        /// Uses what is placed under the cursor, like a door or a chest, if the player can reach it.
        /// </summary>
        /// <returns>The tile that has the item, if it has a window to be opened. Null if there is nothing else to do.</returns>
        public Tile Interact(MapCursor cursor)
        {
            var tile = _map.GetTileByGlobalId(cursor.TileId);
            // Items of several tiles are in one of them, wherever they were clicked
            if (tile != null && tile.MultiTileOffset != Point.Zero)
            {
                tile = _map.GetTileAt(tile.X + tile.MultiTileOffset.X, tile.Y + tile.MultiTileOffset.Y);
            }
            if (tile?.PlacedItem?.IsInteractive != true) return null;

            if (!CheckReach(new Point(tile.X, tile.Y))) return null;

            switch (tile.PlacedItem.InteractionType)
            {
                case InteractionType.Crafting when tile.PlacedItem.GivesWarmth && !_map.IsPlacedItemActive(tile):
                    Hint("The fire is out.");
                    return null;
                case InteractionType.Crafting:
                case InteractionType.Container:
                case InteractionType.Processing:
                case InteractionType.Enchanting:
                    return tile;
                case InteractionType.Door when tile.PlacedItem.IsSecret:
                    Hint("It doesn't move. Something else must open it.");
                    return null;
                case InteractionType.Door:
                    if (!_map.ToggleDoor(tile)) Hint("Something is in the way of the door.");
                    return null;
                case InteractionType.Lever:
                    _map.wiring.Pull(new Point(tile.X, tile.Y));
                    return null;
                case InteractionType.Throne:
                    ThroneTouched?.Invoke(tile);
                    return null;
                default:
                    Hint($"Interaction {tile.PlacedItem.InteractionType} not implemented yet.");
                    return null;
            }
        }

        /// <summary>
        /// What the key of the grappling hook does: lets go of the hook if it is out, or else puts back the item at the cursor,
        /// or else shoots the hook at a place.
        /// </summary>
        public void UseHookKey(MapCursor cursor)
        {
            if (_player.Hook.IsFlying || _player.Hook.IsHolding) _player.Hook.Release();
            else if (_player.CursorItem != null) ReturnCursorItem();
            else _player.ShootHook(cursor.Position);
        }

        /// <summary>Puts the item at the cursor back in the inventory, or on the ground if it is full.</summary>
        public void ReturnCursorItem()
        {
            var held = _player.CursorItem;
            _player.CursorItem = null;
            Return(held);
        }

        /// <summary>Puts what is in the enchanting table back in the inventory, or on the ground if it is full.</summary>
        public void ReturnEnchantingItems()
        {
            var slots = _player.Enchanting.Slots;
            foreach (int slot in slots.Keys.ToList())
            {
                var stack = slots[slot];
                slots[slot] = null;
                Return(stack);
            }
        }

        private void Return(InventoryItem stack)
        {
            if (stack == null) return;

            int left = _player.AddItem(stack.Item, stack.Quantity, stack.Enchantment);
            if (left > 0) DropAtPlayer(stack.Item, left, stack.Enchantment);
        }

        private void PlaceBackgroundTile(MapCursor cursor, Item item, int slotIndex)
        {
            if (!CheckReach(cursor.Grid) || !CheckSupport(cursor.Grid, true)) return;

            if (_map.PlaceBackgroundTile(cursor.TileId, item.TileId))
            {
                _player.RemoveItemFromSlot(slotIndex, 1);
                _player.UseCooldown = item.UseTime;
            }
            else if (FallingBlockManager.Falls(item.TileId))
            {
                Hint($"{item.Name} does not hold in the background.");
            }
            else if (WiringManager.IsTrap(item.TileId))
            {
                Hint("Traps don't work in the background.");
            }
        }

        private void RemoveBackgroundTile(MapCursor cursor, Item hammer)
        {
            if (!CheckReach(cursor.Grid)) return;

            _player.Swing(hammer, cursor.TileCenter);
            Drop(cursor, _map.RemoveBackgroundTile(cursor.TileId));
            _player.UseCooldown = GetToolTime(BackgroundHammerTime);
        }

        private void PlaceTile(MapCursor cursor, Item item, int slotIndex)
        {
            if (!CheckReach(cursor.Grid)) return;
            // What is planted needs its own ground, and says so below
            bool isPlanted = TreeSpecies.FromSapling(item.TileId) != null || PlantSpecies.FromSprout(item.TileId) != null || item.TileId == (int)TileType.Cactus;
            // So does a rope, which can also be used on what holds it
            bool isRope = RopeHelper.IsRope(Global.ReferenceTiles[item.TileId]);
            bool isPlate = WiringManager.IsPlate(item.TileId);
            if (!isPlanted && !isRope && !isPlate && !CheckSupport(cursor.Grid, false)) return;

            if (_map.PlaceTile(cursor.ChunkId, cursor.TileId, item.TileId))
            {
                _player.RemoveItemFromSlot(slotIndex, 1);
                _map.tileShadeMgr.MarkDirty();
                _player.UseCooldown = item.UseTime;
            }
            else if (TreeSpecies.FromSapling(item.TileId) is TreeSpecies species)
            {
                string soil = species.IsCrystal ? "quartz" : species == TreeSpecies.Fungal ? "fungal grass" : species.GrowsOn((int)TileType.Sand) ? "grass, dark forest grass, void grass, ash grass, sand or snow" : "grass";
                string seed = species.IsCrystal ? "Crystal seeds" : species == TreeSpecies.Fungal ? "Fungus" : species == TreeSpecies.Common ? "Tree seeds" : "Ipe seeds";
                Hint($"{seed} can only be planted on flat {soil} with nothing above it.");
            }
            else if (PlantSpecies.FromSprout(item.TileId) is PlantSpecies plant)
            {
                string soil = plant == PlantSpecies.Sunpetal ? "grass" : plant == PlantSpecies.Emberbloom ? "fungal grass" : "stone or dirt";
                Hint($"{item.Name}s can only be planted on flat {soil} with nothing above it.");
            }
            else if (item.TileId == (int)TileType.Cactus)
            {
                Hint("Cacti can only be planted on flat sand, with nothing above it and no other cactus next to it.");
            }
            else if (isPlate)
            {
                if (_map.GetTileByGlobalId(cursor.TileId) is Tile place && _map.IsPlateWithoutFloor(place)) Hint("Pressure plates need the flat top of a block.");
            }
            else if (isRope)
            {
                if (_map.GetTileByGlobalId(cursor.TileId) is Tile place && _map.IsRopeWithoutHold(place)) Hint("Ropes can only hang from a ceiling, a platform or another rope.");
            }
            else if (_map.GetTileByGlobalId(cursor.TileId) is Tile tile && _map.IsSomeoneInTheWay(tile, item.TileId))
            {
                Hint("Someone is in the way.");
            }
        }

        private void SowGrass(MapCursor cursor, Item seed, TileType grass, int slotIndex)
        {
            if (!CheckReach(cursor.Grid)) return;

            var tile = _map.GetTileByGlobalId(cursor.TileId);
            if (_map.SowGrass(tile, grass))
            {
                _player.RemoveItemFromSlot(slotIndex, 1);
                _map.tileShadeMgr.MarkDirty();
                _player.UseCooldown = seed.UseTime;
            }
            // While the button is held, the cursor is still on what was just sown
            else if (tile?.TileId != (int)grass)
            {
                var soil = Global.ReferenceItems.First(item => item.IsTile && item.TileId == (int)GrassManager.GetSoilOf((int)grass));
                string lava = GrassManager.IsLavaProof((int)grass) ? "" : ", away from lava";
                Hint($"{seed.Name}s only grow on {soil.Name.ToLowerInvariant()} that touches air{lava}.");
            }
        }

        private void PlaceItem(MapCursor cursor, Item item, int slotIndex)
        {
            if (!CheckReach(cursor.Grid)) return;

            if (_map.PlaceItem(cursor.ChunkId, cursor.TileId, item))
            {
                _player.RemoveItemFromSlot(slotIndex, 1);
                _map.tileShadeMgr.MarkDirty();
            }
            // Also after a failed attempt, so holding the button doesn't flood the log
            _player.UseCooldown = item.UseTime;
        }

        private void Throw(MapCursor cursor, Item item, int slotIndex)
        {
            _bombs.Throw(item, cursor.Position);
            _player.RemoveItemFromSlot(slotIndex, 1);
            _player.UseCooldown = item.UseTime;
        }

        private void Fish(MapCursor cursor, Item rod)
        {
            _fishing.Use(rod, cursor.Position);
            _player.UseCooldown = rod.UseTime;
        }

        private void Drink(Item item, int slotIndex)
        {
            if (TryDrink(item)) _player.RemoveItemFromSlot(slotIndex, 1);
        }

        private bool TryCallBoss(Item lure)
        {
            if (_mobs?.CallBoss(lure) != true) return false;

            _player.UseCooldown = lure.UseTime;
            return true;
        }

        private void CallCompanion(Item item)
        {
            bool isHere = _player.ToggleCompanion(item);
            _map.Notify(isHere ? $"Your {item.Companion.ToLowerInvariant()} is with you" : $"Your {item.Companion.ToLowerInvariant()} went back to rest", Color.LightGreen, HintTime);
            _player.UseCooldown = item.UseTime;
        }

        private bool TryDrink(Item item)
        {
            Vector2 destination = _map.SpawnPoint;
            if (item.Potion.Teleports == TeleportDestination.Random && !TeleportFinder.TryFind(_map, _player.GetRectangle().Size, _random, out destination))
            {
                Hint("There is nowhere to go.");
                return false;
            }
            if (item.Potion.Brings is WorldEvent planned && _map.events.Planned == planned)
            {
                Hint($"A {planned.ToString().ToLowerInvariant()} is already on its way.");
                return false;
            }
            if (!_player.Drink(item.Potion, out string problem))
            {
                if (problem != null) Hint(problem);
                return false;
            }
            if (item.Potion.Brings is WorldEvent worldEvent)
            {
                _map.events.Plan(worldEvent);
                _map.Notify($"The next dusk will bring a {worldEvent.ToString().ToLowerInvariant()}", Color.OrangeRed, HintTime);
            }
            if (item.Potion.Teleports != null)
            {
                var before = _player.GetRectangle();
                // Or what is flying to the player would follow through the whole world
                _map.pickups.DropFlying(_map);
                _player.Teleport(destination);
                _player.velocity = Vector2.Zero;
                Teleported?.Invoke(before, _player.GetRectangle());
            }
            _player.UseCooldown = item.UseTime;
            return true;
        }

        /// <summary>Fills an empty bucket with the liquid under the cursor, or pours a full one there.</summary>
        private void UseBucket(MapCursor cursor, Item bucket, int slotIndex)
        {
            var tile = _map.GetTileAt(cursor.GridX, cursor.GridY);
            if (tile == null) return;
            if (!CheckReach(cursor.Grid)) return;

            LiquidType content; // after using it
            if (bucket.BucketLiquid == LiquidType.None)
            {
                if (!_map.water.TryFillBucket(tile, out content))
                {
                    if (tile.Water > 0) Hint("There is not enough here to fill the bucket.");
                    return;
                }
            }
            else
            {
                content = LiquidType.None;
                if (!_map.water.TryEmptyBucket(tile, bucket.BucketLiquid))
                {
                    Hint("The bucket can't be emptied here.");
                    return;
                }
            }

            var newBucket = Global.ReferenceItems.First(i => i.ToolAction == ToolAction.Bucket && i.BucketLiquid == content);
            if (!_player.ReplaceItemInSlot(slotIndex, newBucket)) DropAtPlayer(newBucket, 1);
            _player.UseCooldown = bucket.UseTime;
        }

        private void UseTool(MapCursor cursor, Item item, Enchantment? enchantment)
        {
            int useTime = item.UseTime;
            if (item.ToolAction == ToolAction.RangedWeapon)
            {
                Item ammo = item; // those that need none throw themselves
                if (item.RequiresAmmo)
                {
                    if (!_player.HasAmmo(item.RequiredAmmoType, out var ammoStack))
                    {
                        _map.Notify("No ammunition!", Color.Red, HintTime);
                        return;
                    }
                    ammo = ammoStack.Item;
                }
                _projectiles.Shoot(item, ammo, cursor.Position, enchantment);
                if (item.RequiresAmmo && !SavesAmmo()) _player.ConsumeAmmo(item.RequiredAmmoType);
            }
            else if (item.ToolAction == ToolAction.CastSpell)
            {
                if (!_player.TrySpendMana(item.ManaCost))
                {
                    _map.Notify("Not enough mana!", Color.Red, HintTime);
                    return;
                }
                _projectiles.Cast(item, cursor.Position, enchantment);
            }
            else if (item.ToolAction == ToolAction.LayWire)
            {
                if (!LayWire(cursor, item)) return;
            }
            else if (item.ToolAction is ToolAction.MeleeWeapon or ToolAction.CatchCritter)
            {
                // The damage is dealt during the swing, see Player.HitMobs, and critters are caught, see MobManager.CatchCritters
                _player.Swing(item, cursor.Position, enchantment);
            }
            else
            {
                if (!CheckReach(cursor.Grid)) return;

                _player.Swing(item, cursor.TileCenter);

                var spilled = new List<InventoryItem>();
                bool hasShears = _player.OwnedItems.Any(owned => owned.ToolAction == ToolAction.CutLeaves);
                var dropped = _map.PerformActionOnTile(cursor.ChunkId, cursor.TileId, item.ToolAction, item, spilled, hasShears);
                foreach (var stack in spilled) _map.pickups.Spawn(cursor.TileCenter, stack.Item, stack.Quantity, _player, stack.Enchantment);
                Drop(cursor, dropped);
                useTime = GetToolTime(useTime);
            }
            _player.UseCooldown = useTime;
        }

        private bool LayWire(MapCursor cursor, Item pliers)
        {
            var tile = _map.GetTileAt(cursor.GridX, cursor.GridY);
            // While the button is held, the cursor is still on what was just laid
            if (tile == null || WiringManager.HasWire(tile, WireColor) || !CheckReach(cursor.Grid)) return false;
            if (_player.CountItem((int)Items.Wire) == 0)
            {
                Hint("You have no wire left.");
                return false;
            }

            _map.wiring.Lay(cursor.Grid, WireColor);
            _player.ConsumeItem((int)Items.Wire, 1);
            _player.Swing(pliers, cursor.TileCenter);
            return true;
        }

        /// <summary>Cuts the wire under the cursor with the pliers in use, if it has the <see cref="WireColor"/>, and gives it back. Can be called all the time while the button is held.</summary>
        /// <param name="selectedSlot">The selected slot of the action bar.</param>
        /// <returns>False if there is nothing to cut, so the button does what it does without pliers.</returns>
        public bool CutWire(MapCursor cursor, int selectedSlot)
        {
            var pliers = _player.GetItemInSlot(_player.GetSlotInUse(selectedSlot))?.Item;
            if (pliers?.ToolAction != ToolAction.LayWire || !WiringManager.HasWire(_map.GetTileAt(cursor.GridX, cursor.GridY), WireColor)) return false;
            if (_player.UseCooldown > 0 || !CheckReach(cursor.Grid)) return true;

            _map.wiring.Cut(cursor.Grid, WireColor);
            Return(new InventoryItem(Global.ReferenceItems[(int)Items.Wire], 1));
            _player.Swing(pliers, cursor.TileCenter);
            _player.UseCooldown = pliers.UseTime;
            return true;
        }

        /// <summary>The time a pickaxe, a hammer or shears take, in milliseconds.</summary>
        private int GetToolTime(int useTime) => (int)MathF.Round(useTime / (1f + _player.ActiveBonuses.ToolSpeed));

        private bool SavesAmmo()
        {
            float chance = _player.ActiveBonuses.AmmoSaving;
            return chance > 0f && _random.NextDouble() < chance;
        }

        /// <summary>Drops items at the tile under the cursor, those of the same kind together.</summary>
        private void Drop(MapCursor cursor, List<Item> items)
        {
            foreach (var drop in items.GroupBy(i => i)) _map.pickups.Spawn(cursor.TileCenter, drop.Key, drop.Count(), _player);
        }

        private void DropAtPlayer(Item item, int quantity, Enchantment? enchantment = null) =>
            _map.pickups.Spawn(_player.GetRectangle().Center.ToVector2(), item, quantity, _player, enchantment);

        /// <summary>Whether the player is close enough to change or use a tile. If not, a message says so.</summary>
        private bool CheckReach(Point tile)
        {
            if (_player.CanReach(tile)) return true;

            Hint("You are too far away!");
            return false;
        }

        /// <summary>Whether a block placed there would be attached to something. If not, a message says so.</summary>
        private bool CheckSupport(Point tile, bool onBackground)
        {
            if (!_map.IsInMidAir(tile, onBackground)) return true;

            Hint("Blocks can't be placed in mid-air.");
            return false;
        }

        private void Hint(string message) => _map.Notify(message, Color.Yellow, HintTime);
    }
}
