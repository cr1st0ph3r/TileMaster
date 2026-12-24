using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;

namespace TileMaster.Map
{
    /// <summary>
    /// Finds what comes down when a trunk, or the ground under one, is mined: the wood that no longer reaches the
    /// ground and the leaves that hung from it.
    /// </summary>
    /// <remarks>
    /// Trees are only tiles, and nothing says which tree a tile is part of. Branches and crowns of neighbouring trees
    /// can touch, so each piece of wood counts as part of the tree whose foot is the closest, and each leaf as part of
    /// the closest wood. Otherwise a felled tree would keep hanging from the one next to it.
    /// </remarks>
    public static class TreeFelling
    {
        /// <summary>Whether a tile is what trees, or cacti, are made of: it needs to reach the ground.</summary>
        public static bool IsStem(int tileId) => TreeSpecies.IsTrunk(tileId) || tileId == (int)TileType.Cactus;

        /// <param name="mined">The tile that was mined. It must already be air.</param>
        /// <param name="minedId">What it was before: a trunk, a cactus or a solid block.</param>
        public static List<CollisionTile> FindFalling(Map map, Point mined, int minedId)
        {
            bool wasTrunk = IsStem(minedId);
            var start = wasTrunk ? mined : new Point(mined.X, mined.Y - 1);
            var falling = new List<CollisionTile>();

            // A cactus next to a tree is not part of it
            int stemId = wasTrunk ? minedId : map.GetTileAt(start.X, start.Y)?.TileId ?? 0;
            if (!IsStem(stemId)) return falling;

            // The tree is looked at as it was before, with the mined tile still in place. Limbs of trees of different
            // species can cross too, so all trunks count as the same wood
            bool isCactus = stemId == (int)TileType.Cactus;
            bool WasWood(Point p) => (wasTrunk && p == mined) || (isCactus ? IsCactus(map, p) : IsTrunk(map, p));
            if (!WasWood(start)) return falling;

            bool WasSolid(Point p) => (!wasTrunk && p == mined) || map.GetTileAt(p.X, p.Y)?.IsSolid == true;
            bool WasFoot(Point p)
            {
                var below = new Point(p.X, p.Y + 1);
                if (WasWood(below) || !WasSolid(below)) return false;

                // A branch can rest on a hillside, but unlike the foot of a trunk it always continues sideways.
                // The two halves of a wide trunk also continue upwards together.
                foreach (int side in new[] { -1, 1 })
                {
                    if (WasWood(new Point(p.X + side, p.Y)) &&
                        !(WasWood(new Point(p.X, p.Y - 1)) && WasWood(new Point(p.X + side, p.Y - 1)))) return false;
                }
                return true;
            }

            var connected = Spread(new[] { start }, WasWood).Keys;
            var feet = connected.Where(WasFoot).OrderBy(p => p.X).ToList();
            var tree = OwnTree(start, feet, WasWood);

            var standingFeet = feet.Where(p => tree.Contains(p) && p != mined && new Point(p.X, p.Y + 1) != mined);
            var standing = Spread(standingFeet, p => tree.Contains(p) && p != mined);
            var fallingWood = tree.Where(p => p != mined && !standing.ContainsKey(p)).ToHashSet();

            if (isCactus) return fallingWood.Select(p => map.GetTileAt(p.X, p.Y)).ToList(); // no leaves

            var bare = new HashSet<Point>(fallingWood);
            if (wasTrunk) bare.Add(mined);
            foreach (var p in fallingWood.Concat(FindFallingLeaves(map, bare))) falling.Add(map.GetTileAt(p.X, p.Y));
            return falling;
        }

        /// <summary>The connected wood that is closer to the foot of the tree of <paramref name="start"/> than to any other.</summary>
        private static HashSet<Point> OwnTree(Point start, List<Point> feet, Func<Point, bool> isWood)
        {
            // Trees are never planted right next to each other, so feet side by side are of the same wide trunk
            var trees = new List<List<Point>>();
            foreach (var foot in feet)
            {
                if (trees.Count > 0 && foot.X - trees[^1][^1].X <= 1) trees[^1].Add(foot);
                else trees.Add(new List<Point> { foot });
            }
            if (trees.Count <= 1) return Spread(new[] { start }, isWood).Keys.ToHashSet();

            var distances = trees.Select(t => Spread(t, isWood)).ToList();
            int Owner(Point p) => Enumerable.Range(0, distances.Count).MinBy(i => distances[i][p]);
            int own = Owner(start);
            return distances[own].Keys.Where(p => Owner(p) == own).ToHashSet();
        }

        /// <summary>The leaves that are closer to the wood that is gone than to any other wood.</summary>
        private static IEnumerable<Point> FindFallingLeaves(Map map, HashSet<Point> goneWood)
        {
            bool IsLeaf(Point p) => TreeSpecies.IsLeaf(map.GetTileAt(p.X, p.Y)?.TileId);
            var fromGone = Spread(goneWood, IsLeaf);
            var leaves = fromGone.Keys.Where(IsLeaf).ToList();

            var otherWood = leaves.SelectMany(TreeBlueprint.Sides).Distinct()
                .Where(p => !goneWood.Contains(p) && IsTrunk(map, p)).ToList();
            var fromOther = Spread(otherWood, IsLeaf);
            return leaves.Where(p => !fromOther.TryGetValue(p, out int distance) || fromGone[p] < distance);
        }

        /// <summary>Steps from the closest start to every tile that can be reached through tiles that match.</summary>
        private static Dictionary<Point, int> Spread(IEnumerable<Point> starts, Func<Point, bool> matches)
        {
            var steps = new Dictionary<Point, int>();
            var queue = new Queue<Point>();
            foreach (var start in starts)
            {
                if (steps.TryAdd(start, 0)) queue.Enqueue(start);
            }
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                foreach (var side in TreeBlueprint.Sides(p))
                {
                    if (!steps.ContainsKey(side) && matches(side))
                    {
                        steps.Add(side, steps[p] + 1);
                        queue.Enqueue(side);
                    }
                }
            }
            return steps;
        }

        private static bool IsTrunk(Map map, Point p) => TreeSpecies.IsTrunk(map.GetTileAt(p.X, p.Y)?.TileId);

        private static bool IsCactus(Map map, Point p) => map.GetTileAt(p.X, p.Y)?.TileId == (int)TileType.Cactus;
    }
}
