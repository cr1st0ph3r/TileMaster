using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Misc;

namespace TileMaster.Manager
{
    public class DamageNumberManager
    {
        /// <summary>Vertical distance between stacked labels, in world pixels.</summary>
        public const float LabelSpacing = 18f;

        private List<DamageNumber> _damageNumbers = new List<DamageNumber>();

        public IReadOnlyList<DamageNumber> Labels => _damageNumbers.Where(dn => dn.IsLabel).ToList();

        public void Add(Vector2 position, int damage)
        {
            // Determine color based on damage (white to red gradient)
            // Regular damage is white, higher damage shifts towards red.
            // threshold for "higher than normal" gradient
            float t = MathHelper.Clamp((damage - 5) / 20f, 0, 1); 
            Color color = Color.Lerp(Color.White, Color.Red, t);

            _damageNumbers.Add(new DamageNumber(position, damage.ToString(), color, 1.2f));
        }

        /// <summary>Adds a label, pushing up the older ones it would overlap.</summary>
        public void Add(Vector2 position, string text, Color color)
        {
            MakeRoom(position.Y);
            _damageNumbers.Add(new DamageNumber(position, text, color, 1.2f) { IsLabel = true });
        }

        /// <summary>
        /// Adds a label about items that the player got. While there is still one about the same item, that one counts
        /// them too and starts again, but stays above the newer labels.
        /// </summary>
        public void AddItem(Vector2 position, string name, int quantity, Color color)
        {
            var previous = _damageNumbers.FirstOrDefault(dn => dn.ItemName == name);
            if (previous != null)
            {
                quantity += previous.Quantity;
                _damageNumbers.Remove(previous);

                foreach (var label in Labels.Where(dn => dn.Position.Y > previous.Position.Y))
                    position.Y = MathHelper.Min(position.Y, label.Position.Y - LabelSpacing);
            }

            Add(position, $"{name} ({quantity})", color);
            _damageNumbers[^1].ItemName = name;
            _damageNumbers[^1].Quantity = quantity;
        }

        /// <summary>Pushes up the labels that one at this height would overlap.</summary>
        private void MakeRoom(float top)
        {
            // From the lowest to the highest, as each one pushed can reach the next
            foreach (var label in Labels.OrderByDescending(dn => dn.Position.Y))
            {
                if (label.Position.Y >= top + LabelSpacing - 0.01f) continue; // Below the new one, give or take the rounding
                if (label.Position.Y <= top - LabelSpacing) break; // There is already room

                top -= LabelSpacing;
                label.Position = new Vector2(label.Position.X, top);
            }
        }

        public void Update(GameTime gameTime)
        {
            for (int i = _damageNumbers.Count - 1; i >= 0; i--)
            {
                var dn = _damageNumbers[i];
                dn.Update(gameTime);
                if (dn.LifeTime <= 0)
                {
                    _damageNumbers.RemoveAt(i);
                }
            }
        }

        public void Draw(SpriteBatch spriteBatch, SpriteFont font)
        {
            foreach (var dn in _damageNumbers)
            {
                // Measure string to center it horizontally
                Vector2 size = font.MeasureString(dn.Text);
                Vector2 centeredPos = dn.Position - new Vector2(size.X / 2f, 0);

                // Draw with a slight shadow for better visibility
                spriteBatch.DrawString(font, dn.Text, centeredPos + new Vector2(1, 1), Color.Black * dn.Alpha);
                spriteBatch.DrawString(font, dn.Text, centeredPos, dn.Color * dn.Alpha);
            }
        }
    }
}
