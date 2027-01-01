using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace TileMaster.Map
{
    public enum TreeShape
    {
        /// <summary>One main crown with a couple of smaller ones on side branches.</summary>
        Oak,
        /// <summary>The trunk splits into two or three limbs, each with its own crown.</summary>
        Forked,
        /// <summary>Two tiles wide trunk with many branches and crowns.</summary>
        Grand,
        /// <summary>Bent trunk with flat pads of leaves at different heights.</summary>
        Umbrella,
        /// <summary>Conifer with stacked, tapering tiers. The only shape that grows on snow.</summary>
        Pine,
        /// <summary>Tall and narrow, with leaves along the upper trunk.</summary>
        Slender,
        /// <summary>Tall, slightly bent trunk with a tuft of drooping fronds. Only grows on sand.</summary>
        Palm,
        /// <summary>Straight trunk that opens into three limbs with round crowns, like a vase. The shape of the ipes.</summary>
        Ipe,
        /// <summary>A giant mushroom, sometimes with a small one on its side. The shape of the fungal trees.</summary>
        Mushroom,
        /// <summary>Crooked trunk with bare branches, and only a few clumps of leaves left at the ends of some. The shape of the trees of the void.</summary>
        Dead,
        /// <summary>Crooked trunk that splits into two limbs, each with a ragged crown like a flame. The shape of the trees of the underworld.</summary>
        Burning,
        /// <summary>Straight trunk with a tall pointed crystal on top, and smaller ones on side branches. The shape of the trees of the geodes.</summary>
        Crystal,
        /// <summary>Two tiles wide and very tall trunk, with crowns on both sides at several heights. The shape of most trees of the dark forest.</summary>
        Giant
    }

    /// <summary>
    /// The shape of one tree, independent of the map it is planted on.
    /// </summary>
    /// <remarks>
    /// Coordinates are relative to the first free tile above the ground: x grows to the right and y grows down,
    /// so the tree occupies y &lt;= 0. The skeleton (trunk and limbs) is laid out first and crowns are attached to the
    /// ends of the limbs, so leaves always belong to a branch.
    /// </remarks>
    public class TreeBlueprint
    {
        /// <summary>Rows above the ground kept free of leaves, so the trunk and a player (3 tiles tall) next to it stay visible.</summary>
        public const int Clearance = 4;

        /// <summary>The most rows a giant tree takes above the ground.</summary>
        public const int MaxGiantHeight = 56;

        /// <summary>Rows of the trunk of a giant tree below its first branch.</summary>
        private const int GiantFoot = 9;

        private readonly Random random;
        private readonly HashSet<Point> wood = new HashSet<Point>();
        private readonly HashSet<Point> leaves = new HashSet<Point>();

        public TreeShape Shape { get; }
        /// <summary>Width of the trunk at the ground; it covers x = 0 .. TrunkWidth - 1.</summary>
        public int TrunkWidth { get; private set; } = 1;
        public IReadOnlyCollection<Point> Wood => wood;
        public IReadOnlyCollection<Point> Leaves => leaves;
        /// <summary>Rows the tree needs above the ground.</summary>
        public int Height => 1 - wood.Concat(leaves).Min(p => p.Y);

        private TreeBlueprint(TreeShape shape, Random random)
        {
            Shape = shape;
            this.random = random;
        }

        public static TreeBlueprint Create(Random random) => Create(PickShape(random), random);

        public static TreeBlueprint Create(TreeShape shape, Random random)
        {
            var tree = new TreeBlueprint(shape, random);
            switch (shape)
            {
                case TreeShape.Forked: tree.BuildForked(); break;
                case TreeShape.Grand: tree.BuildGrand(); break;
                case TreeShape.Umbrella: tree.BuildUmbrella(); break;
                case TreeShape.Pine: tree.BuildPine(); break;
                case TreeShape.Slender: tree.BuildSlender(); break;
                case TreeShape.Palm: tree.BuildPalm(); break;
                case TreeShape.Ipe: tree.BuildIpe(); break;
                case TreeShape.Mushroom: tree.BuildMushroom(); break;
                case TreeShape.Dead: tree.BuildDead(); break;
                case TreeShape.Burning: tree.BuildBurning(); break;
                case TreeShape.Crystal: tree.BuildCrystal(); break;
                case TreeShape.Giant: tree.BuildGiant(); break;
                default: tree.BuildOak(); break;
            }
            tree.TidyLeaves();
            return tree;
        }

        private static TreeShape PickShape(Random random)
        {
            int roll = random.Next(100);
            if (roll < 28) return TreeShape.Oak;
            if (roll < 54) return TreeShape.Forked;
            if (roll < 67) return TreeShape.Grand;
            if (roll < 79) return TreeShape.Umbrella;
            if (roll < 90) return TreeShape.Pine;
            return TreeShape.Slender;
        }

        #region Shapes
        private void BuildOak()
        {
            int side = RandomSide();
            int height = random.Next(9, 14);
            var top = Limb(new Point(0, 0), 0, height - 3);
            top = Limb(top, side * random.Next(0, 3), 3);
            Crown(top, Range(4.2, 5.6), Range(3.2, 4.2));

            // side branches at different heights, alternating sides
            int branches = random.Next(1, 4);
            for (int i = 0; i < branches; i++)
            {
                side = -side;
                Branch(Clearance + i * 2, side, random.Next(4, 7), random.Next(1, 3), Range(2.4, 3.2), Range(1.8, 2.4));
            }
        }

        private void BuildForked()
        {
            int side = RandomSide();
            var fork = Limb(new Point(0, 0), 0, random.Next(4, 7));

            // a tall limb on one side and a shorter one on the other
            int rise = random.Next(6, 9);
            var tall = Limb(fork, side * random.Next(2, 4), rise);
            var low = Limb(fork, -side * random.Next(4, 7), random.Next(3, 5));

            // sometimes a third one, leaving the straight part of the tall limb
            if (random.NextDouble() < 0.5)
            {
                Branch(-tall.Y - 3, side, random.Next(3, 6), 1, Range(2.2, 3.0), Range(1.7, 2.2));
            }
            Crown(low, Range(3.0, 4.0), Range(2.2, 2.9));
            Crown(tall, Range(3.6, 4.8), Range(2.8, 3.6));
        }

        private void BuildGrand()
        {
            TrunkWidth = 2;
            int height = random.Next(9, 13);
            int thick = height - random.Next(2, 4); // the second column stops a bit below the top
            for (int y = 0; y > -height; y--) wood.Add(new Point(0, y));
            for (int y = 0; y > -thick; y--) wood.Add(new Point(1, y));

            // the top splits in two
            var left = Limb(new Point(0, 1 - height), -random.Next(2, 4), random.Next(3, 5));
            var right = Limb(new Point(1, 1 - thick), random.Next(3, 6), random.Next(4, 7));

            // long lower limbs on both sides
            Branch(Clearance + random.Next(0, 2), -1, random.Next(5, 9), random.Next(1, 4), Range(3.0, 3.9), Range(2.1, 2.7));
            Branch(Clearance + random.Next(0, 2), 1, random.Next(6, 10), random.Next(1, 3), Range(3.0, 3.9), Range(2.1, 2.7));

            Crown(right, Range(4.0, 5.2), Range(3.0, 3.8));
            Crown(left, Range(4.2, 5.4), Range(3.2, 4.0));
        }

        private void BuildGiant()
        {
            TrunkWidth = 2;
            int height = random.Next(33, 41);
            int thick = height - random.Next(1, 3); // the second column stops a bit below the top
            for (int y = 0; y > -height; y--) wood.Add(new Point(0, y));
            for (int y = 0; y > -thick; y--) wood.Add(new Point(1, y));

            var left = Limb(new Point(0, 1 - height), -random.Next(4, 7), random.Next(4, 7));
            var right = Limb(new Point(1, 1 - thick), random.Next(4, 7), random.Next(4, 7));

            // Limbs all along the trunk, the lowest ones the longest, which leave the foot bare so that one can see and walk below
            int side = RandomSide();
            for (int at = GiantFoot + random.Next(0, 3); at < thick - 4; at += random.Next(3, 5))
            {
                Branch(at, side, random.Next(5, 9) - at / 15, random.Next(1, 4), Range(3.2, 4.4), Range(2.2, 3.0));
                side = -side;
            }

            Crown(right, Range(5.4, 7.0), Range(4.2, 5.4));
            Crown(left, Range(5.4, 7.0), Range(4.2, 5.4));
        }

        private void BuildUmbrella()
        {
            int side = RandomSide();
            var bend = Limb(new Point(0, 0), 0, random.Next(4, 7));
            var top = Limb(bend, side * random.Next(2, 5), random.Next(6, 9));
            var low = Limb(bend, -side * random.Next(4, 7), random.Next(2, 5));
            Pad(low, random.Next(3, 5));
            Pad(top, random.Next(5, 8));
        }

        private void BuildPine()
        {
            // Tiers from top to bottom: each one widens row by row and the next one starts narrower again.
            int tiers = random.Next(3, 6);
            var widths = new List<int>();
            for (int tier = 0; tier < tiers; tier++)
            {
                int rows = tier == 0 || random.NextDouble() < 0.75 ? 3 : 2;
                for (int i = 0; i < rows; i++) widths.Add(tier + i);
            }

            int bottom = -Clearance - random.Next(0, 2);
            int top = bottom - widths.Count + 1;
            Limb(new Point(0, 0), 0, -bottom);
            for (int i = 0; i < widths.Count; i++)
            {
                for (int x = -widths[i]; x <= widths[i]; x++) leaves.Add(new Point(x, top + i));
            }
            wood.ExceptWith(leaves); // the trunk stays hidden behind the tiers
        }

        private void BuildSlender()
        {
            int crown = random.Next(7, 11);
            int trunk = random.Next(6, 9);
            var top = Limb(new Point(0, 0), 0, trunk);
            Branch(Clearance, RandomSide(), random.Next(3, 5), 1, Range(1.6, 2.0), Range(1.3, 1.6));
            Crown(new Point(top.X, top.Y - crown / 4), Range(2.0, 2.8), crown / 2.0);
        }

        private void BuildPalm()
        {
            int side = RandomSide();
            var top = Limb(new Point(0, 0), 0, random.Next(3, 6));
            for (int bends = random.Next(1, 3); bends > 0; bends--) top = Limb(top, side, random.Next(3, 6));

            leaves.Add(new Point(top.X, top.Y - 1));
            foreach (int direction in new[] { -1, 1 })
            {
                void Leaf(int x, int y) => leaves.Add(new Point(top.X + direction * x, top.Y + y));
                // one frond rises a little and the other hangs down from its end
                for (int x = 1; x <= 3; x++) Leaf(x, -1);
                Leaf(1, -2);
                Leaf(2, -2);
                for (int x = 2; x <= 4; x++) Leaf(x, 0);
                int reach = random.Next(4, 6), droop = random.Next(1, 3);
                for (int x = 4; x <= reach; x++) Leaf(x, 1);
                for (int y = 2; y <= droop; y++) Leaf(reach, y);
            }
        }

        private void BuildIpe()
        {
            int side = RandomSide();
            var fork = Limb(new Point(0, 0), 0, random.Next(5, 8));
            var middle = Limb(fork, side * random.Next(0, 2), random.Next(5, 7));
            var low = Limb(fork, -side * random.Next(3, 6), random.Next(2, 4));
            var high = Limb(fork, side * random.Next(4, 7), random.Next(3, 5));
            Crown(low, Range(2.6, 3.4), Range(2.0, 2.6));
            Crown(high, Range(2.8, 3.8), Range(2.0, 2.8));
            Crown(middle, Range(3.8, 5.0), Range(2.8, 3.6));
        }

        private void BuildMushroom()
        {
            int height = random.Next(Clearance, 11);
            var top = Limb(new Point(0, 0), 0, height - 1);
            int radius = Math.Clamp(height / 2 + random.Next(0, 2), 2, 5);
            Cap(top, radius, radius < 4 ? 2 : 3);

            // a small one that fits below the cap
            if (height >= 9 && random.Next(3) > 0)
            {
                int side = RandomSide();
                var path = LimbPath(new Point(0, -random.Next(2, 4)), side * random.Next(2, 4), 1, 2);
                wood.UnionWith(path);
                Cap(path[path.Count - 1], 1, 2);
            }
        }

        private void BuildDead()
        {
            int side = RandomSide();
            var bend = Limb(new Point(0, 0), 0, random.Next(4, 7));
            bend = Limb(bend, side * random.Next(1, 3), random.Next(2, 4));
            var high = Limb(bend, -side * random.Next(1, 4), random.Next(4, 7));
            var low = Limb(bend, side * random.Next(3, 6), random.Next(1, 4));

            // Only one end always keeps a few leaves
            Crown(high, Range(1.6, 2.3), Range(1.3, 1.7));
            if (random.Next(3) == 0) Crown(low, Range(1.4, 2.0), Range(1.2, 1.5));

            int branches = random.Next(1, 4);
            for (int i = 0; i < branches; i++)
            {
                side = -side;
                Branch(Clearance - 1 + i * 2, side, random.Next(2, 5), random.Next(1, 3), 0, 0);
            }
        }

        private void BuildBurning()
        {
            int side = RandomSide();
            var fork = Limb(new Point(0, 0), side * random.Next(0, 2), random.Next(4, 6));
            var high = Limb(fork, -side * random.Next(1, 4), random.Next(4, 7));
            var low = Limb(fork, side * random.Next(3, 6), random.Next(2, 4));

            // Taller than wide, with a smaller tongue on top
            foreach (var (tip, size) in new[] { (high, 1.0), (low, 0.75) })
            {
                double radius = Range(2.3, 3.1) * size;
                Crown(tip, radius, radius * Range(1.1, 1.4));
                Crown(new Point(tip.X + RandomSide(), tip.Y - (int)(radius * 1.3)), radius * 0.6, radius * 0.9);
            }

            if (random.Next(2) == 0) Branch(Clearance - 1, -side, random.Next(2, 4), 1, 0, 0);
        }

        private void BuildCrystal()
        {
            int height = random.Next(5, 9);
            int radius = random.Next(3) == 0 ? 1 : 2;
            var top = Limb(new Point(0, 0), 0, height - 1);
            Shard(top, radius, radius == 1 ? random.Next(5, 8) : random.Next(6, 11));

            // Up to one on each side, at different heights if the trunk is long enough, and far enough to stand on their own
            int side = RandomSide();
            for (int i = 0; i < 2; i++)
            {
                if (i == 1 && random.Next(4) == 0) break;
                int start = Math.Min(Clearance - 1 + i * random.Next(1, 4), height - 2);
                var path = LimbPath(new Point(0, -start), side * (radius + random.Next(3, 5)), random.Next(1, 4), 2);
                wood.UnionWith(path);
                Shard(path[path.Count - 1], 1, random.Next(4, 7));
                side = -side;
            }
        }

        /// <summary>Adds a crystal that grows out of the tip of a limb: narrow at the foot and with a long point.</summary>
        /// <param name="radius">Tiles to each side at its widest.</param>
        private void Shard(Point tip, int radius, int height)
        {
            for (int row = 0; row < height; row++)
            {
                int half = Math.Min(radius, Math.Min(row + 1, (height - row) / 2));
                for (int x = -half; x <= half; x++) leaves.Add(new Point(tip.X + x, tip.Y - row));
            }
        }

        /// <summary>Adds the domed cap of a mushroom, flat at the bottom, on top of a stem.</summary>
        private void Cap(Point top, int radius, int rows)
        {
            for (int row = 0; row < rows; row++)
            {
                int half = (int)Math.Round(radius * Math.Sqrt(1 - Math.Pow(row / (double)rows, 2)));
                if (row == rows - 1) half = Math.Min(half, radius - 1);
                for (int x = -half; x <= half; x++) leaves.Add(new Point(top.X + x, top.Y - 1 - row));
            }
        }
        #endregion

        #region Building blocks
        /// <summary>
        /// Adds a limb that starts at an existing tile and moves <paramref name="dx"/> tiles sideways and
        /// <paramref name="up"/> tiles up.
        /// </summary>
        /// <returns>The tip of the limb.</returns>
        private Point Limb(Point start, int dx, int up)
        {
            var path = LimbPath(start, dx, up, 0);
            wood.UnionWith(path);
            return path[path.Count - 1];
        }

        /// <summary>
        /// Adds a side branch with a crown to the trunk, at the given height or the closest one above where it does not
        /// touch other wood. Adds nothing if there is no such place. Without a radius, the branch is bare.
        /// </summary>
        private void Branch(int height, int side, int length, int up, double crownRadiusX, double crownRadiusY)
        {
            for (int y = -height; y >= -height - 3; y--)
            {
                var row = wood.Where(p => p.Y == y).ToList();
                if (row.Count == 0) return;
                var start = new Point(side < 0 ? row.Min(p => p.X) : row.Max(p => p.X), y);

                // leave the trunk horizontally, so the branch does not grow stuck to it
                var path = LimbPath(start, side * length, up, 2);
                bool free = path.Skip(1).All(p => !wood.Contains(p)) &&
                            path.Skip(1).All(p => !Sides(p).Any(n => n != start && wood.Contains(n)));
                // only leave upright wood, not the end of another limb
                if (!free || !wood.Contains(new Point(start.X, start.Y + 1))) continue;

                wood.UnionWith(path);
                if (crownRadiusX > 0) Crown(path[path.Count - 1], crownRadiusX, crownRadiusY);
                return;
            }
        }

        /// <summary>
        /// Tiles of a limb, each sharing a side with the previous one. Limbs curve upwards: flat ones run sideways and
        /// then climb diagonally, steep ones climb diagonally and then go straight up. The diagonals are staircases,
        /// which <see cref="TreeAutotile"/> draws as straight slanted wood.
        /// </summary>
        private static List<Point> LimbPath(Point start, int dx, int up, int minFlat)
        {
            int side = Math.Sign(dx), across = Math.Abs(dx);
            int flat = Math.Min(across, Math.Max(minFlat, across - up));
            var path = new List<Point> { start };
            var current = start;
            void Step(int x, int y)
            {
                current = new Point(current.X + x, current.Y + y);
                path.Add(current);
            }

            for (int i = 0; i < flat; i++) Step(side, 0);
            int climbed = 0;
            for (int i = flat; i < across; i++)
            {
                // after a flat part the staircase continues with a step up
                if (flat > 0 && climbed < up) { Step(0, -1); climbed++; }
                Step(side, 0);
                if (flat == 0 && climbed < up) { Step(0, -1); climbed++; }
            }
            for (; climbed < up; climbed++) Step(0, -1);
            return path;
        }

        /// <summary>
        /// Adds a crown around the tip of a limb: a wide ellipse with a flatter bottom and a few smaller ones bulging out
        /// of its upper half, like a cloud. The limb ends in its lower half.
        /// </summary>
        private void Crown(Point tip, double radiusX, double radiusY)
        {
            double centerY = tip.Y - radiusY / 3;
            Lobe(tip.X, centerY, radiusX, radiusY);

            int lobes = random.Next(2, 4);
            double angle = Range(0.15, 0.35) * Math.PI;
            for (int i = 0; i < lobes; i++)
            {
                double x = tip.X + Math.Cos(angle) * radiusX * 0.5;
                double y = centerY - Math.Sin(angle) * radiusY * 0.6;
                Lobe(x, y, radiusX * Range(0.4, 0.6), Math.Max(1.2, radiusY * Range(0.5, 0.65)));
                angle += Range(0.25, 0.4) * Math.PI;
            }
        }

        /// <summary>Adds a flat pad of leaves, three rows high and tapered at both ends, on the tip of a limb.</summary>
        private void Pad(Point tip, int radius)
        {
            var insets = new[] { random.Next(2, 4), 0, random.Next(1, 3) };
            for (int i = 0; i < insets.Length; i++)
            {
                int left = radius - insets[i] - random.Next(0, 2), right = radius - insets[i] - random.Next(0, 2);
                for (int x = -left; x <= right; x++)
                {
                    var p = new Point(tip.X + x, tip.Y - 2 + i);
                    if (p.Y <= -Clearance && !wood.Contains(p)) leaves.Add(p);
                }
            }
        }

        private void Lobe(double centerX, double centerY, double radiusX, double radiusY)
        {
            for (int y = (int)Math.Floor(centerY - radiusY); y <= Math.Ceiling(centerY + radiusY); y++)
            {
                if (y > -Clearance) break;
                double ny = (y - centerY) / (y > centerY ? radiusY * 0.8 : radiusY);
                for (int x = (int)Math.Floor(centerX - radiusX); x <= Math.Ceiling(centerX + radiusX); x++)
                {
                    double nx = (x - centerX) / radiusX;
                    if (nx * nx + ny * ny > 1) continue;

                    var p = new Point(x, y);
                    if (!wood.Contains(p)) leaves.Add(p); // limbs stay visible in front of the crown
                }
            }
        }

        /// <summary>Fills one-tile holes and removes leaves that stick out alone, so crowns have clean outlines.</summary>
        private void TidyLeaves()
        {
            leaves.ExceptWith(wood);
            // the notches and single-tile top of a pine, the thin fronds of a palm, the caps and the points of the crystals are on purpose
            if (Shape is TreeShape.Pine or TreeShape.Palm or TreeShape.Mushroom or TreeShape.Crystal) return;

            int Neighbours(Point p) => Sides(p).Count(n => leaves.Contains(n) || wood.Contains(n));

            var holes = leaves.SelectMany(Sides).Distinct()
                .Where(p => p.Y <= -Clearance && !leaves.Contains(p) && !wood.Contains(p) && Neighbours(p) >= 3).ToList();
            leaves.UnionWith(holes);

            foreach (var lonely in leaves.Where(p => Neighbours(p) <= 1).ToList()) leaves.Remove(lonely);
        }

        internal static IEnumerable<Point> Sides(Point p)
        {
            yield return new Point(p.X, p.Y - 1);
            yield return new Point(p.X + 1, p.Y);
            yield return new Point(p.X, p.Y + 1);
            yield return new Point(p.X - 1, p.Y);
        }

        private int RandomSide() => random.Next(2) == 0 ? -1 : 1;

        private double Range(double min, double max) => min + random.NextDouble() * (max - min);
        #endregion
    }
}
