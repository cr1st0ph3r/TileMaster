using Microsoft.Xna.Framework;
using Newtonsoft.Json;
using System.IO;
using System.Linq;
using TileMaster.Entity.Enums;

namespace TileMaster.Entity.Tiles
{
    public class ReferenceTile : Tile
    {
        /// <summary>
        /// Whether it can be stood on but passed through from below, like the wooden platform. See <see cref="Helper.PlatformHelper"/>.
        /// </summary>
        public bool IsPlatform { get; set; }

        /// <summary>
        /// Whether the player can climb it and it hangs from what is above, like the rope. See <see cref="Helper.RopeHelper"/>.
        /// </summary>
        public bool IsClimbable { get; set; }

        /// <summary>
        /// Health lost by the player and mobs each time it hurts them for touching it, like cactus. 0 for harmless tiles.
        /// </summary>
        public int ContactDamage { get; set; }

        /// <summary>
        /// How fast the player walks while touching it compared to normal, like 0.5 in cobwebs. Mobs are not affected.
        /// </summary>
        public float PlayerSpeedFactor { get; set; } = 1f;

        /// <summary>How well the player brakes while standing on it: 1 is normal, and less is slippery, like ice.</summary>
        public float Grip { get; set; } = 1f;

        /// <summary>
        /// Whether it falls when there is nothing under it, like sand. See <see cref="Manager.FallingBlockManager"/>.
        /// </summary>
        public bool Falls { get; set; }

        /// <summary>
        /// Whether light goes through it and what is behind it can be seen, like glass.
        /// </summary>
        public bool IsTransparent { get; set; }

        /// <summary>
        /// Whether it is a valuable block that glows near a player with the spelunker effect. See <see cref="Model.OreGlow"/>.
        /// </summary>
        public bool IsOre { get; set; }

        /// <summary>
        /// The least <see cref="Item.ToolPower"/> that can mine it, like tin ore, which needs the copper pickaxe. Weaker tools do nothing to it. 0 if any will do.
        /// </summary>
        public int RequiredToolPower { get; set; }

        /// <summary>The weakest tool that can mine it, or null if any will do.</summary>
        [JsonIgnore]
        public Item RequiredTool => FindTool(RequiredToolPower);

        /// <summary>The weakest tool that mines what needs a power, or null if any will do.</summary>
        public static Item FindTool(int power) => power <= 0 ? null : Global.ReferenceItems
            .Where(item => item.IsTool && !item.IsPlaceable && item.ToolAction == ToolAction.MineBlock && item.ToolPower >= power)
            .MinBy(item => item.ToolPower);

        /// <summary>
        /// Name of the item it gives when mined, if that isn't the item that places it (e.g., trunks give "Wood").
        /// </summary>
        public string DropItem { get; set; }

        /// <summary>How many items it gives when mined: a random number between both.</summary>
        public int DropMin { get; set; } = 1;
        public int DropMax { get; set; } = 1;

        /// <summary>
        /// Name of another item it sometimes gives (e.g., trunks give a "Tree Seed"), with <see cref="BonusDropChance"/> from 0 to 1.
        /// </summary>
        public string BonusDropItem { get; set; }
        public double BonusDropChance { get; set; }

        /// <summary>How many of the bonus item it gives when it does: a random number between both.</summary>
        public int BonusDropMin { get; set; } = 1;
        public int BonusDropMax { get; set; } = 1;

        /// <summary>
        /// Name of the XNA color of the light it gives off, like fungal grass, or null if it gives none. <see cref="LightIntensity"/> goes up to 1.
        /// </summary>
        public string LightColorName { get; set; }
        public float LightIntensity { get; set; } = 1f;

        private Vector3? _light;

        /// <summary>The light it gives off, zero for most tiles.</summary>
        [JsonIgnore]
        public Vector3 Light => _light ??= ReadLight();

        private Vector3 ReadLight()
        {
            if (string.IsNullOrEmpty(LightColorName)) return Vector3.Zero;

            var color = typeof(Color).GetProperty(LightColorName)
                ?? throw new InvalidDataException($"The tile {Name} has an unknown LightColorName: {LightColorName}");
            return ((Color)color.GetValue(null)).ToVector3() * LightIntensity;
        }
    }
}
