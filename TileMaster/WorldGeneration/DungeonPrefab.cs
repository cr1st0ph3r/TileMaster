using System;
using System.Collections.Generic;
using System.Linq;

namespace TileMaster.WorldGeneration
{
    public enum DungeonSide { Left, Right, Top, Bottom }

    /// <summary>A gap in the wall of a prefab, where another one can be joined.</summary>
    /// <param name="X">Its first tile, from the top left corner of the prefab.</param>
    public readonly record struct DungeonOpening(DungeonSide Side, int X, int Y)
    {
        /// <summary>Tiles of each opening, along the wall. All are the same, so that any two of them fit.</summary>
        public const int Size = 4;

        public DungeonSide Opposite => Side switch
        {
            DungeonSide.Left => DungeonSide.Right,
            DungeonSide.Right => DungeonSide.Left,
            DungeonSide.Top => DungeonSide.Bottom,
            _ => DungeonSide.Top
        };
    }

    /// <summary>
    /// A piece of a dungeon. <see cref="DungeonPlanner"/> joins them by their openings.
    /// Each character of <see cref="Rows"/>, all of the same length, is a tile:
    /// <code>
    /// #  brick       .  open       =  wooden platform
    /// C  chest, all of its 2x2 tiles       T  light
    /// B  bone throne, all of its 4x5 tiles, only in the hall that every dungeon starts with
    /// &lt; >  opening in the left or the right wall, 4 tiles high and right above the floor
    /// ^ v  opening in the ceiling or the floor, 4 tiles wide. The one in the floor gets platforms when it is used
    /// </code>
    /// The outer tiles are always walls. A jump is a bit higher than 3 tiles, so platforms are at most 3 rows apart, and under an opening
    /// in the ceiling there is one in the third row: a prefab with one has 9, 12, 15... rows.
    /// </summary>
    public sealed class DungeonPrefab
    {
        public string Name { get; }
        /// <summary>Whether it only links rooms. Those that lead nowhere are removed.</summary>
        public bool IsPassage { get; }
        /// <summary>How often it is chosen, compared to the others of its kind.</summary>
        public int Weight { get; }
        public string[] Rows { get; }
        public IReadOnlyList<DungeonOpening> Openings { get; }

        public int Width => Rows[0].Length;
        public int Height => Rows.Length;

        public DungeonPrefab(string name, int weight, string[] rows, bool isPassage = false)
        {
            Name = name;
            Weight = weight;
            Rows = rows;
            IsPassage = isPassage;
            Openings = FindOpenings().ToArray();
        }

        /// <summary>The same, seen in a mirror.</summary>
        public DungeonPrefab Mirror() => new DungeonPrefab(Name, Weight, Rows.Select(row => string.Concat(row.Reverse().Select(symbol => symbol switch
        {
            '<' => '>',
            '>' => '<',
            _ => symbol
        }))).ToArray(), IsPassage);

        private IEnumerable<DungeonOpening> FindOpenings()
        {
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    char symbol = Rows[y][x];
                    if (symbol == '<' && Rows[y - 1][x] != '<') yield return new DungeonOpening(DungeonSide.Left, x, y);
                    if (symbol == '>' && Rows[y - 1][x] != '>') yield return new DungeonOpening(DungeonSide.Right, x, y);
                    if (symbol == '^' && Rows[y][x - 1] != '^') yield return new DungeonOpening(DungeonSide.Top, x, y);
                    if (symbol == 'v' && Rows[y][x - 1] != 'v') yield return new DungeonOpening(DungeonSide.Bottom, x, y);
                }
            }
        }

        /// <summary>A straight way to the sides.</summary>
        /// <param name="length">At least 2.</param>
        public static DungeonPrefab Corridor(int length)
        {
            const int LightDistance = 9;
            string wall = new string('#', length), open = $"<{new string('.', length - 2)}>";
            string lights = string.Concat(open.Select((symbol, x) => symbol == '.' && x % LightDistance == LightDistance / 2 ? 'T' : symbol));
            return new DungeonPrefab("Corridor", 0, new[] { wall, open, lights, open, open, wall }, isPassage: true);
        }

        /// <summary>A way up and down, with a platform every 3 rows.</summary>
        /// <param name="length">At least 2.</param>
        public static DungeonPrefab Shaft(int length) => new DungeonPrefab("Shaft", 0, Enumerable.Range(0, length).Select(y =>
            y == 0 ? "##^^^^##" : y == length - 1 ? "##vvvv##" : y % 3 == 2 ? "#======#" : "#......#").ToArray(), isPassage: true);

        /// <summary>Stairs that go down from the left to the right. Their steps are two tiles wide, so they become slopes later.</summary>
        /// <param name="drop">How many tiles they go down.</param>
        public static DungeonPrefab Stairs(int drop)
        {
            const int Landing = 3, StepWidth = 2, Headroom = 5;
            int width = 2 * Landing + StepWidth * (drop - 1) + 1, height = DungeonOpening.Size + 2 + drop;
            var rows = new char[height][];
            for (int y = 0; y < height; y++)
            {
                rows[y] = new char[width];
                for (int x = 0; x < width; x++)
                {
                    int floor = DungeonOpening.Size + 1 + (x < Landing ? 0 : Math.Min(drop, 1 + (x - Landing) / StepWidth));
                    bool isEdge = x == 0 || x == width - 1;
                    bool isOpen = y > 0 && y < floor && y >= floor - (isEdge ? DungeonOpening.Size : Headroom);
                    rows[y][x] = !isOpen ? '#' : x == 0 ? '<' : x == width - 1 ? '>' : '.';
                }
            }
            // On the wall in the middle, over the head
            int middle = width / 2;
            rows[Array.FindIndex(rows, row => row[middle] == '.') + 1][middle] = 'T';
            return new DungeonPrefab("Stairs", 0, rows.Select(row => new string(row)).ToArray(), isPassage: true);
        }

        /// <summary>Every dungeon starts with it.</summary>
        public static readonly DungeonPrefab GreatHall = new DungeonPrefab("Great hall", 1, new[]
        {
            "################^^^^################",
            "#..................................#",
            "#...............====...............#",
            "#..T............................T..#",
            "<..................................>",
            "<.............========.............>",
            "<..................................>",
            "<..................................>",
            "#=========....========....=========#",
            "#...............BBBB...............#",
            "<...............BBBB...............>",
            "<.......======..BBBB..======.......>",
            "<...............BBBB...............>",
            "<...............BBBB...............>",
            "################vvvv################"
        });

        /// <summary>The rooms behind secret doors, from the best to the smallest. They have one opening, and a chest.</summary>
        public static readonly DungeonPrefab[] Vaults =
        {
            new DungeonPrefab("Vault", 1, new[]
            {
                "############",
                "#..........#",
                "#..........#",
                "<..........#",
                "<..........#",
                "<......CC..#",
                "<......CC..#",
                "############"
            }),
            new DungeonPrefab("Niche", 1, new[]
            {
                "########",
                "<......#",
                "<......#",
                "<...CC.#",
                "<...CC.#",
                "########"
            })
        };

        /// <summary>The rooms. They are also built mirrored.</summary>
        public static readonly DungeonPrefab[] Rooms =
        {
            GreatHall,
            new DungeonPrefab("Hall", 3, new[]
            {
                "############^^^^############",
                "#.......##........##.......#",
                "#.......##..====..##.......#",
                "#..T....##........##....T..#",
                "#..........................#",
                "#..........======..........#",
                "#..........................#",
                "<..........................>",
                "<..........======..........>",
                "<..........................>",
                "<..........................>",
                "############################"
            }),
            new DungeonPrefab("Gallery", 2, new[]
            {
                "##############################",
                "#............................#",
                "#...T.........T..........T...#",
                "#............................#",
                "<............................>",
                "<............................>",
                "<............................>",
                "<............................>",
                "######vvvv##########vvvv######"
            }),
            new DungeonPrefab("Tower", 3, new[]
            {
                "######^^^^######",
                "#..............#",
                "#.....====.....#",
                "#.T..........T.#",
                "<..............>",
                "<....======....>",
                "<..............>",
                "<..............>",
                "#==============#",
                "#..............#",
                "#..............#",
                "#...========...#",
                "#..............#",
                "<..............>",
                "<====......====>",
                "<..............>",
                "<..............>",
                "######vvvv######"
            }),
            new DungeonPrefab("Chamber", 4, new[]
            {
                "#####^^^^#####",
                "#............#",
                "#....====....#",
                "#.T..........#",
                "<............>",
                "<...======...>",
                "<............>",
                "<............>",
                "#####vvvv#####"
            }),
            new DungeonPrefab("Library", 3, new[]
            {
                "####################",
                "#..................#",
                "#=====........=====#",
                "#..................#",
                "#........T.........#",
                "#=====........=====#",
                "#..................#",
                "<..................>",
                "<=====........=====>",
                "<........CC........>",
                "<........CC........>",
                "####################"
            }),
            new DungeonPrefab("Crypt", 3, new[]
            {
                "########################",
                "#......................#",
                "#.T..................T.#",
                "####................####",
                "<......................>",
                "<......................>",
                "<.........CC...........>",
                "<.........CC...........>",
                "########################"
            }),
            new DungeonPrefab("Treasury", 2, new[]
            {
                "##################",
                "#................#",
                "#...T........T...#",
                "#................#",
                "<................>",
                "<.......CC.......>",
                "<.......CC.......>",
                "<....########....>",
                "##################"
            }),
            new DungeonPrefab("Cellar", 2, new[]
            {
                "################",
                "#..............#",
                "#..T...........#",
                "#........=====.#",
                "<..............#",
                "<..............#",
                "<.........CC...#",
                "<.........CC...#",
                "################"
            })
        };
    }
}
