using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Model;

namespace TileMaster.UI
{
    /// <summary>What the player is told about an item. Only what matters for that kind of item is included.</summary>
    /// <param name="Kind">What the item is, e.g. "Melee weapon".</param>
    /// <param name="Stats">One line each, e.g. "Damage: 12".</param>
    /// <param name="Description">The description of the item, or null if it has none.</param>
    public sealed record ItemDetails(string Name, string Kind, IReadOnlyList<string> Stats, string Description)
    {
        /// <param name="items">Every item, to find which ammunition goes with which weapon.</param>
        /// <param name="recipes">Every recipe, to find what the item is used for.</param>
        /// <param name="enchantment">What this one is enchanted with, or null.</param>
        public static ItemDetails For(Item item, IReadOnlyList<Item> items, IReadOnlyList<Recipe> recipes, Enchantment? enchantment = null)
        {
            var stats = new List<string>();

            // Placeable items are placed when used, even if they are also marked as tools (e.g., Anvil)
            bool isUsedAsTool = item.IsTool && !item.IsTile && !item.IsPlaceable;
            if (item.IsWeapon)
            {
                stats.Add($"Damage: {item.WeaponDamage}");
                if (item.WeaponKnockback > 0) stats.Add($"Knockback: {item.WeaponKnockback}");
                if (item.IsRangedWeapon && item.RangedDistance > 0) stats.Add($"Range: up to {item.RangedDistance} blocks");
                if (item.ManaCost > 0) stats.Add($"Mana: {item.ManaCost}");
                if (!item.IsAmmo && item.HitDebuff is HitDebuff spellDebuff) stats.Add(Describe(spellDebuff));
                if (item.RequiresAmmo) AddNames(stats, "Ammo", items.Where(i => i.IsAmmo && i.AmmoType == item.RequiredAmmoType).Select(i => i.Name));
            }
            else if (isUsedAsTool && item.ToolAction == ToolAction.MineBlock)
            {
                stats.Add($"Mining power: {item.ToolPower}");
            }
            if (item.HookReach > 0) stats.Add($"Reach: {item.HookReach} blocks");
            if (item.IsFishingRod) AddNames(stats, "Bait", items.Where(i => i.BaitPower > 0).Select(i => i.Name));
            if (item.BaitPower > 0) stats.Add($"Bait power: {item.BaitPower}");
            if (isUsedAsTool) stats.Add($"Use time: {Number(item.UseTime / 1000.0)} s");

            if (item.IsAmmo)
            {
                // It is added to that of the weapon
                if (item.WeaponDamage > 0) stats.Add($"Damage: +{item.WeaponDamage}");
                if (item.WeaponKnockback > 0) stats.Add($"Knockback: +{item.WeaponKnockback}");
                if (item.HitDebuff is HitDebuff debuff) stats.Add(Describe(debuff));
                AddNames(stats, "Ammo for", items.Where(i => i.RequiresAmmo && i.RequiredAmmoType == item.AmmoType).Select(i => i.Name));
            }

            if (IsBlock(item) || IsPlatform(item)) stats.Add($"Hardness: {Global.ReferenceTiles[item.TileId].Hardness}");
            if (item.IsTile && Global.ReferenceTiles[item.TileId].RequiredTool is Item required) stats.Add($"Mined with: {required.Name} or better");
            if (item.IsPlaceable && (item.Width > 1 || item.Height > 1)) stats.Add($"Size: {item.Width} x {item.Height} blocks");
            if (item.Defense > 0) stats.Add($"Defense: {item.Defense}");
            stats.AddRange(BonusDetails.Describe(item).Select(BonusDetails.ToLine));
            if (enchantment != null) stats.Add($"Enchanted with {BonusDetails.Describe(enchantment.Value)}");
            if (item.Enchantment is Enchantment scroll)
            {
                stats.Add(BonusDetails.Describe(scroll));
                stats.Add($"For: {GetGearName(EnchantmentRules.For(scroll).Slot)}");
            }
            foreach (var set in Global.ItemSets.Where(s => s.ItemIds.Contains(item.Id)))
            {
                string condition = $"with all {set.ItemIds.Count} pieces";
                if (set.Defense > 0) stats.Add($"{set.Name}: +{set.Defense} defense {condition}");
                if (set.BlastProof) stats.Add($"{set.Name}: survives explosive traps {condition}");
                stats.AddRange(BonusDetails.Describe(set).Select(bonus => $"{set.Name}: {bonus} {condition}"));
            }
            if (item.IsLightSource) stats.Add(DescribeLight(item));
            if (item.GivesWarmth) stats.Add($"Warms: up to {Map.Map.WarmthRange} blocks away, {string.Join(", ", BonusDetails.Describe(StatusEffectRules.For(StatusEffect.Warm)))}");
            if (item.StopsEnemies) stats.Add($"No enemies appear while you are within {Map.Map.DreamcatcherRange} blocks of it");
            if (item.Potion?.Heals > 0)
            {
                stats.Add($"Heals: {item.Potion.Heals}");
                stats.Add($"Next healing after: {Number(Potion.HealingCooldown)} s");
            }
            if (item.Potion?.Mana > 0) stats.Add($"Restores: {item.Potion.Mana} mana");
            if (item.Potion?.Teleports is TeleportDestination destination) stats.Add($"Takes you to: {(destination == TeleportDestination.Random ? "a random place of the world" : "where you started")}");
            if (item.Potion?.Brings is WorldEvent worldEvent) stats.Add($"Brings: a {worldEvent.ToString().ToLowerInvariant()} at the next dusk");
            if (item.Potion?.Effect != null) stats.Add($"Lasts: {(item.Potion.Seconds < 60 ? $"{Number(item.Potion.Seconds)} s" : $"{Number(item.Potion.Seconds / 60)} min")}");

            if (item.SummonsBoss != null) stats.Add($"Calls: {item.SummonsBoss}");
            if (item.Companion != null && Global.ReferenceMobs.Find(mob => mob.Name == item.Companion) is ReferenceMob companion) stats.Add($"Damage: {companion.AttackPower} to {companion.MaxAttackPower}");

            if (item.Glow != null) stats.Add($"Shines: {Number(item.Glow.Seconds / 60)} min after throwing it, also underwater");

            if (item.Explosive != null)
            {
                if (item.Explosive.Creates is TileType created) stats.Add($"Creates: {item.Explosive.Amount} blocks of {created.ToString().ToLowerInvariant()}");
                else stats.Add($"Damage: up to {item.Explosive.Damage}");
                stats.Add($"Explodes: {Number(item.Explosive.Fuse)} s after it touches something");
            }

            AddNames(stats, "Makes", recipes.Where(r => r.RequiredStation == item.Name).Select(r => GetName(r.OutputItemId, items)));
            AddNames(stats, "Used to make", recipes.Where(r => r.Ingredients.Any(i => i.Accepts(item.Id))).Select(r => GetName(r.OutputItemId, items)));
            // Enchanted gear is never used up
            if (enchantment == null && SmeltingRules.For(item, recipes, items) is Recipe smelting)
            {
                AddNames(stats, "Smelts into", smelting.Outputs.Select(o => $"{o.Quantity} {GetName(o.ItemId, items)}"));
            }

            return new ItemDetails(item.Name, GetKind(item), stats, string.IsNullOrWhiteSpace(item.Description) ? null : item.Description);
        }

        private static string Describe(HitDebuff debuff) =>
            $"{BonusDetails.ToLine(ToWords(debuff.Type.ToString()))}: {(debuff.Chance < 1 ? $"{Number(debuff.Chance * 100)}% chance, " : "")}for {Number(debuff.Seconds)} s";

        private static string GetKind(Item item)
        {
            if (item.EquipmentType is EquipmentType worn) return GetName(worn);
            if (item.IsWeapon) return item.Style switch
            {
                CombatStyle.Magic => "Spell book",
                CombatStyle.Ranged => "Ranged weapon",
                _ => "Melee weapon"
            };
            if (item.IsAmmo) return "Ammunition";
            if (item.Potion != null) return item.Potion.IsMeal ? "Food" : "Potion";
            if (item.SummonsBoss != null) return "Boss lure";
            if (item.Companion != null) return "Companion";
            if (item.HookReach > 0) return "Grappling hook";
            if (item.IsFish) return "Fish";
            if (item.BaitPower > 0) return "Bait";
            if (item.Book != null) return "Book";
            if (item.Enchantment != null) return "Enchantment scroll";
            if (item.Explosive != null) return "Explosive";
            if (item.Glow != null) return "Glowstick";
            if (item.IsContainer) return "Container";
            if (item.IsDoor) return "Door";
            if (item.IsLever) return "Trigger";
            if (item.IsInteractive) return "Crafting station";
            if (item.IsTile && WiringManager.IsTrap(item.TileId)) return "Trap";
            if (item.IsTile && WiringManager.IsPlate(item.TileId)) return "Trigger";
            if (IsBlock(item)) return "Block";
            if (IsPlatform(item)) return "Platform";
            if (item.IsTile && Global.ReferenceTiles[item.TileId].IsClimbable) return "Rope";
            if (item.IsTile || item.Sows != null) return "Plant";
            if (item.IsLightSource) return "Light source";
            if (item.IsPlaceable) return "Placeable";
            return item.IsTool ? "Tool" : "Material";
        }

        /// <summary>A name like "VoidFlames" as "void flames".</summary>
        public static string ToWords(string name) => Regex.Replace(name, "(?<=[a-z])(?=[A-Z])", " ").ToLowerInvariant();

        /// <summary>What an item worn there is called.</summary>
        public static string GetName(EquipmentType type) => type switch
        {
            EquipmentType.Head => "Headgear",
            EquipmentType.Chest => "Chestpiece",
            EquipmentType.Legs => "Leggings",
            EquipmentType.Feet => "Boots",
            EquipmentType.Hands => "Gloves",
            _ => "Accessory",
        };

        /// <summary>What the gear that is worn there is called, or weapons for null.</summary>
        public static string GetGearName(EquipmentType? slot) => slot switch
        {
            null => "weapons",
            EquipmentType.Chest => "chestpieces",
            EquipmentType.Accessory => "rings",
            _ => GetName(slot.Value).ToLowerInvariant()
        };

        private static bool IsBlock(Item item) => item.IsTile && Global.ReferenceTiles[item.TileId].IsSolid;

        private static bool IsPlatform(Item item) => item.IsTile && Global.ReferenceTiles[item.TileId].IsPlatform;

        private static string DescribeLight(Item item)
        {
            string light = string.IsNullOrEmpty(item.LightColorName) ? "white" : ToWords(item.LightColorName);
            if (item.LightIntensity > 1f) light = "bright " + light;
            if (item.IsFlickeringLight) light += ", flickering";
            if (item.LightsOnlyWhenActive && !item.GivesWarmth) light += ", only while working";
            if (item.EquipmentType != null) light += ", only while worn";
            if (item.GoesOutUnderwater || item.GivesWarmth) light += ", goes out underwater";
            return "Light: " + light;
        }

        private static string GetName(int itemId, IReadOnlyList<Item> items) => items.First(i => i.Id == itemId).Name;

        private static void AddNames(List<string> stats, string label, IEnumerable<string> names)
        {
            string list = string.Join(", ", names.Distinct());
            if (list.Length > 0) stats.Add($"{label}: {list}");
        }

        private static string Number(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
