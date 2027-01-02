using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using TileMaster.Entity.Enums;
using TileMaster.Model;

namespace TileMaster.Entity
{
    /// <summary>Its bonuses are active while it is worn or, for weapons, while it is in the hand. Those of ammunition only count for its own hits.</summary>
    public class Item : Bonuses
    {
        public int Id { get; set; }
        public int TileId { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        /// <summary>
        /// For variants: the name of the item it is like. It has everything that item has, also its textures, except for
        /// what its own entry in Items.json says. See <see cref="Data.DataLoader.ParseItems"/>.
        /// </summary>
        public string VariantOf { get; set; }
        public ItemQuality Quality { get; set; }
        /// <summary>
        /// Its texture in the world: placed, in the hand or in flight. It is in the folder of Content/Items with the name of the item.
        /// Null for items that are only seen as their icon, like materials and potions.
        /// </summary>
        public string TextureName { get; set; }
        public string UIIcon { get; set; }
        public string LightColorName { get; set; }
        public int StackSize { get; set; } = 1000;
        /// <summary>
        /// Name of the materials it is one of, like "Any Wood", or null. A recipe that asks for it takes any of them.
        /// </summary>
        public string MaterialGroup { get; set; }
        public bool IsTile { get; set; }
        /// <summary>
        /// Making the item brings the player to this age, and mobs don't drop it before. Null if it doesn't belong to any.
        /// </summary>
        public Age? Age { get; set; }
        /// <summary>
        /// Whether the item is a tool (e.g., pickaxe, axe).
        /// </summary>
        public bool IsTool { get; set; }
        /// <summary>
        /// Indicates if the item functions as a container (e.g., chest).
        /// </summary>
        public bool IsContainer { get; set; }
        /// <summary>
        /// Identifies whether the item is a weapon.
        /// </summary>
        public bool IsWeapon { get; set; }
        public int WeaponDamage { get; set; }
        public int WeaponKnockback { get; set; }
        /// <summary>
        /// Indicates if the weapon is ranged (e.g., bow, gun).
        /// </summary>
        public bool IsRangedWeapon { get; set; }
        /// <summary>For spell books: the mana that each spell uses up. 0 for everything else. <see cref="TextureName"/> is then the spell in flight.</summary>
        public int ManaCost { get; set; }
        /// <summary>For weapons: which bonuses and skills count for it.</summary>
        public CombatStyle Style => ManaCost > 0 ? CombatStyle.Magic : IsRangedWeapon ? CombatStyle.Ranged : CombatStyle.Melee;
        /// <summary>
        /// Wether this weapon requires ammunition.
        /// </summary>
        public bool RequiresAmmo { get; set; }
        /// <summary>
        /// Th type of ammunition required by this weapon.
        /// </summary>
        public AmmoType RequiredAmmoType { get; set; }
        /// <summary>
        /// Defines how far the projectiles fired from this weapon can travel.
        /// </summary>
        public int RangedDistance { get; set; }
        /// <summary>
        /// Defines how fast the projectiles fired from this weapon travel.
        /// </summary>
        public int RangedVelocity { get; set; }
        /// <summary>
        /// Whether this item is ammunition (e.g., arrows, bullets).
        /// </summary>
        public bool IsAmmo { get; set; }
        /// <summary>
        /// Should the ammo be affected by gravity when fired.
        /// </summary>
        public bool AffectedByGravity { get; set; } = true;
        /// <summary>
        /// For ammunition: whether it stays for a while in the block it hits (e.g., arrows), instead of disappearing.
        /// </summary>
        public bool SticksToBlocks { get; set; }
        /// <summary>For ammunition, spell books, melee weapons, and weapons that shoot, which give it with any ammunition: the status effect their hits give to mobs, or null. See <see cref="StatusEffectRules.AffectsMobs"/>.</summary>
        public HitDebuff HitDebuff { get; set; }
        /// <summary>For what flies as a <see cref="Projectile"/>, and for weapons that take ammunition, which give it to any: the particles left on the path, or null for none.</summary>
        public Trail Trail { get; set; }
        /// <summary>
        /// Defines the type of ammunition this item is (if IsAmmo is true).
        /// </summary>
        public AmmoType AmmoType { get; set; }
        /// <summary>
        /// The action performed by the tool (if IsTool is true).
        /// </summary>
        public ToolAction ToolAction { get; set; }
        /// <summary>
        /// For buckets: what is inside. Each liquid has its own item, and using a bucket swaps one for another.
        /// </summary>
        public LiquidType BucketLiquid { get; set; }
        /// <summary>
        /// The time (in milliseconds) it takes to use the item (tools).
        /// </summary>
        public int UseTime { get; set; } = 200;
        /// <summary>
        /// The time (in milliseconds) the swing animation takes, for tools and melee weapons. 0 means the item is not swung.
        /// Only visual: how often the item can be used depends on UseTime.
        /// </summary>
        public int SwingTime { get; set; }
        /// <summary>
        /// The power level of the tool.
        /// </summary>
        public int ToolPower { get; set; } = 100;
        /// <summary>
        /// The tool power it takes to pick the item up once placed. Blocks have theirs in Tiles.json.
        /// </summary>
        public int Hardness { get; set; } = 100;
        /// <summary>For placed items: whether nothing can break it, neither tools nor bombs.</summary>
        public bool IsUnbreakable { get; set; }
        /// <summary>For thrones: the name in Mobs.json of the boss that sits on it. <see cref="ActiveTextureName"/> is the boss, drawn while it sits there.</summary>
        public string Boss { get; set; }
        /// <summary>For lures: the name in Mobs.json of the boss that comes when it is used, which uses it up. Null for everything else.</summary>
        public string SummonsBoss { get; set; }
        /// <summary>The name in Mobs.json of the companion that using it calls, or sends away again, or null. It is not used up. See <see cref="Player.ToggleCompanion"/>.</summary>
        public string Companion { get; set; }
        /// <summary>
        /// For placeable items, this value should state how many tiles the item occupies in width.
        /// </summary>
        public int Width { get; set; } = 1;
        /// <summary>
        /// For placeable items, this value should state how many tiles the item occupies in height.
        /// </summary>
        public int Height { get; set; } = 1;

        [NonSerialized]
        public Texture2D Texture;

        /// <summary>
        /// For items that hang from blocks: the texture used on the floor, on a background wall or under a ceiling.
        /// Texture is then the one for a block on its left, and is mirrored for a block on its right. Without it, Texture is always used.
        /// </summary>
        public string UprightTextureName { get; set; }

        [NonSerialized]
        public Texture2D UprightTexture;

        /// <summary>For lights with <see cref="GoesOutUnderwater"/>: drawn instead of <see cref="TextureName"/> while it is out.</summary>
        public string UnlitTextureName { get; set; }

        [NonSerialized]
        public Texture2D UnlitTexture;

        /// <summary>For lights with <see cref="GoesOutUnderwater"/>: drawn instead of <see cref="UprightTextureName"/> while it is out.</summary>
        public string UnlitUprightTextureName { get; set; }

        [NonSerialized]
        public Texture2D UnlitUprightTexture;

        /// <summary>The texture it has in the world, placed or in a hand.</summary>
        /// <param name="isOut">Whether it is a light that water put out.</param>
        public Texture2D GetTexture(bool isOut, bool isUpright = false)
        {
            if (isUpright && UprightTexture != null) return (isOut ? UnlitUprightTexture : null) ?? UprightTexture;
            return (isOut ? UnlitTexture : null) ?? Texture;
        }

        /// <summary>
        /// Where a light is held while it is carried, in pixels of its texture. The default is the lower part of the handle of a torch.
        /// </summary>
        public int GripX { get; set; } = 3;
        public int GripY { get; set; } = 12;

        /// <summary>
        /// Drawn over the placed item, at full brightness, while it works (e.g., the fire of a furnace).
        /// It has <see cref="ActiveFrames"/> frames side by side, each the size of <see cref="Texture"/>.
        /// </summary>
        public string ActiveTextureName { get; set; }
        public int ActiveFrames { get; set; } = 1;
        /// <summary>
        /// The time (in milliseconds) each frame of the active texture is shown.
        /// </summary>
        public int ActiveFrameTime { get; set; } = 120;

        [NonSerialized]
        public Texture2D ActiveTexture;

        /// <summary>
        /// Whether the item can be placed in the game world as a block (Ex. Anvil).
        /// </summary>
        public bool IsPlaceable { get; set; }
        public bool PlaceableOnBackground { get; set; }
        /// <summary>
        /// Whether the item can hang from any side of a full block or tree trunk (e.g., Torch), instead of needing a floor.
        /// </summary>
        public bool AttachesToBlocks { get; set; }
        /// <summary>
        /// For tall items: whether the middle of it goes where the player clicks, standing on the floor below, anywhere along its height (e.g., Light Post).
        /// The others have their top left tile there.
        /// </summary>
        public bool StandsOnFloor { get; set; }

        /// <summary>
        /// Whether the item can be interacted with when placed (e.g., Anvil, Chest).
        /// </summary>
        public bool IsInteractive { get; set; }
        /// <summary>
        /// The type of interaction (e.g., "Crafting", "Container").
        /// </summary>
        public InteractionType InteractionType { get; set; }

        /// <summary>Whether it is a door: once placed, it blocks the way while it is closed.</summary>
        public bool IsDoor => IsInteractive && InteractionType == InteractionType.Door;

        /// <summary>For doors: whether it passes for a part of the wall. Then only signals open it, and no light gets through while it is closed.</summary>
        public bool IsSecret { get; set; }

        /// <summary>For placed items: the least <see cref="ToolPower"/> that takes it down, also for bombs. 0 if any will do.</summary>
        public int RequiredToolPower { get; set; }

        /// <summary>Whether it sends a signal when it is used, see <see cref="Manager.WiringManager.Pull"/>.</summary>
        public bool IsLever => IsInteractive && InteractionType == InteractionType.Lever;

        /// <summary>
        /// Drawn instead of <see cref="TextureName"/> by doors while they are open, and by levers at the side of a block after they
        /// were pulled. On the floor, pulled levers are drawn mirrored.
        /// </summary>
        public string OpenTextureName { get; set; }

        [NonSerialized]
        public Texture2D OpenTexture;

        /// <summary>Where the player can wear the item, or null if it can't be worn. A worn light source lights the way, but does nothing in the hand.</summary>
        public EquipmentType? EquipmentType { get; set; }

        /// <summary>For scrolls: what it enchants gear with at an enchanting table, or null if it is not one. What gear is enchanted with is in its <see cref="Tiles.InventoryItem"/>.</summary>
        public Enchantment? Enchantment { get; set; }

        /// <summary>What drinking it does, or null if it can't be drunk.</summary>
        public Potion Potion { get; set; }

        /// <summary>For books: the paragraphs of the text that is read by using it, or null if it is not a book. The window divides them into pages.</summary>
        public List<string> Book { get; set; }

        /// <summary>For bombs: what happens when it goes off after throwing it, or null if it is not a bomb. Its light is that of the burning wick, so it is not a light source in the hand.</summary>
        public Explosive Explosive { get; set; }

        /// <summary>For glowsticks: how it shines after throwing it, or null if it is not one. It is not a light source in the hand, where it would never run out.</summary>
        public Glow Glow { get; set; }

        /// <summary>Whether using it throws it and uses it up.</summary>
        public bool IsThrown => Explosive != null || Glow != null;

        /// <summary>For grass seeds: the grass that the bare soil turns into when they are used on it, or null if it is not one. It is not a block, so grass never gives them.</summary>
        public TileType? Sows { get; set; }

        /// <summary>Whether it is an ingot, which a good blacksmith can save, see <see cref="Bonuses.IngotSaving"/>.</summary>
        public bool IsIngot { get; set; }

        /// <summary>Whether it is a material that the fire leaves, so smelting what is made of it gives some back, see <see cref="SmeltingRules"/>.</summary>
        public bool SurvivesSmelting { get; set; }

        /// <summary>Whether it is a fish, of those in <see cref="FishingCatch"/>.</summary>
        public bool IsFish { get; set; }

        /// <summary>For bait: how well it attracts fish, up to 100. Better bait makes them bite more often, and some only bite with it. 0 for everything else.</summary>
        public int BaitPower { get; set; }

        public bool IsFishingRod => IsTool && ToolAction == ToolAction.Fish;

        /// <summary>For grappling hooks: how far the chain reaches, in tiles. It works as long as the player carries it. 0 for everything else.</summary>
        public int HookReach { get; set; }

        /// <summary>For grappling hooks: the texture of some links of the chain, which is repeated along it. <see cref="TextureName"/> is the hook itself, pointing to the right.</summary>
        public string ChainTextureName { get; set; }

        [NonSerialized]
        public Texture2D ChainTexture;

        // Lighting properties
        public bool IsLightSource { get; set; }
        /// <summary>
        /// Whether the light is only on while the placed item works (e.g., Furnace). It comes from its bottom row.
        /// </summary>
        public bool LightsOnlyWhenActive { get; set; }
        public bool IsFlickeringLight { get; set; }
        /// <summary>Whether water puts it out (e.g., Torch), placed or in a hand. It burns again as soon as it is out of the water.</summary>
        public bool GoesOutUnderwater { get; set; }
        /// <summary>
        /// Whether it is a fire that warms the player once placed (e.g., Campfire), see <see cref="StatusEffect.Warm"/>.
        /// It always works, except underwater.
        /// </summary>
        public bool GivesWarmth { get; set; }
        /// <summary>Whether no enemies appear around the player who is near it once placed (e.g., Dreamcatcher), see <see cref="StatusEffect.Dreamless"/>.</summary>
        public bool StopsEnemies { get; set; }
        public Color? LightColor { get; set; } = Color.White;
        /// <summary>1 is full brightness. With more it is not brighter, but its light reaches further: twice as far with 2.</summary>
        public float LightIntensity { get; set; } = 0f;
        public float LightRadius { get; set; } = 0f; // Could be used for gradient logic later



        public Item()
        {
        }

        /// <summary>Copies the item, sharing its texture.</summary>
        public Item Clone() => (Item)MemberwiseClone();
    }
}
