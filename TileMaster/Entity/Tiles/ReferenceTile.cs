namespace TileMaster.Entity.Tiles
{
    public class ReferenceTile : Tile
    {
        /// <summary>
        /// Whether it can be stood on but passed through from below, like the wooden platform. See <see cref="Helper.PlatformHelper"/>.
        /// </summary>
        public bool IsPlatform { get; set; }

        /// <summary>
        /// Health lost by the player and mobs each time it hurts them for touching it, like cactus. 0 for harmless tiles.
        /// </summary>
        public int ContactDamage { get; set; }

        /// <summary>
        /// Whether it falls when there is nothing under it, like sand. See <see cref="Manager.FallingBlockManager"/>.
        /// </summary>
        public bool Falls { get; set; }

        /// <summary>
        /// Whether light goes through it and what is behind it can be seen, like glass.
        /// </summary>
        public bool IsTransparent { get; set; }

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
    }
}
