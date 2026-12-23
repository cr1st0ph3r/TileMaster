using Microsoft.Xna.Framework;
using System;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;

namespace TileMaster.Map
{
    /// <summary>Draws the water and the lava of the tiles, see <see cref="CollisionTile.Water"/>.</summary>
    public static class WaterRenderer
    {
        private const float Opacity = 0.55f;
        /// <summary>Added on the line where water meets the air.</summary>
        private const float SurfaceOpacity = 0.6f;
        private const int SurfaceHeight = 2;

        // Lava glows on its own, whatever the light around it
        private static readonly QuadLight LavaColor = new QuadLight(new Color(215, 215, 215) * 0.92f);
        private static readonly QuadLight LavaSurfaceColor = new QuadLight(Color.White);

        /// <param name="slopes">
        /// Water on slopes goes behind the blocks, or it would cover their solid half. The rest goes over
        /// everything in the world, so what is under water is tinted.
        /// </param>
        public static void Draw(TileBatch batch, Map map, Rectangle visibleTiles, CornerLight cornerLight, bool slopes)
        {
            if (map.Chunks == null || !Global.AtlasMap.TryGetValue("Water1", out var waterTexture) ||
                !Global.AtlasMap.TryGetValue("Lava1", out var lavaTexture)) return;

            for (int y = visibleTiles.Top; y < visibleTiles.Bottom; y++)
            {
                for (int x = visibleTiles.Left; x < visibleTiles.Right; x++)
                {
                    var tile = map.GetTileAt(x, y);
                    if (tile == null || tile.Water == 0 || tile.IsSlope != slopes) continue;

                    var above = map.GetTileAt(x, y - 1);
                    int depth = GetDepth(tile, above);
                    var area = new Rectangle(x * Global.TileSize, (y + 1) * Global.TileSize - depth, Global.TileSize, depth);
                    var texture = tile.IsLava ? lavaTexture : waterTexture;
                    var light = tile.IsLava ? default : cornerLight.Get(x, y).Select(GetWaterLight);
                    batch.Draw(Global.Atlas, area, texture.Rectangle, tile.IsLava ? LavaColor : light.Select(color => color * Opacity));

                    bool touchesAir = above != null && above.Water == 0 && (depth < Global.TileSize || WaterManager.CanHoldWater(above));
                    if (touchesAir)
                    {
                        area.Height = Math.Min(SurfaceHeight, depth);
                        batch.Draw(Global.Atlas, area, texture.Rectangle, tile.IsLava ? LavaSurfaceColor : light.Select(color => color * SurfaceOpacity));
                    }
                }
            }
        }

        /// <summary>Keeps the brightness but little of the color: blue water would turn green in the orange light of torches.</summary>
        private static Color GetWaterLight(Color light)
        {
            int brightness = Math.Max(light.R, Math.Max(light.G, light.B));
            return Color.Lerp(light, new Color(brightness, brightness, brightness), 0.8f);
        }

        /// <summary>
        /// Height of the water of a tile in pixels. Under more water it always fills the tile, so falling water has no gaps.
        /// </summary>
        public static int GetDepth(CollisionTile tile, CollisionTile above)
        {
            if (tile.Water == 0) return 0;
            if (above != null && above.Water > 0) return Global.TileSize;
            return Math.Max(1, (int)Math.Round(tile.Water * Global.TileSize / (float)WaterManager.Full));
        }
    }
}
