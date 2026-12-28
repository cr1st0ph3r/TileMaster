using TileMaster.Entity.Enums;

namespace TileMaster.Model
{
    /// <summary>What a bomb does when it goes off. See <see cref="Entity.Bomb"/> and <see cref="Map.Blast"/>.</summary>
    public class Explosive
    {
        /// <summary>
        /// The force it starts with. Each tile it goes through takes its hardness from it, so 150 gets through 5 tiles of
        /// dirt (30), 3 of stone (50) or 2 of granite (70). For those that create something, only how big the explosion looks.
        /// </summary>
        public int Power { get; set; }

        /// <summary>What it does to the player and to mobs right next to it. Less the weaker the blast is where they are.</summary>
        public int Damage { get; set; }

        /// <summary>Blocks that need a pickaxe better than this withstand it, see <see cref="Entity.Tiles.ReferenceTile.RequiredToolPower"/>.</summary>
        public int MiningPower { get; set; }

        /// <summary>
        /// The block, or the water, that it fills the free space around it with, or null if it destroys. Those that create
        /// break and hurt nothing. See <see cref="Map.Map.Fill"/>.
        /// </summary>
        public TileType? Creates { get; set; }

        /// <summary>How many tiles of <see cref="Creates"/> it makes. More than what the bomb is made with.</summary>
        public int Amount { get; set; }

        /// <summary>Seconds from the first time it touches something until it goes off.</summary>
        public float Fuse { get; set; } = 3f;

        /// <summary>Whether it stays on the first surface it touches, instead of bouncing and falling.</summary>
        public bool Sticks { get; set; }
    }
}
