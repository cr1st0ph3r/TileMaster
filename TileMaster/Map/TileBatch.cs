using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;

namespace TileMaster.Map
{
    /// <summary>
    /// Draws sprites like <see cref="SpriteBatch"/> does, but with a colour for each corner that the GPU blends across
    /// the sprite. SpriteBatch only takes one colour per sprite, which shows light as squares.
    /// </summary>
    public sealed class TileBatch : IDisposable
    {
        private const int MaxQuads = 4096;

        private readonly GraphicsDevice device;
        private readonly SpriteEffect effect;
        private readonly VertexPositionColorTexture[] vertices = new VertexPositionColorTexture[MaxQuads * 4];
        private readonly short[] indices = new short[MaxQuads * 6];
        private int quads;
        private Texture2D texture;

        public TileBatch(GraphicsDevice device)
        {
            this.device = device;
            effect = new SpriteEffect(device);
        }

        /// <summary>Must not be called between Begin and End of a <see cref="SpriteBatch"/>, or the order is lost.</summary>
        public void Begin(Matrix transform)
        {
            effect.TransformMatrix = transform;
            device.BlendState = BlendState.AlphaBlend;
            device.DepthStencilState = DepthStencilState.None;
            device.RasterizerState = RasterizerState.CullNone;
            device.SamplerStates[0] = SamplerState.PointClamp;
        }

        public void End() => Flush();

        /// <param name="light">Belongs to the corners of <paramref name="area"/>, also when the sprite is rotated.</param>
        /// <param name="quarterTurns">Clockwise turns of the sprite inside the area.</param>
        public void Draw(Texture2D texture, Rectangle area, Rectangle? source, in QuadLight light, int quarterTurns = 0)
        {
            Draw(texture, new Vector2(area.Left, area.Top), new Vector2(area.Right, area.Bottom), source, light, quarterTurns);
        }

        /// <param name="mirrored">Swaps the left and right of the sprite, before turning it.</param>
        public void Draw(Texture2D texture, Vector2 topLeft, Vector2 bottomRight, Rectangle? source, in QuadLight light, int quarterTurns = 0, bool mirrored = false)
        {
            if (quads == MaxQuads || (quads > 0 && texture != this.texture)) Flush();
            this.texture = texture;

            Rectangle s = source ?? texture.Bounds;
            float left = s.Left / (float)texture.Width, right = s.Right / (float)texture.Width;
            float top = s.Top / (float)texture.Height, bottom = s.Bottom / (float)texture.Height;
            if (mirrored) (left, right) = (right, left);

            // Clockwise from the top left. Turning the sprite moves its corners along
            Span<Vector2> uv = stackalloc Vector2[] { new(left, top), new(right, top), new(right, bottom), new(left, bottom) };
            int turn = 4 - (quarterTurns & 3);
            int v = quads * 4;
            vertices[v] = new(new Vector3(topLeft, 0), light.TopLeft, uv[turn & 3]);
            vertices[v + 1] = new(new Vector3(bottomRight.X, topLeft.Y, 0), light.TopRight, uv[(turn + 1) & 3]);
            vertices[v + 2] = new(new Vector3(bottomRight, 0), light.BottomRight, uv[(turn + 2) & 3]);
            vertices[v + 3] = new(new Vector3(topLeft.X, bottomRight.Y, 0), light.BottomLeft, uv[(turn + 3) & 3]);

            // Split along the diagonal with the most similar light, the other one would show as a crease
            int first = Difference(light.TopLeft, light.BottomRight) <= Difference(light.TopRight, light.BottomLeft) ? 0 : 1;
            int i = quads * 6;
            indices[i] = (short)(v + first);
            indices[i + 1] = (short)(v + first + 1);
            indices[i + 2] = (short)(v + first + 2);
            indices[i + 3] = (short)(v + first);
            indices[i + 4] = (short)(v + first + 2);
            indices[i + 5] = (short)(v + ((first + 3) & 3));
            quads++;
        }

        private static int Difference(Color a, Color b) => Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B);

        private void Flush()
        {
            if (quads == 0) return;
            effect.CurrentTechnique.Passes[0].Apply();
            device.Textures[0] = texture;
            device.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, vertices, 0, quads * 4, indices, 0, quads * 2);
            quads = 0;
        }

        public void Dispose() => effect.Dispose();
    }
}
