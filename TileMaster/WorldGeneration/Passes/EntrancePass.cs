using System;
using System.Linq;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>
    /// Opens caves on the surface: winding ones that lead down to the caverns, chasms that drop there almost
    /// straight, and grottos that end after a short way. The closest to the spawn on each side is always a winding one.
    /// </summary>
    public class EntrancePass : IWorldGenPass
    {
        public string Name => "Opening cave entrances";

        private const int MinSpawnDistance = 55;
        private const int MaxSpawnDistance = 120;
        private const int MinSpacing = 90;
        private const int MaxSpacing = 210;
        private const int EdgeDistance = 40;
        private const int OasisGap = 10;

        private enum Kind { Winding, Chasm, Grotto }
        /// <summary>Repeated kinds are more common.</summary>
        private static readonly Kind[] Kinds = { Kind.Winding, Kind.Winding, Kind.Chasm, Kind.Grotto, Kind.Grotto };

        public void Apply(WorldGenContext context, Random random)
        {
            foreach (int side in new[] { -1, 1 })
            {
                var kind = Kind.Winding;
                int x = context.SpawnX + side * random.Next(MinSpawnDistance, MaxSpawnDistance);
                while (x >= EdgeDistance && x < context.Width - EdgeDistance)
                {
                    // a cave would drain the oasis
                    if (context.Desert?.IsOasis(x) == true) x = context.Desert.Center + side * (Desert.OasisRadius + OasisGap);

                    context.Entrances.Add(x);
                    if (kind == Kind.Grotto) OpenGrotto(context, x, random);
                    else OpenWayDown(context, x, kind == Kind.Chasm, random);
                    kind = Kinds[random.Next(Kinds.Length)];
                    x += side * random.Next(MinSpacing, MaxSpacing);
                }
            }
        }

        /// <summary>A sloping passage with a small chamber at its end.</summary>
        private static void OpenGrotto(WorldGenContext context, int x, Random random)
        {
            int y = context.Surface[x] - 1;
            float endX = x + GetUphillDirection(context, x) * random.Next(18, 36), endY = y + random.Next(18, 30);
            Brush.Tunnel(context, x, y, endX, endY, 2.3f, 4f, random.Next(), context.Carve);
            Brush.Blob(endX, endY, random.Next(8, 15), random.Next(4, 7), 0.4f, random.Next(), context.Carve, floor: 0.6f);
        }

        private static void OpenWayDown(WorldGenContext context, int entranceX, bool chasm, Random random)
        {
            float x = entranceX, y = context.Surface[entranceX] - 1;
            int rockTop = context.GetLayerRange(WorldLayer.Rock, entranceX).Top;

            if (chasm)
            {
                float bottomX = x + random.Next(-10, 11);
                float bottomY = rockTop + random.Next(0, 30);
                Brush.Tunnel(context, x, y, bottomX, bottomY, 2.5f, 5f, random.Next(), context.Carve);
                (x, y) = (bottomX, bottomY);
            }
            else
            {
                // back and forth down to the rock
                int direction = GetUphillDirection(context, entranceX);
                do
                {
                    float nextX = Math.Clamp(x + direction * random.Next(18, 60), EdgeDistance / 2, context.Width - EdgeDistance / 2);
                    float nextY = y + random.Next(15, 30);
                    Brush.Tunnel(context, x, y, nextX, nextY, 2.3f, 4f, random.Next(), context.Carve);
                    (x, y) = (nextX, nextY);
                    direction = -direction;
                }
                while (y < rockTop);
            }

            if (context.Caverns.Count == 0) return;
            var target = context.Caverns.MinBy(cavern => TunnelPass.Distance(x, y, cavern.X, cavern.Y));
            Brush.Tunnel(context, x, y, target.X, target.Y, 2f, 3.5f, random.Next(), context.Carve);
        }

        /// <summary>Caves start into the hill rather than out of it.</summary>
        private static int GetUphillDirection(WorldGenContext context, int x) =>
            SurfaceAt(context, x + 20) < SurfaceAt(context, x - 20) ? 1 : -1;

        private static int SurfaceAt(WorldGenContext context, int x) => context.Surface[Math.Clamp(x, 0, context.Width - 1)];
    }
}
