using Microsoft.Xna.Framework;
using TileMaster.Entity;
using TileMaster.Entity.Enums;

namespace TileMaster.Map
{
    /// <summary>Something that came loose from the map and falls to the ground, see <see cref="Map.UpdateModifiedTiles"/>.</summary>
    /// <param name="Tile">Where it was.</param>
    /// <param name="Enchantment">That of the item, or null.</param>
    public readonly record struct FallenItem(Item Item, int Quantity, Point Tile, Enchantment? Enchantment = null);
}
