using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;

namespace TileMaster.Map
{
    /// <summary>
    /// The plan of a building of the surface or the caves, before time wears it down (see <see cref="StructureGenerator"/>).
    /// Each character of <paramref name="Rows"/>, all of the same length, is a tile:
    /// <code>
    /// #  block            R  block of the roof    =  wooden platform
    /// .  open, with a wall in the background      (space)  left as it was
    /// F  furnace          A  anvil                C  chest with items
    /// J  jewelcrafting station
    /// </code>
    /// Items are marked at their top left tile, and need the last row, the floor, under them. The floor never wears down.
    /// Houses are designed by <see cref="HousePlanner"/> instead. They have more characters, whose blocks depend on the <see cref="HouseStyle"/>:
    /// <code>
    /// #  panel of a wall    B  post                 S  stone of the base
    /// -  floor              R  / \  roof, slopes    &lt; &gt;  brackets under an overhang
    /// G  glass              =  wooden platform
    /// </code>
    /// Those of the caves have their entrance on the left, three tiles high and at the level of the floor. They can also be built mirrored.
    /// </summary>
    /// <param name="Layers">The layers of the caves where it appears, or null if it is a building of the surface.</param>
    public sealed record Structure(string Name, TileType Block, TileType Roof, string[] Rows, Layer[] Layers = null)
    {
        public bool IsUnderground => Layers != null;

        public int Width => Rows[0].Length;
        public int Height => Rows.Length;

        /// <summary>The items that the characters of a plan stand for.</summary>
        public static readonly IReadOnlyDictionary<char, Items> PlacedItems = new Dictionary<char, Items>
        {
            ['F'] = Items.Furnace,
            ['A'] = Items.Anvil,
            ['J'] = Items.JewelcraftingStation,
            ['C'] = Items.Chest
        };

        /// <summary>For houses: what is behind <see cref="Rows"/>, row by row. Null for all other buildings.</summary>
        public string[] Walls { get; init; }

        /// <summary>For houses: what stands and hangs in it. The tile is the top left one of the item, counted from the top left corner of the plan.</summary>
        public IReadOnlyList<(Items Item, Point Tile)> Furniture { get; init; } = Array.Empty<(Items, Point)>();

        /// <summary>For houses: how much of it is missing, from 0 to 1.</summary>
        public double Wear { get; init; }

        /// <summary>Whether it is the house that every world has exactly one of.</summary>
        public bool IsWorkshop { get; init; }

        /// <summary>For houses: the last column of the floor in front of the door, and the side it is on.</summary>
        public int Entrance { get; init; }
        public bool IsEntranceOnTheRight { get; init; }

        /// <summary>What is left of older buildings of the surface. The houses there have no fixed plans, see <see cref="HousePlanner"/>.</summary>
        public static readonly Structure[] Ruins =
        {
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

        /// <summary>Those of the caves. All of them have a chest, with the loot of the depth they are at (see <see cref="Model.LootTier"/>).</summary>
        public static readonly Structure[] Underground =
        {
            new Structure("Shelter", TileType.WoodenBlock, TileType.WoodenBlock, new[]
            {
                "###########",
                "#.........#",
                "..........#",
                "......C...#",
                "..........#",
                "###########"
            }, new[] { Layer.Caverns }),
            new Structure("Storeroom", TileType.StoneBrick, TileType.StoneBrick, new[]
            {
                "#############",
                "#...........#",
                "#.....======#",
                "............#",
                "........C...#",
                "............#",
                "#############"
            }, new[] { Layer.Caverns, Layer.Underground }),
            new Structure("Forge", TileType.StoneBrick, TileType.StoneBrick, new[]
            {
                "##############",
                "#............#",
                "#............#",
                "....F........#",
                ".........C...#",
                ".......A.....#",
                "##############"
            }, new[] { Layer.Underground, Layer.Underworld }),
            new Structure("Jeweler", TileType.StoneBrick, TileType.StoneBrick, new[]
            {
                "#############",
                "#...........#",
                "#======.....#",
                "............#",
                "....J...C...#",
                "............#",
                "#############"
            }, new[] { Layer.Caverns, Layer.Underground }),
            new Structure("Vault", TileType.ClayBrick, TileType.ClayBrick, new[]
            {
                "###############",
                "#.............#",
                "#.............#",
                "#====.....====#",
                "#.............#",
                "..............#",
                "....J.....C...#",
                "..............#",
                "###############"
            }, new[] { Layer.Underworld })
        };

        /// <summary>
        /// Those that stand on the floor of the caverns of the underworld, in the open. They have a chest like those of the caves, but no
        /// given entrance: time opened enough holes in them.
        /// </summary>
        public static readonly Structure[] Underworld =
        {
            new Structure("Keep", TileType.BasaltBrick, TileType.BasaltBrick, new[]
            {
                "# # #         # # #",
                "#####         #####",
                "#...#         #...#",
                "#...#         #...#",
                "#...# # # # # #...#",
                "#...###########...#",
                "#===...........===#",
                "#.................#",
                "#.................#",
                "#....=========....#",
                "#.................#",
                "..................#",
                "............C.....#",
                "..................#",
                "###################"
            }, new[] { Layer.Underworld }),
            new Structure("Temple", TileType.BasaltBrick, TileType.BasaltBrick, new[]
            {
                "         RRR         ",
                "      RRRRRRRRR      ",
                "   RRRRRRRRRRRRRRR   ",
                " RRRRRRRRRRRRRRRRRRR ",
                "  #...#.......#...#  ",
                "  #...#.......#...#  ",
                "  #...#.......#...#  ",
                "  #...#.......#...#  ",
                "  #...#..C....#...#  ",
                "  #...#.......#...#  ",
                " ################### ",
                "#####################"
            }, new[] { Layer.Underworld }),
            new Structure("Spire", TileType.BasaltBrick, TileType.BasaltBrick, new[]
            {
                "    #    ",
                "   ###   ",
                "  #...#  ",
                "  #...#  ",
                "  #...#  ",
                "  #===#  ",
                " #.....# ",
                " #.....# ",
                " #.....# ",
                " #=====# ",
                "#.......#",
                "#.......#",
                "#.......#",
                "#=======#",
                "#.......#",
                "........#",
                "....C...#",
                "........#",
                "#########"
            }, new[] { Layer.Underworld })
        };
    }
}
