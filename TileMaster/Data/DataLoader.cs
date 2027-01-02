using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Model;

namespace TileMaster.Data
{
    public static class DataLoader
    {
        /// <summary>
        /// Loads tile types from a JSON file and their associated textures.
        /// </summary>
        /// <param name="content"></param>
        /// <returns></returns>
        public static List<ReferenceTile> LoadTilesTypes(ContentManager content)
        {
            var json = System.IO.File.ReadAllText(Global.TileDataLocation);
            var Tiles = JsonConvert.DeserializeObject<List<ReferenceTile>>(json);

            if (content == null)
            {
                return Tiles;
            }

            var tilePath = "Tiles";

            //load the texture
            foreach (var tile in Tiles.ToList())
            {
                try
                {
                    //we shall not store the texture on the reference tiles
                    //tile.Texture = content.Load<Texture2D>($"{tilePath}/{tile.TextureName}/{tile.TextureName}");

                }
                catch (ContentLoadException exc)
                {
                    // If content loading fails (e.g. in a test environment), we just skip textures
                    System.Diagnostics.Debug.WriteLine($"Failed to load textures for tile: {tile.Name}");
                }
            }
            return Tiles;
        }

        /// <summary>
        /// Loads item definitions from a JSON file and their associated textures.
        /// </summary>
        /// <param name="content"></param>
        /// <returns></returns>
        public static List<Item> LoadItems(ContentManager content)
        {
            var items = ParseItems(System.IO.File.ReadAllText(Global.ItemsDataLocation));

            foreach (var item in items)
            {
                if (!string.IsNullOrEmpty(item.LightColorName))
                {
                    var prop = typeof(Color).GetProperty(item.LightColorName);
                    if (prop != null)
                    {
                        item.LightColor = (Color)prop.GetValue(null, null);
                    }
                }
            }

            if (content == null)
            {
                return items;
            }

            var tilePath = "Items";

            //load the texture
            foreach (var item in items.ToList())
            {
                try
                {
                    if (item.IsTile)
                    {
                        item.Texture = Global.ReferenceTiles[item.TileId].Texture;

                        // Sync hardness from item to reference tile if provided in Items.json
                        if (item.Hardness != 100)
                        {
                            Global.ReferenceTiles[item.TileId].Hardness = item.Hardness;
                        }
                    }
                    else if (!string.IsNullOrEmpty(item.TextureName))
                    {
                        string folder = item.VariantOf ?? item.Name;
                        item.Texture = content.Load<Texture2D>($"{tilePath}/{folder}/{item.TextureName}");
                        if (!string.IsNullOrEmpty(item.ActiveTextureName))
                        {
                            item.ActiveTexture = content.Load<Texture2D>($"{tilePath}/{folder}/{item.ActiveTextureName}");
                        }
                        if (!string.IsNullOrEmpty(item.ChainTextureName))
                        {
                            item.ChainTexture = content.Load<Texture2D>($"{tilePath}/{folder}/{item.ChainTextureName}");
                        }
                        if (!string.IsNullOrEmpty(item.OpenTextureName))
                        {
                            item.OpenTexture = content.Load<Texture2D>($"{tilePath}/{folder}/{item.OpenTextureName}");
                        }
                        if (!string.IsNullOrEmpty(item.UprightTextureName))
                        {
                            item.UprightTexture = content.Load<Texture2D>($"{tilePath}/{folder}/{item.UprightTextureName}");
                        }
                        if (!string.IsNullOrEmpty(item.UnlitTextureName))
                        {
                            item.UnlitTexture = content.Load<Texture2D>($"{tilePath}/{folder}/{item.UnlitTextureName}");
                        }
                        if (!string.IsNullOrEmpty(item.UnlitUprightTextureName))
                        {
                            item.UnlitUprightTexture = content.Load<Texture2D>($"{tilePath}/{folder}/{item.UnlitUprightTextureName}");
                        }
                    }
                }
                catch (Exception exc)
                {
                    // The item can still be used, but it isn't seen in the world
                    System.Diagnostics.Debug.WriteLine($"Failed to load textures for item {item.Name}: {exc.Message}");
                }
            }
            return items;
        }

        /// <summary>
        /// Reads items from JSON, giving to each variant what it doesn't say from the item it is like.
        /// </summary>
        /// <exception cref="JsonException">The JSON is malformed, or has unknown or repeated properties.</exception>
        /// <exception cref="System.IO.InvalidDataException">
        /// A variant is of an item that doesn't exist, or that is itself a variant, an item has bonuses that would do nothing, a book has no text, or an explosive has no power or fuse, or can't create what it says, or a glowstick doesn't last, or a trail has invalid values, or a spell has no mana cost, or a debuff has invalid values or would do nothing, or a bait has an invalid power, or a meal gives the effect of a potion or the other way around.
        /// </exception>
        public static List<Item> ParseItems(string json)
        {
            // Strict, so that a typo is reported instead of being ignored
            var array = JArray.Parse(json, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
            var serializer = JsonSerializer.Create(new JsonSerializerSettings { MissingMemberHandling = MissingMemberHandling.Error });
            var items = new List<Item>();
            foreach (var data in array)
            {
                var complete = data;
                if ((string)data[nameof(Item.VariantOf)] is string original)
                {
                    Exception Invalid(string problem) => new System.IO.InvalidDataException($"Item \"{(string)data[nameof(Item.Name)]}\", VariantOf \"{original}\": {problem}");

                    var source = array.FirstOrDefault(other => (string)other[nameof(Item.Name)] == original) ?? throw Invalid("there is no item with this name.");
                    if (source[nameof(Item.VariantOf)] != null) throw Invalid("it is also a variant.");

                    complete = source.DeepClone();
                    foreach (var property in ((JObject)data).Properties()) complete[property.Name] = property.Value.DeepClone();
                }
                var item = complete.ToObject<Item>(serializer);
                var useless = item.EquipmentType != null || item.IsWeapon ? Enumerable.Empty<string>()
                    : item.GetKinds().Where(kind => !(item.IsAmmo && kind == nameof(Bonuses.BonusDamage)));
                if (useless.Any()) throw new System.IO.InvalidDataException($"Item \"{item.Name}\": {string.Join(", ", useless)} would do nothing, because it is not worn nor a weapon.");
                if (item.Book != null && !item.Book.Any(paragraph => !string.IsNullOrWhiteSpace(paragraph))) throw new System.IO.InvalidDataException($"Item \"{item.Name}\": the Book has no text.");
                if (item.Explosive != null && !(item.Explosive.Power > 0 && item.Explosive.Fuse > 0)) throw new System.IO.InvalidDataException($"Item \"{item.Name}\": the Power and the Fuse of its Explosive must be above 0.");
                if (item.Glow != null && !(item.Glow.Seconds > 0)) throw new System.IO.InvalidDataException($"Item \"{item.Name}\": the Seconds of its Glow must be above 0.");
                if (item.Potion?.Effect is StatusEffect given && item.Potion.IsMeal != Potion.MealEffects.Contains(given)) throw new System.IO.InvalidDataException($"Item \"{item.Name}\": meals, and only them, give one of the effects {string.Join(", ", Potion.MealEffects)}.");
                if (item.BaitPower < 0 || item.BaitPower > 100) throw new System.IO.InvalidDataException($"Item \"{item.Name}\": its BaitPower must be from 0 to 100.");
                if (item.Trail is { IsValid: false }) throw new System.IO.InvalidDataException($"Item \"{item.Name}\": its Trail needs Colors with names of colors, and a Width, Seconds and Spacing above 0.");
                if (item.ManaCost < 0 || item.ManaCost > 0 != (item.IsTool && item.IsWeapon && item.ToolAction == ToolAction.CastSpell)) throw new System.IO.InvalidDataException($"Item \"{item.Name}\": a ManaCost above 0 and a ToolAction that casts a spell need each other, in a tool that is a weapon.");
                if (item.HitDebuff != null)
                {
                    if (!item.HitDebuff.IsValid) throw new System.IO.InvalidDataException($"Item \"{item.Name}\": the Seconds of its HitDebuff must be above 0, and its Chance above 0 and up to 1.");
                    if (!(item.IsAmmo || item.ManaCost > 0 || item.IsWeapon && item.ToolAction is ToolAction.MeleeWeapon or ToolAction.RangedWeapon) || !StatusEffectRules.For(item.HitDebuff.Type).AffectsMobs) throw new System.IO.InvalidDataException($"Item \"{item.Name}\": its HitDebuff would do nothing, because it is neither ammunition, a spell book, a melee weapon nor one that shoots, or the effect does nothing to mobs.");
                }
                if (item.Explosive?.Creates is TileType created && (item.Explosive.Amount <= 0 || (created != TileType.Water && !Global.ReferenceTiles[(int)created].IsSolid)))
                {
                    throw new System.IO.InvalidDataException($"Item \"{item.Name}\": its Explosive must create water or a solid block, and an Amount above 0.");
                }
                if (item.Sows is TileType sown && !GrassManager.IsGrass((int)sown)) throw new System.IO.InvalidDataException($"Item \"{item.Name}\": what it Sows must be a kind of grass.");
                items.Add(item);
            }
            return items;
        }

        /// <summary>
        /// Loads the item sets from a JSON file.
        /// </summary>
        /// <param name="items">The items that sets can refer to by name.</param>
        public static List<ItemSet> LoadItemSets(IReadOnlyList<Item> items)
        {
            return ParseItemSets(System.IO.File.ReadAllText(Global.ItemSetsDataLocation), items);
        }

        /// <summary>
        /// Reads item sets from JSON, finding the ids of their items.
        /// </summary>
        /// <exception cref="JsonException">The JSON is malformed, or has missing, unknown or repeated properties.</exception>
        /// <exception cref="System.IO.InvalidDataException">A set is not valid, e.g. its items can't all be worn at once.</exception>
        public static List<ItemSet> ParseItemSets(string json, IReadOnlyList<Item> items)
        {
            // Strict, so that a typo is reported instead of being ignored
            var array = JArray.Parse(json, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
            var serializer = JsonSerializer.Create(new JsonSerializerSettings { MissingMemberHandling = MissingMemberHandling.Error });
            var sets = array.ToObject<List<ItemSet>>(serializer);
            var names = new HashSet<string>();

            foreach (var set in sets)
            {
                Exception Invalid(string problem) => new System.IO.InvalidDataException($"Item set \"{set.Name}\": {problem}");

                if (!names.Add(set.Name)) throw Invalid("there is more than one set with this name.");
                if (set.Items.Count < 2) throw Invalid("it needs at least 2 items.");
                if (set.Items.Distinct().Count() < set.Items.Count) throw Invalid("it has the same item more than once.");

                var pieces = set.Items.Select(name => items.FirstOrDefault(i => i.Name == name) ?? throw Invalid($"there is no item named \"{name}\".")).ToList();
                foreach (var group in pieces.GroupBy(item => item.EquipmentType))
                {
                    if (group.Key == null) throw Invalid($"\"{group.First().Name}\" can't be worn.");
                    if (group.Count() > Player.EquipmentSlots.Count(type => type == group.Key)) throw Invalid($"it has more items of type {group.Key} than can be worn at once.");
                }
                set.ItemIds = pieces.Select(item => item.Id).ToList();
            }
            return sets;
        }

        /// <summary>
        /// Loads the crafting recipes from a JSON file.
        /// </summary>
        /// <param name="items">The items that recipes can refer to by name.</param>
        public static List<Recipe> LoadRecipes(IReadOnlyList<Item> items)
        {
            return ParseRecipes(System.IO.File.ReadAllText(Global.RecipesDataLocation), items);
        }

        /// <summary>
        /// Reads recipes from JSON, turning the names of items and groups of materials into ids.
        /// </summary>
        /// <exception cref="JsonException">The JSON is malformed, or has missing, unknown or repeated properties.</exception>
        /// <exception cref="System.IO.InvalidDataException">A recipe is not valid, e.g. it refers to an item that doesn't exist.</exception>
        public static List<Recipe> ParseRecipes(string json, IReadOnlyList<Item> items)
        {
            // Strict, so that a typo is reported instead of being ignored
            var array = JArray.Parse(json, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
            var serializer = JsonSerializer.Create(new JsonSerializerSettings { MissingMemberHandling = MissingMemberHandling.Error });
            var names = new HashSet<string>();
            var recipes = new List<Recipe>();

            foreach (var data in array.ToObject<List<RecipeData>>(serializer))
            {
                Exception Invalid(string problem) => new System.IO.InvalidDataException($"Recipe \"{data.Name}\": {problem}");
                Item Find(string name) => items.FirstOrDefault(i => i.Name == name) ?? throw Invalid($"there is no item named \"{name}\".");

                if (!names.Add(data.Name)) throw Invalid("there is more than one recipe with this name.");
                if (data.Ingredients.Count == 0) throw Invalid("it has no ingredients.");
                if (data.OutputQuantity <= 0) throw Invalid("OutputQuantity must be at least 1.");

                if (data.Level < 1 || data.Level > LevelRules.MaxLevel) throw Invalid($"Level must be from 1 to {LevelRules.MaxLevel}.");

                if (data.Station != null)
                {
                    var station = Find(data.Station);
                    bool worksOverTime = station.IsInteractive && station.InteractionType == InteractionType.Processing;
                    if (!worksOverTime && !(station.IsInteractive && station.InteractionType is InteractionType.Crafting or InteractionType.Enchanting))
                    {
                        throw Invalid($"\"{data.Station}\" is not a station.");
                    }
                    if (worksOverTime && !(data.Time > 0)) throw Invalid($"it needs a Time, because \"{data.Station}\" works over time.");
                    if (worksOverTime && data.Level > 1) throw Invalid($"it can't have a Level, because \"{data.Station}\" works without the player.");
                }

                bool teaches = PracticeRules.GetTree(data.Station) != null;
                if (data.Experience != null && !teaches) throw Invalid("it can't have Experience, because its station teaches no secondary skill.");
                if (data.Experience <= 0) throw Invalid("Experience must be above 0.");

                var recipe = new Recipe(data.Name, Find(data.Output).Id, data.OutputQuantity, data.Station, data.Time) { RequiredLevel = data.Level, Experience = teaches ? data.Experience ?? 20 : 0 };
                foreach (var (name, quantity) in data.Ingredients)
                {
                    if (quantity <= 0) throw Invalid($"the amount of \"{name}\" must be at least 1.");

                    var group = items.Where(i => i.MaterialGroup == name).Select(i => i.Id).ToList();
                    var ingredient = new Ingredient(name, group.Count > 0 ? group : new List<int> { Find(name).Id }, quantity);
                    // The same items would count for both
                    var repeated = recipe.Ingredients.FirstOrDefault(other => other.ItemIds.Any(ingredient.Accepts));
                    if (repeated != null) throw Invalid($"\"{repeated.Name}\" and \"{name}\" can be the same item.");
                    recipe.Ingredients.Add(ingredient);
                }
                recipes.Add(recipe);
            }
            return recipes;
        }

        /// <summary>
        /// Loads the mob definitions from a JSON file.
        /// </summary>
        /// <param name="items">The items that drops can refer to by name.</param>
        public static List<ReferenceMob> LoadMobs(IReadOnlyList<Item> items)
        {
            return ParseMobs(System.IO.File.ReadAllText(Global.MobsDataLocation), items);
        }

        /// <summary>
        /// Reads mobs from JSON, finding the ids of the items they drop.
        /// </summary>
        /// <exception cref="JsonException">The JSON is malformed, or has missing, unknown or repeated properties.</exception>
        /// <exception cref="System.IO.InvalidDataException">A drop, debuff, throw, summon or spawn rule is not valid, e.g. it refers to an item that doesn't exist.</exception>
        public static List<ReferenceMob> ParseMobs(string json, IReadOnlyList<Item> items)
        {
            // Strict, so that a typo is reported instead of being ignored
            var array = JArray.Parse(json, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
            var serializer = JsonSerializer.Create(new JsonSerializerSettings { MissingMemberHandling = MissingMemberHandling.Error });
            var mobs = array.ToObject<List<ReferenceMob>>(serializer);

            foreach (var mob in mobs)
            {
                if (mob.HitDebuff is { IsValid: false }) throw new System.IO.InvalidDataException($"Mob \"{mob.Name}\": the Seconds of HitDebuff must be above 0, and its Chance above 0 and up to 1.");
                if (mob.MobType == MobType.Companion && !(mob.AttackPower > 0 && mob.MaxAttackPower >= mob.AttackPower)) throw new System.IO.InvalidDataException($"Mob \"{mob.Name}\": the AttackPower of a companion must be above 0, and its MaxAttackPower can't be less than it.");
                if (mob.MobType == MobType.Companion && (mob.Movement is not ("Hop" or "Fly") || mob.Spawn != null || mob.IsBoss)) throw new System.IO.InvalidDataException($"Mob \"{mob.Name}\": a companion must have the Movement \"Hop\" or \"Fly\", and can't have a Spawn rule or be a boss.");
                if (mob.Throw == null && mob.OtherThrows.Count > 0) throw new System.IO.InvalidDataException($"Mob \"{mob.Name}\": OtherThrows needs a Throw.");
                foreach (var thrown in mob.AllThrows)
                {
                    Exception InvalidThrow(string problem) => new System.IO.InvalidDataException($"Mob \"{mob.Name}\", Throw: {problem}");

                    if (thrown.Damage <= 0) throw InvalidThrow("Damage must be above 0.");
                    if (!(thrown.Speed > 0)) throw InvalidThrow("Speed must be above 0.");
                    if (!(thrown.Interval > 0)) throw InvalidThrow("Interval must be above 0.");
                    if (!(thrown.MinDistance >= 0 && thrown.MaxDistance > thrown.MinDistance)) throw InvalidThrow("MaxDistance must be above MinDistance, and neither below 0.");
                    if (!(thrown.KeepDistance >= 0 && thrown.KeepDistance < thrown.MaxDistance)) throw InvalidThrow("KeepDistance must be below MaxDistance, and not below 0.");
                    if (thrown.Spell != null)
                    {
                        thrown.SpellId = items.FirstOrDefault(i => i.Name == thrown.Spell && i.ManaCost > 0)?.Id ?? throw InvalidThrow($"there is no book of spells \"{thrown.Spell}\".");
                    }
                }
                if (mob.Movement == "Broom" && (mob.Throw == null || mob.AllThrows.Any(thrown => thrown.KeepDistance <= 0))) throw new System.IO.InvalidDataException($"Mob \"{mob.Name}\": the Movement \"Broom\" needs a Throw, and a KeepDistance in all of them.");
                if (mob.Swing is MobSwing swing && !(swing.Reach > 0 && swing.Interval > 0 && swing.WindUp > 0)) throw new System.IO.InvalidDataException($"Mob \"{mob.Name}\": the Reach, Interval and WindUp of Swing must be above 0.");
                if (mob.Charge is MobCharge charge && !(charge.Damage > 0 && charge.Speed > 0 && charge.Interval > 0 && charge.WindUp > 0 && charge.StunSeconds > 0)) throw new System.IO.InvalidDataException($"Mob \"{mob.Name}\": all of Charge must be above 0.");
                if (mob.Rage is MobRage rage && !(rage.BelowHealth > 0 && rage.BelowHealth < 1 && rage.SpeedFactor > 0)) throw new System.IO.InvalidDataException($"Mob \"{mob.Name}\": the BelowHealth of Rage must be between 0 and 1, and its SpeedFactor above 0.");
                if (mob.Summon?.OnlyEnraged == true && mob.Rage == null) throw new System.IO.InvalidDataException($"Mob \"{mob.Name}\": it would never call for help, because Summon is OnlyEnraged and it has no Rage.");
                if (mob.Summon is MobSummon summon)
                {
                    Exception InvalidSummon(string problem) => new System.IO.InvalidDataException($"Mob \"{mob.Name}\", Summon: {problem}");

                    if (summon.Mobs.Count == 0) throw InvalidSummon("Mobs can't be empty.");
                    if (!(summon.Interval > 0)) throw InvalidSummon("Interval must be above 0.");
                    if (summon.Min < 1 || summon.Max < summon.Min) throw InvalidSummon("Min must be at least 1, and Max can't be less than Min.");
                    if (summon.MaxAlive < 1) throw InvalidSummon("MaxAlive must be at least 1.");
                    summon.References = summon.Mobs.Select(name => mobs.FirstOrDefault(m => m.Name == name) ?? throw InvalidSummon($"there is no mob \"{name}\".")).ToList();
                    if (summon.References.Any(m => m.IsBoss || m.MobType == MobType.Companion)) throw InvalidSummon("a boss can't be called, nor can a companion.");
                }
                if (mob.Spawn != null && !(mob.Spawn.RoostChance >= 0 && mob.Spawn.RoostChance <= 1)) throw new System.IO.InvalidDataException($"Mob \"{mob.Name}\": RoostChance must be from 0 to 1.");
                if (mob.Spawn?.RoostChance > 0 && !mob.CanRoost) throw new System.IO.InvalidDataException($"Mob \"{mob.Name}\": only mobs that fly or hang on a thread can have a RoostChance.");
                if (!(mob.Regeneration >= 0)) throw new System.IO.InvalidDataException($"Mob \"{mob.Name}\": Regeneration can't be below 0.");
                if (mob.WornItem != null)
                {
                    mob.WornItemId = items.FirstOrDefault(i => i.Name == mob.WornItem)?.Id
                        ?? throw new System.IO.InvalidDataException($"Mob \"{mob.Name}\", WornItem \"{mob.WornItem}\": there is no item with this name.");
                }

                if (mob.CaughtItem != null)
                {
                    if (mob.MobType != MobType.Critter) throw new System.IO.InvalidDataException($"Mob \"{mob.Name}\": only critters can have a CaughtItem.");
                    mob.CaughtItemId = items.FirstOrDefault(i => i.Name == mob.CaughtItem)?.Id
                        ?? throw new System.IO.InvalidDataException($"Mob \"{mob.Name}\", CaughtItem \"{mob.CaughtItem}\": there is no item with this name.");
                }

                foreach (var drop in mob.Drops)
                {
                    Exception Invalid(string problem) => new System.IO.InvalidDataException($"Mob \"{mob.Name}\", drop \"{drop.Item}\": {problem}");

                    CompleteDrop(drop, items, Invalid);
                }
            }
            return mobs;
        }

        /// <summary>Finds the id of the item of a drop, and checks the rest of it.</summary>
        /// <returns>The item.</returns>
        private static Item CompleteDrop(MobDrop drop, IReadOnlyList<Item> items, Func<string, Exception> invalid)
        {
            var item = items.FirstOrDefault(i => i.Name == drop.Item) ?? throw invalid("there is no item with this name.");
            drop.ItemId = item.Id;
            if (!(drop.Chance > 0 && drop.Chance <= 1)) throw invalid("Chance must be above 0 and at most 1.");
            if (drop.Min < 1) throw invalid("Min must be at least 1.");
            if (drop.Max < drop.Min) throw invalid("Max can't be less than Min.");
            return item;
        }

        /// <summary>
        /// Loads what the chests of new worlds have from a JSON file.
        /// </summary>
        /// <param name="items">The items that the loot can refer to by name.</param>
        public static List<LootTier> LoadLootTiers(IReadOnlyList<Item> items)
        {
            return ParseLootTiers(System.IO.File.ReadAllText(Global.ChestLootDataLocation), items);
        }

        /// <summary>
        /// Reads the tiers of the loot of chests from JSON, finding the ids of their items.
        /// </summary>
        /// <exception cref="JsonException">The JSON is malformed, or has missing, unknown or repeated properties.</exception>
        /// <exception cref="System.IO.InvalidDataException">A tier is not valid, e.g. it refers to an item that doesn't exist, or they are not in order.</exception>
        public static List<LootTier> ParseLootTiers(string json, IReadOnlyList<Item> items)
        {
            // Strict, so that a typo is reported instead of being ignored
            var array = JArray.Parse(json, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
            var serializer = JsonSerializer.Create(new JsonSerializerSettings { MissingMemberHandling = MissingMemberHandling.Error });
            var tiers = array.ToObject<List<LootTier>>(serializer);
            if (tiers.Count == 0) throw new System.IO.InvalidDataException("There are no loot tiers.");

            int slots = new Container().Items.Count;
            LootTier above = null;
            foreach (var tier in tiers)
            {
                Exception InvalidTier(string problem) => new System.IO.InvalidDataException($"Loot tier \"{tier.Name}\": {problem}");

                if (above != null && tier.Layer <= above.Layer) throw InvalidTier($"its Layer must be below that of \"{above.Name}\".");
                if (tier.Items.Count + tier.OneOf.Count == 0) throw InvalidTier("it has no items.");
                if (tier.Items.Count + 1 > slots) throw InvalidTier($"it has more items than fit in a chest, {slots}.");
                foreach (var drop in tier.OneOf.Concat(tier.Items))
                {
                    Exception Invalid(string problem) => InvalidTier($"item \"{drop.Item}\": {problem}");

                    var item = CompleteDrop(drop, items, Invalid);
                    if (drop.Max > item.StackSize) throw Invalid($"Max can't be more than a stack of them, {item.StackSize}.");
                }
                if (tier.OneOf.Exists(drop => drop.Chance != 1)) throw InvalidTier("those of OneOf can't have a Chance, because all of them are as likely.");
                above = tier;
            }
            return tiers;
        }

        /// <summary>
        /// Loads what can be fished from a JSON file.
        /// </summary>
        /// <param name="items">The items that can be referred to by name.</param>
        public static List<FishingCatch> LoadFishingCatches(IReadOnlyList<Item> items)
        {
            return ParseFishingCatches(System.IO.File.ReadAllText(Global.FishingDataLocation), items);
        }

        /// <summary>
        /// Reads what can be fished from JSON, finding the ids of the items.
        /// </summary>
        /// <exception cref="JsonException">The JSON is malformed, or has missing, unknown or repeated properties.</exception>
        /// <exception cref="System.IO.InvalidDataException">A catch is not valid, e.g. it refers to an item that doesn't exist, or nothing could ever catch it.</exception>
        public static List<FishingCatch> ParseFishingCatches(string json, IReadOnlyList<Item> items)
        {
            // Strict, so that a typo is reported instead of being ignored
            var array = JArray.Parse(json, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
            var serializer = JsonSerializer.Create(new JsonSerializerSettings { MissingMemberHandling = MissingMemberHandling.Error });
            var catches = array.ToObject<List<FishingCatch>>(serializer);
            int bestBait = items.Max(item => item.BaitPower);

            foreach (var candidate in catches)
            {
                Exception Invalid(string problem) => new System.IO.InvalidDataException($"Fishing, \"{candidate.Item}\": {problem}");

                candidate.ItemId = items.FirstOrDefault(i => i.Name == candidate.Item)?.Id ?? throw Invalid("there is no item with this name.");
                if (!(candidate.Weight > 0)) throw Invalid("Weight must be above 0.");
                if (candidate.Experience <= 0) throw Invalid("Experience must be above 0.");
                if (candidate.BottomLayer < candidate.TopLayer) throw Invalid("BottomLayer can't be above TopLayer.");
                if (candidate.MinWater > FishingRules.MaxWater) throw Invalid($"MinWater can't be more than {FishingRules.MaxWater}, because no more is measured.");
                if (candidate.MinBait > bestBait) throw Invalid($"there is no bait with a power of {candidate.MinBait}.");
            }
            return catches;
        }

        /// <summary>
        /// Loads tile map data from the file specified by the global tile map data location and constructs a dictionary
        /// mapping tile names to their corresponding rectangle data.
        /// </summary>
        /// <remarks>The method reads and deserializes tile map data from the file path specified by <see
        /// cref="Global.TileMapDataLocation"/>. Each tile entry is mapped by its name. If a tile has alternative
        /// rectangles defined, they are included in the <see cref="RectangleData.AlternativeRectangles"/> property. The
        /// method will throw an exception if the file cannot be read or the data is invalid.</remarks>
        /// <returns>A dictionary where each key is a tile name and each value is a <see cref="RectangleData"/> representing the
        /// tile's rectangle and any alternative rectangles. The dictionary will be empty if no tile data is found.</returns>
        public static Dictionary<string, RectangleData> LoadTileMap()
        {
            var tileMap = new Dictionary<string, RectangleData>();
            var json = System.IO.File.ReadAllText(Global.TileMapDataLocation);
            var tilemap = JsonConvert.DeserializeObject<List<TileMap>>(json);

            foreach (var tile in tilemap)
            {
                var rectData = new RectangleData() { Rectangle = new Rectangle(tile.X * Global.TileSize, tile.Y * Global.TileSize, tile.Width * Global.TileSize, tile.Height * Global.TileSize) };
                if (tile.Alt is not null && tile.Alt.Length > 0)
                {
                    rectData.AlternativeRectangles = new List<Rectangle>();
                    foreach (var item in tile.Alt)
                    {
                        var altTile = tilemap.FirstOrDefault(x=>x.Id==item);

                        rectData.AlternativeRectangles.Add(new Rectangle(altTile.X * Global.TileSize, altTile.Y * Global.TileSize, Global.TileSize, Global.TileSize));
                    }
                }
                rectData.TextureId = tile.Id;
                tileMap.Add(tile.Name,rectData);
            }

            return tileMap;
        }
    }
}
