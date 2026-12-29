using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using TileMaster.Entity.Enums;
using TileMaster.Helper;

namespace TileMaster.Manager
{
    /// <summary>
    /// The leaves and petals that now and then come off the trees on screen. They sway down to the ground, lie there for a
    /// moment and fade away. They are only for show.
    /// </summary>
    public class LeafManager
    {
        /// <summary>
        /// Chance per second that a leaf comes off each tile at the underside of a crown. Most trees have around ten of
        /// those, so each drops a leaf every several seconds.
        /// </summary>
        private const float DropChance = 1f / 80f;

        private const float MinSpeed = 22f;
        private const float MaxSpeed = 40f;

        /// <summary>Speed to the sides at the middle of each sway, in pixels per second.</summary>
        private const float SwaySpeed = 18f;
        /// <summary>How fast it goes through its sway, in radians per second.</summary>
        private const float SwayRate = 2.2f;
        /// <summary>How far it tilts at the ends of each sway, in radians.</summary>
        private const float MaxTilt = 0.7f;

        /// <summary>Seconds that a leaf stays on the ground, with the fade at the end.</summary>
        public const float RestSeconds = 4f;
        private const float FadeSeconds = 1.5f;

        /// <summary>Tiles above the screen where leaves also come off, for the trees whose crown is out of sight.</summary>
        private const int TilesAbove = 16;

        /// <summary>The longest time that a frame moves the leaves, to not go through a block after a pause.</summary>
        private const float MaxFrameSeconds = 0.1f;

        /// <param name="Position">The middle of its lower side, in world pixels.</param>
        /// <param name="Speed">Downwards, in pixels per second.</param>
        /// <param name="Phase">Where in its sway it is, in radians.</param>
        /// <param name="Rested">Seconds it has been on the ground.</param>
        public readonly record struct Leaf(Vector2 Position, float Speed, float Phase, int Width, Color Color, float Rested);

        private readonly Map.Map map;
        private readonly Random random;
        private readonly List<Leaf> leaves = new List<Leaf>();
        /// <summary>Part of a tile left over from the last frame.</summary>
        private float pending;
        private Texture2D pixel;

        public LeafManager(Map.Map map, Random random = null)
        {
            this.map = map;
            this.random = random ?? new Random();
        }

        public IReadOnlyList<Leaf> Leaves => leaves;

        /// <param name="visibleArea">The area on screen, in world pixels.</param>
        public void Update(GameTime gameTime, Rectangle visibleArea)
        {
            float seconds = Math.Min((float)gameTime.ElapsedGameTime.TotalSeconds, MaxFrameSeconds);

            Rectangle area = visibleArea;
            area.Inflate(2 * Global.TileSize, 2 * Global.TileSize);
            area.Y -= TilesAbove * Global.TileSize;
            area.Height += TilesAbove * Global.TileSize;

            int kept = 0;
            for (int i = 0; i < leaves.Count; i++)
            {
                if (TryMove(leaves[i], seconds, out var moved) && area.Contains(moved.Position)) leaves[kept++] = moved;
            }
            leaves.RemoveRange(kept, leaves.Count - kept);

            // Trying a few random tiles gives each the same chance, without going through all those on screen every frame
            int columns = area.Width / Global.TileSize;
            int rows = area.Height / Global.TileSize;
            pending += columns * rows * DropChance * seconds;
            for (; pending >= 1f; pending--)
            {
                TryDrop(ToTile(area.X) + random.Next(columns), ToTile(area.Y) + random.Next(rows));
            }
        }

        /// <summary>Drops a leaf from a tile, if it is at the underside of a crown.</summary>
        private void TryDrop(int x, int y)
        {
            if (GetColor(map.GetTileAt(x, y)?.TileId) is not Color color) return;
            var below = map.GetTileAt(x, y + 1);
            if (below == null || below.IsSolid || below.Water > 0 || Map.TreeSpecies.IsLeaf(below.TileId)) return;

            // Not all the same tone
            color = Color.Lerp(color, Color.Black, random.NextSingle() * 0.25f);
            var position = new Vector2((x + random.NextSingle()) * Global.TileSize, (y + 0.75f) * Global.TileSize);
            float speed = MathHelper.Lerp(MinSpeed, MaxSpeed, random.NextSingle());
            leaves.Add(new Leaf(position, speed, random.NextSingle() * MathHelper.TwoPi, random.Next(4, 6), color, 0f));
        }

        /// <summary>The color of what falls from a tile, or null if nothing does. The caps of giant mushrooms and the crystals have no leaves.</summary>
        private static Color? GetColor(int? tileId) => (TileType?)tileId switch
        {
            TileType.TreeLeaf => new Color(98, 156, 56),
            TileType.SnowyPineLeaf => new Color(74, 122, 106),
            TileType.VoidLeaf => new Color(72, 44, 112),
            TileType.AshLeaf => new Color(240, 110, 36),
            TileType.YellowIpeBlossom => new Color(246, 200, 54),
            TileType.PinkIpeBlossom => new Color(240, 146, 188),
            TileType.PurpleIpeBlossom => new Color(184, 100, 200),
            TileType.WhiteIpeBlossom => new Color(238, 232, 238),
            _ => null
        };

        /// <returns>Whether the leaf is still there: it fades on the ground, and is lost in water.</returns>
        private bool TryMove(Leaf leaf, float seconds, out Leaf moved)
        {
            moved = leaf;
            var down = leaf.Position + new Vector2(0f, leaf.Speed * seconds);
            if (IsBlocked(down))
            {
                moved = leaf with { Rested = leaf.Rested + seconds };
                return moved.Rested < RestSeconds;
            }

            // Also falls again when the block under it is gone
            float phase = leaf.Phase + SwayRate * seconds;
            var aside = down + new Vector2(MathF.Cos(phase) * SwaySpeed * seconds, 0f);
            moved = leaf with { Position = IsBlocked(aside) ? down : aside, Phase = phase };
            return !(GetTile(moved.Position)?.Water > 0);
        }

        private bool IsBlocked(Vector2 position)
        {
            var tile = GetTile(position);
            return tile != null && tile.IsSolid && SlopeCollisionHelper.IsPointCollidingWithSlope(tile, position.X, position.Y);
        }

        private Entity.Tiles.CollisionTile GetTile(Vector2 position) => map.GetTileAt(ToTile(position.X), ToTile(position.Y));

        private static int ToTile(float position) => (int)MathF.Floor(position / Global.TileSize);

        public void Draw(SpriteBatch spriteBatch)
        {
            if (leaves.Count == 0) return;
            if (pixel == null)
            {
                pixel = new Texture2D(spriteBatch.GraphicsDevice, 1, 1);
                pixel.SetData(new[] { Color.White });
            }

            foreach (var leaf in leaves)
            {
                float opacity = MathHelper.Clamp((RestSeconds - leaf.Rested) / FadeSeconds, 0f, 1f);
                var color = new Color(leaf.Color.ToVector3() * map.GetLightAt(leaf.Position).ToVector3()) * opacity;
                // Flat on the ground, and otherwise tilted towards the side it sways to
                float rotation = leaf.Rested > 0f ? 0f : MathF.Sin(leaf.Phase) * -MaxTilt;
                spriteBatch.Draw(pixel, leaf.Position, null, color, rotation, new Vector2(0.5f, 1f), new Vector2(leaf.Width, 2f), SpriteEffects.None, 0f);
            }
        }
    }
}
