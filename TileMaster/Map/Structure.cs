using System.Collections.Generic;
using TileMaster.Entity.Enums;

namespace TileMaster.Map
{
    /// <summary>
    /// The plan of a building of the surface, before time wears it down (see <see cref="StructureGenerator"/>).
    /// Each character of <paramref name="Rows"/>, all of the same length, is a tile:
    /// <code>
    /// #  block            R  block of the roof    =  wooden platform
    /// .  open, with a wall in the background      (space)  left as it was
    /// F  furnace          A  anvil                C  chest with items
    /// </code>
    /// Items are marked at their top left tile, and need the last row, the floor, under them. The floor never wears down.
    /// </summary>
    public sealed record Structure(string Name, TileType Block, TileType Roof, string[] Rows)
    {
        public int Width => Rows[0].Length;
        public int Height => Rows.Length;

        /// <summary>The items that the characters of a plan stand for.</summary>
        public static readonly IReadOnlyDictionary<char, Items> PlacedItems = new Dictionary<char, Items>
        {
            ['F'] = Items.Furnace,
            ['A'] = Items.Anvil,
            ['C'] = Items.Chest
        };

        /// <summary>Every world has exactly one.</summary>
        public static readonly Structure Workshop = new Structure("Workshop", TileType.WoodenBlock, TileType.RoofTiles, new[]
        {
            "    RRRRRRRRR    ",
            "  RRRRRRRRRRRRR  ",
            " RR...........RR ",
            "  #...........#  ",
            "  ...F........#  ",
            "  .........C..#  ",
            "  ......A.....#  ",
            "  #############  "
        });

        /// <summary>Those that can appear any number of times.</summary>
        public static readonly Structure[] Common =
        {
            new Structure("Cabin", TileType.WoodenBlock, TileType.WoodenBlock, new[]
            {
                "   RRRRRRR   ",
                " RRRRRRRRRRR ",
                "  #.......#  ",
                "  ........#  ",
                "  ........#  ",
                "  ........#  ",
                "  #########  "
            }),
            new Structure("Tower", TileType.StoneBrick, TileType.StoneBrick, new[]
            {
                "# # # #",
                "#=====#",
                "#.....#",
                "#.....#",
                "#.....#",
                "#=====#",
                "#.....#",
                "......#",
                "......#",
                "......#",
                "#######"
            }),
            new Structure("Hall", TileType.StoneBrick, TileType.StoneBrick, new[]
            {
                "#            #",
                "#..        ..#",
                "#....    ....#",
                "..............",
                "..............",
                "..............",
                "##############"
            })
        };
    }
}
