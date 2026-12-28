using System;
using System.Collections.Generic;
using TileMaster.Entity.Enums;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>
    /// Chooses where the geodes will be, in the rock above the lava. Must run after the fungal chambers and before the other caves,
    /// which keep out of them. <see cref="GeodePass"/> builds them later.
    /// </summary>
    public class GeodeSitePass : IWorldGenPass
    {
        public string Name => "Hiding geodes";

        /// <summary>There is one for every so many tiles of the map, and at least one of each color if they fit.</summary>
        private const int TilesPerGeode = 600000;
        /// <summary>Places tried for the geodes of a world, and how many times all of them are placed anew if some don't fit.</summary>
        private const int Attempts = 400, Layouts = 40;

        /// <summary>
        /// Even the smallest covers a whole screen of 1920 x 1080 pixels (120 x 68 tiles) around its middle, and goes on at the
        /// sides, so there is always room off the screen for its mobs to appear.
        /// </summary>
        private const int MinRadiusX = 92, MaxRadiusX = 108;
        /// <summary>Height as a fraction of the width.</summary>
        private const float Flatness = 0.5f;

        /// <summary>Tiles kept between a geode and other biomes, the fungal chambers, the lava and the edges of the map.</summary>
        private const int Margin = 14;
        /// <summary>Tiles between two of them.</summary>
        private const int Spacing = 30;

        public void Apply(WorldGenContext context, Random random)
        {
            int wanted = Math.Max(Geode.Colors.Length, context.Width * context.Height / TilesPerGeode);
            int firstColor = random.Next(Geode.Colors.Length);

            // They take a lot of room, so a bad place for the first can leave none for the others
            var best = new List<Geode>();
            for (int layout = 0; layout < Layouts && best.Count < wanted; layout++)
            {
                var geodes = new List<Geode>();
                for (int i = 0; i < Attempts && geodes.Count < wanted; i++)
                {
                    int radiusX = random.Next(MinRadiusX, MaxRadiusX + 1), radiusY = (int)(radiusX * Flatness);
                    int left = radiusX + Margin, right = context.Width - radiusX - Margin;
                    int top = context.RockLevel + radiusY + Margin, bottom = Math.Min(context.LavaLevel, context.Height) - radiusY - Margin;
                    if (left >= right || top >= bottom) continue;

                    var color = Geode.Colors[(firstColor + geodes.Count) % Geode.Colors.Length];
                    var geode = new Geode(random.Next(left, right), random.Next(top, bottom), radiusX, radiusY, color);
                    if (IsSuitable(context, geodes, geode)) geodes.Add(geode);
                }
                if (geodes.Count > best.Count) best = geodes;
            }
            context.Geodes.AddRange(best);
        }

        private static bool IsSuitable(WorldGenContext context, List<Geode> geodes, Geode geode)
        {
            bool IsClose(int x, int y, int radiusX, int radiusY, int gap) =>
                Math.Abs(x - geode.X) < radiusX + geode.RadiusX + gap && Math.Abs(y - geode.Y) < radiusY + geode.RadiusY + gap;

            if (geodes.Exists(other => IsClose(other.X, other.Y, other.RadiusX, other.RadiusY, Spacing))) return false;
            if (context.FungalCaverns.Exists(chamber => IsClose(chamber.X, chamber.Y, chamber.RadiusX, chamber.RadiusY, Margin))) return false;

            for (int x = geode.X - geode.RadiusX - Margin; x <= geode.X + geode.RadiusX + Margin; x += 4)
            {
                for (int y = geode.Y - geode.RadiusY - Margin; y <= geode.Y + geode.RadiusY + Margin; y += 4)
                {
                    if (!context.IsGround(x, y)) return false;
                    if ((TileType)context.Tiles[x, y] is TileType.Snow or TileType.Ice or TileType.Sand or TileType.Sandstone
                        or TileType.VoidDirt or TileType.VoidStone) return false;
                }
            }
            return true;
        }
    }
}
