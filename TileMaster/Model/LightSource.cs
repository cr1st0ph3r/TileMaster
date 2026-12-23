using TileMaster.Entity;

namespace TileMaster.Model
{
    /// <summary>Something that lights the tiles around it: a placed torch, or one in the hand of the player or a mob.</summary>
    /// <param name="X">Column of the tile it is on.</param>
    /// <param name="Y">Row of the tile it is on.</param>
    /// <param name="Item">The item that gives the light.</param>
    public readonly record struct LightSource(int X, int Y, Item Item);
}
