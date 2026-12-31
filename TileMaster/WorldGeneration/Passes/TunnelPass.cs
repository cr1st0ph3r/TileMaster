using System;
using System.Collections.Generic;
using System.Linq;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>
    /// Links the caverns with winding tunnels: the shortest network that reaches all of them,
    /// plus some extra links so there are loops and more than one way around.
    /// </summary>
    public class TunnelPass : IWorldGenPass
    {
        public string Name => "Digging tunnels";

        private const double ExtraLinkChance = 0.35;
        /// <summary>Caverns around each fungal chamber that are linked to it, so tunnels leave it in several directions.</summary>
        private const int ChamberLinks = 5;
        /// <summary>Makes climbing count as longer than walking, so most tunnels go sideways.</summary>
        private const float ClimbCost = 1.7f;

        public void Apply(WorldGenContext context, Random random)
        {
            foreach (var (a, b) in CreateLinks(context.Caverns, context.FungalCaverns, random))
            {
                float maxRadius = 2.5f + 1.7f * random.NextSingle();
                Brush.Tunnel(context, a.X, a.Y, b.X, b.Y, 1.7f, maxRadius, random.Next(), context.Carve);
            }
            LinkUnderworld(context, random);
        }

        /// <summary>
        /// Digs three ways down into each cavern of the underworld, from the caverns closest to them: one to the floor at each end,
        /// and one through the ceiling.
        /// </summary>
        private static void LinkUnderworld(WorldGenContext context, Random random)
        {
            if (context.Caverns.Count == 0) return;

            foreach (var target in context.UnderworldCaverns)
            {
                float middle = target.CenterX + (random.NextSingle() - 0.5f) * target.Width / 2;
                foreach (var (x, y) in new[] { (target.Left + 6f, target.CenterY), (middle, target.Top + 8f), (target.Right - 6f, target.CenterY) })
                {
                    var from = context.Caverns.MinBy(cavern => Distance(cavern.X, cavern.Y, x, y));
                    Brush.Tunnel(context, from.X, from.Y, x, y, 1.7f, 3f, random.Next(), context.Carve);
                }
            }
        }

        public static float Distance(float x1, float y1, float x2, float y2)
        {
            float dx = x1 - x2, dy = (y1 - y2) * ClimbCost;
            return MathF.Sqrt(dx * dx + dy * dy);
        }

        private static List<(Cavern, Cavern)> CreateLinks(List<Cavern> caverns, List<Cavern> chambers, Random random)
        {
            var links = new List<(Cavern, Cavern)>();
            if (caverns.Count < 2) return links;

            // Prim's algorithm: keep adding the cavern closest to the network
            var closest = new int[caverns.Count];
            var distance = new float[caverns.Count];
            var linked = new bool[caverns.Count];
            linked[0] = true;
            for (int i = 1; i < caverns.Count; i++) distance[i] = DistanceBetween(caverns[0], caverns[i]);

            for (int added = 1; added < caverns.Count; added++)
            {
                int next = -1;
                for (int i = 0; i < caverns.Count; i++)
                {
                    if (!linked[i] && (next < 0 || distance[i] < distance[next])) next = i;
                }
                linked[next] = true;
                links.Add((caverns[closest[next]], caverns[next]));

                for (int i = 0; i < caverns.Count; i++)
                {
                    float toNext = DistanceBetween(caverns[next], caverns[i]);
                    if (!linked[i] && toNext < distance[i])
                    {
                        distance[i] = toNext;
                        closest[i] = next;
                    }
                }
            }

            // Searching the list instead takes minutes in the largest worlds
            var known = new HashSet<(Cavern, Cavern)>(links);
            bool AreLinked(Cavern a, Cavern b) => known.Contains((a, b)) || known.Contains((b, a));
            void Link(Cavern a, Cavern b)
            {
                links.Add((a, b));
                known.Add((a, b));
            }

            foreach (var chamber in chambers)
            {
                foreach (var other in caverns.Where(other => other != chamber).OrderBy(other => DistanceBetween(chamber, other)).Take(ChamberLinks))
                {
                    if (!AreLinked(chamber, other)) Link(chamber, other);
                }
            }

            foreach (var cavern in caverns)
            {
                if (random.NextDouble() >= ExtraLinkChance) continue;
                // one of its closest neighbours that it is not linked to yet
                var candidates = caverns
                    .Where(other => other != cavern && !AreLinked(cavern, other))
                    .OrderBy(other => DistanceBetween(cavern, other)).Take(2).ToList();
                if (candidates.Count > 0) Link(cavern, candidates[random.Next(candidates.Count)]);
            }
            return links;
        }

        private static float DistanceBetween(Cavern a, Cavern b) => Distance(a.X, a.Y, b.X, b.Y);
    }
}
