namespace TileMaster.Entity.Enums
{
    /// <summary>
    /// The colors of the wires, which don't touch each other where they cross. Each is a bit of <see cref="Tiles.CollisionTile.Wires"/>,
    /// which is saved, so their numbers can't change and there is room for 16.
    /// </summary>
    public enum WireColor
    {
        Red = 0,
        Blue = 1,
        Green = 2,
        Yellow = 3,
        White = 4,
        Orange = 5,
        Purple = 6,
        Cyan = 7,
        Pink = 8,
        Brown = 9,
    }
}
