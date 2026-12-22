namespace TileMaster.Model
{
    /// <summary>An item that some of the mobs of a kind carry. Light sources light up the surroundings of the mob.</summary>
    public class MobHeldItem
    {
        /// <summary>Id in Items.json.</summary>
        public int ItemId { get; set; }

        /// <summary>Chance to carry it when the mob spawns, from 0 to 1.</summary>
        public float Chance { get; set; }

        /// <summary>Where the item is held, in pixels of the sprite of the mob (facing right).</summary>
        public int HandX { get; set; }
        public int HandY { get; set; }
    }
}
