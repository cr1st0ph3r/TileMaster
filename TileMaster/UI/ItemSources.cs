using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Map;
using TileMaster.Model;
using TileMaster.WorldGeneration;

namespace TileMaster.UI
{
    /// <summary>One of the ways to get an item.</summary>
    /// <param name="Kind">What has to be done for it, e.g. "Dropped by".</param>
    /// <param name="Text">The rest of it, e.g. "Zombie, 8% (anywhere, in the dark)".</param>
    public sealed record ItemSource(string Kind, string Text)
    {
        public override string ToString() => $"{Kind}: {Text}";
    }

    /// <summary>
    /// Finds where every item comes from, for the <see cref="ItemBrowserWindow"/>. Nearly all of it follows from the JSON files and
    /// <see cref="WorldGenRules"/>. Only what the code puts in the world on its own is written here.
    /// </summary>
    public static class ItemSources
    {
        /// <summary>Where the blocks are that the passes of the world generation and the structures place, and the plants. Those of <see cref="WorldGenRules"/> are only here if there is more to tell.</summary>
        private static readonly Dictionary<TileType, string> Places = new()
        {
            [TileType.Dirt] = "the ground, and patches in the rock",
            [TileType.Stone] = "the rock, and patches in the dirt",
            [TileType.Mud] = "patches in the dirt, lake beds, fungal caves, the dark forest",
            [TileType.Clay] = "patches in the dirt and the rock, lake beds",
            [TileType.Sand] = "the desert",
            [TileType.Sandstone] = "the desert",
            [TileType.Cactus] = "the desert",
            [TileType.Snow] = "the tundra forest",
            [TileType.Ice] = "the tundra forest",
            [TileType.VoidDirt] = "the void",
            [TileType.VoidStone] = "the void",
            [TileType.VoidGranite] = "veins in the void",
            [TileType.VoidOre] = "veins in the void",
            [TileType.Quartz] = "geodes",
            [TileType.Amethyst] = "geodes",
            [TileType.Citrine] = "geodes",
            [TileType.Ash] = "the underworld",
            [TileType.Basalt] = "the underworld",
            [TileType.Cobweb] = "the underworld",
            [TileType.DungeonBrick] = "the dungeon",
            [TileType.WoodenBlock] = "buildings",
            [TileType.WoodenPlatform] = "buildings, the dungeon",
            [TileType.RoofTiles] = "buildings",
            [TileType.SlateTiles] = "buildings",
            [TileType.Plaster] = "buildings",
            [TileType.TimberBeam] = "buildings",
            [TileType.Glass] = "buildings",
            [TileType.BorealWoodBlock] = "buildings of the tundra forest",
            [TileType.PalmWoodBlock] = "buildings of the desert",
            [TileType.VoidWoodBlock] = "buildings of the void",
            [TileType.MudBrick] = "buildings of the dark forest",
            [TileType.StoneBrick] = "buildings",
            [TileType.ClayBrick] = "buildings",
            [TileType.SandstoneBrick] = "buildings of the desert",
            [TileType.BasaltBrick] = "buildings of the underworld",
            [TileType.PressurePlate] = "traps of the caves and the dungeon",
            [TileType.DartTrap] = "traps of the caves and the dungeon",
            [TileType.BoulderTrap] = "traps of the caves and the dungeon",
            [TileType.ExplosiveTrap] = "traps of the caves and the dungeon",
            [TileType.TreeTrunk] = "the forest, the dark forest",
            [TileType.IpeTrunk] = "the forest",
            [TileType.YellowIpeBlossom] = "the forest",
            [TileType.PinkIpeBlossom] = "the forest",
            [TileType.PurpleIpeBlossom] = "the forest",
            [TileType.WhiteIpeBlossom] = "the forest",
            [TileType.BorealTrunk] = "the tundra forest",
            [TileType.PalmTrunk] = "the desert",
            [TileType.VoidTrunk] = "the void",
            [TileType.AshTrunk] = "the underworld",
            [TileType.CrystalTrunk] = "geodes",
            [TileType.FungalTrunk] = "fungal caves",
            [TileType.Sunpetal] = "grass on the surface",
            [TileType.Paleroot] = "stone and dirt of the caves",
            [TileType.Emberbloom] = "fungal caves"
        };

        /// <summary>Items that stand in new worlds and can be picked up, besides those of <see cref="Structure.PlacedItems"/>.</summary>
        private static readonly (Items Item, string Place)[] Placed =
        {
            (Items.Chest, "the dungeon"),
            (Items.Torch, "buildings, the dungeon"),
            (Items.Lantern, "buildings, the dungeon"),
            (Items.WoodenDoor, "houses"),
            (Items.Campfire, "houses"),
            (Items.WoodenTable, "houses"),
            (Items.WoodenChair, "houses"),
            (Items.Bookcase, "houses"),
            (Items.Bed, "houses"),
            (Items.PottedFlower, "houses"),
            (Items.GrandfatherClock, "houses"),
            (Items.WoodenFence, "houses"),
            (Items.WallShelf, "houses"),
            (Items.Painting, "houses"),
            (Items.BoneThrone, "the dungeon"),
            (Items.SecretDoor, "the dungeon"),
            (Items.Lever, "the dungeon")
        };

        /// <summary>See <see cref="Manager.MapManager.LoadMap"/>.</summary>
        private static readonly Items[] StartingItems = { Items.CopperPickaxe, Items.BasicSurvivalBook };

        /// <summary>The sources of every item, by its id. Those without any can't be had by playing.</summary>
        /// <param name="difficulty">It changes the chances of the drops of mobs.</param>
        public static ILookup<int, ItemSource> Find(IReadOnlyList<Item> items, IReadOnlyList<ReferenceTile> tiles, IReadOnlyList<Recipe> recipes,
            IReadOnlyList<ReferenceMob> mobs, IReadOnlyList<LootTier> tiers, IReadOnlyList<FishingCatch> catches, Difficulty difficulty)
        {
            return StartingItems.Select(item => ((int)item, new ItemSource("Carried", "from the start of a new world")))
                .Concat(FromRecipes(items, recipes))
                .Concat(FromMobs(items, mobs, difficulty))
                .Concat(FromEvents(difficulty))
                .Concat(FromBiomes(difficulty))
                .Concat(FromChests(tiers))
                .Concat(FromWater(items, catches))
                .Concat(FromBlocks(items, tiles))
                .Concat(FromStructures())
                .ToLookup(source => source.Item1, source => source.Item2);
        }

        private static IEnumerable<(int, ItemSource)> FromRecipes(IReadOnlyList<Item> items, IReadOnlyList<Recipe> recipes)
        {
            foreach (var recipe in recipes)
            {
                string amount = recipe.OutputQuantity > 1 ? $"{recipe.OutputQuantity} " : "";
                string level = recipe.RequiredLevel > 1 ? $", from level {recipe.RequiredLevel} on" : "";
                string ingredients = string.Join(", ", recipe.Ingredients.Select(i => $"{i.Quantity} {i.Name}"));
                yield return (recipe.OutputItemId, new ItemSource("Made", $"{amount}{(recipe.RequiredStation == null ? "by hand" : $"at the {recipe.RequiredStation}")} from {ingredients}{level}"));
            }

            var smelted = SmeltingRules.GetRecipes(recipes, items)
                .SelectMany(recipe => recipe.Outputs.Select(output => (output.ItemId, recipe.Ingredients[0].Name)));
            foreach (var group in smelted.GroupBy(pair => pair.ItemId, pair => pair.Name))
                yield return (group.Key, new ItemSource("Smelted from", string.Join(", ", group)));
        }

        private static IEnumerable<(int, ItemSource)> FromMobs(IReadOnlyList<Item> items, IReadOnlyList<ReferenceMob> mobs, Difficulty difficulty)
        {
            foreach (var mob in mobs)
            {
                string place = MobDetails.DescribePlace(mob, items);
                // As for a new player, so that the drops of every later age say so
                foreach (var drop in MobDetails.For(mob, items, difficulty, Age.Copper).Drops)
                {
                    string amount = drop.Name.Substring(drop.Item.Name.Length);
                    string age = drop.NeededAge == null ? "" : $", from the {drop.NeededAge} Age on";
                    yield return (drop.Item.Id, new ItemSource("Dropped by", $"{mob.Name}{amount}, {drop.Chance}{age} ({place})"));
                }
                if (mob.CaughtItem != null) yield return (mob.CaughtItemId, new ItemSource("Caught", $"{mob.Name}, with a bug net ({place})"));
            }
        }

        private static IEnumerable<(int, ItemSource)> FromEvents(Difficulty difficulty) => WorldEventRules.All.Where(pair => pair.Value.EnemyDrop != null)
            .Select(pair => (pair.Value.EnemyDrop.ItemId, new ItemSource("Dropped by",
                $"any enemy during a {ItemDetails.ToWords(pair.Key.ToString())}, {ToPercent(System.Math.Min(1, DifficultyRules.Of(difficulty).GetLootChance(pair.Value.EnemyDrop.Chance)))}")));

        private static IEnumerable<(int, ItemSource)> FromBiomes(Difficulty difficulty) => BiomeDropRules.All
            .Select(pair => (pair.Value.ItemId, new ItemSource("Dropped by",
                $"any enemy {MobDetails.DescribePlace(new MobSpawnRule { Biome = pair.Key })}, {ToPercent(System.Math.Min(1, DifficultyRules.Of(difficulty).GetLootChance(pair.Value.Chance)))}")));

        private static IEnumerable<(int, ItemSource)> FromChests(IReadOnlyList<LootTier> tiers)
        {
            foreach (var tier in tiers)
            {
                string place = tier.Layer == Layer.Surface ? "on the surface" : $"in the {ItemDetails.ToWords(tier.Layer.ToString())}";
                foreach (var loot in tier.OneOf) yield return (loot.ItemId, Describe(loot, 1.0 / tier.OneOf.Count));
                foreach (var loot in tier.Items) yield return (loot.ItemId, Describe(loot, loot.Chance));

                ItemSource Describe(MobDrop loot, double chance) => new ItemSource("In chests", $"{place}{DescribeAmount(loot.Min, loot.Max)}, {ToPercent(chance)}");
            }
            foreach (var treasure in StructureGenerator.VaultTreasures)
                yield return ((int)treasure, new ItemSource("In chests", $"behind secret doors of the dungeon, {ToPercent(1.0 / StructureGenerator.VaultTreasures.Length)}"));
        }

        private static IEnumerable<(int, ItemSource)> FromWater(IReadOnlyList<Item> items, IReadOnlyList<FishingCatch> catches)
        {
            foreach (var candidate in catches)
            {
                string place = candidate.Biome != null ? MobDetails.DescribePlace(new MobSpawnRule { Biome = candidate.Biome })
                    : candidate.BottomLayer == Layer.Surface ? "on the surface"
                    : candidate.TopLayer > Layer.Surface ? $"from the {ItemDetails.ToWords(candidate.TopLayer.ToString())} down"
                    : "nearly anywhere";
                if (candidate.MinWater > 0) place += $", in at least {candidate.MinWater} tiles of water";
                if (candidate.MinBait > 0) place += $", with a bait power of {candidate.MinBait} or more";
                yield return (candidate.ItemId, new ItemSource("Fished", place));
            }

            foreach (var bucket in items.Where(item => item.BucketLiquid != LiquidType.None))
                yield return (bucket.Id, new ItemSource("Filled", $"with an empty bucket, from {ItemDetails.ToWords(bucket.BucketLiquid.ToString())}"));
        }

        private static IEnumerable<(int, ItemSource)> FromBlocks(IReadOnlyList<Item> items, IReadOnlyList<ReferenceTile> tiles)
        {
            foreach (var tile in tiles)
            {
                string place = FindPlace((TileType)tile.TileId);
                string name = ItemDetails.ToWords(tile.Name);
                string where = place == null ? "" : $" ({place})";
                if (tile.DropItem != null)
                {
                    string tool = tile.RequiredTool is Item required ? $", with the {required.Name} or better" : "";
                    yield return (FindId(tile.DropItem), new ItemSource("Mined", $"{name}{DescribeAmount(tile.DropMin, tile.DropMax)}{where}{tool}"));
                }
                // A block that is in no new world only gives back what placed it
                else if (place != null && items.FirstOrDefault(item => item.IsTile && item.TileId == tile.TileId) is Item block)
                {
                    yield return (block.Id, new ItemSource("Mined", place));
                }
                if (tile.BonusDropItem != null)
                {
                    yield return (FindId(tile.BonusDropItem), new ItemSource("Mined", $"{name}{DescribeAmount(tile.BonusDropMin, tile.BonusDropMax)}, {ToPercent(tile.BonusDropChance)}{where}"));
                }
            }
            yield return ((int)Items.Leaves, new ItemSource("Cut", "leaves of trees, with shears"));

            int FindId(string name) => items.First(item => item.Name == name).Id;
        }

        private static IEnumerable<(int, ItemSource)> FromStructures() => Structure.PlacedItems.Values
            .Select(item => (Item: item, Place: "buildings")).Concat(Placed)
            .GroupBy(placed => placed.Item, placed => placed.Place)
            .Select(places => ((int)places.Key, new ItemSource("Picked up", string.Join(", ", places))));

        /// <summary>Where a block is in new worlds, or null if it isn't.</summary>
        private static string FindPlace(TileType tile)
        {
            if (Places.TryGetValue(tile, out string place)) return place;

            var layers = WorldGenRules.Patches.Concat(WorldGenRules.Soils).Concat(WorldGenRules.Ores)
                .Where(rule => rule.Tile == tile)
                .Aggregate((WorldLayer)0, (all, rule) => all | rule.Layers);
            var names = new List<string>();
            if (layers.HasFlag(WorldLayer.Surface)) names.Add("the surface");
            if (layers.HasFlag(WorldLayer.Dirt)) names.Add("the dirt below the surface");
            if (layers.HasFlag(WorldLayer.Rock)) names.Add("the upper part of the rock");
            if (layers.HasFlag(WorldLayer.Deep)) names.Add("the depths");
            return names.Count == 0 ? null : string.Join(", ", names);
        }

        private static string DescribeAmount(int min, int max) => max == 1 ? "" : min == max ? $" ({min})" : $" ({min}-{max})";

        private static string ToPercent(double chance) => (chance * 100).ToString("0.##", CultureInfo.InvariantCulture) + "%";
    }
}
