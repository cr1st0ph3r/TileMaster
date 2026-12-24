using Microsoft.Xna.Framework;
using TileMaster.Manager;
using Xunit;

namespace TileMaster.Test
{
    public class DamageNumberTests
    {
        private readonly DamageNumberManager _manager = new DamageNumberManager();

        private void Add(string text, float y = 100f) => _manager.Add(new Vector2(50f, y), text, Color.White);

        private float GetY(string text) => _manager.Labels.Single(l => l.Text == text).Position.Y;

        private void Update(double seconds) =>
            _manager.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(seconds)));

        [Fact]
        public void LabelsAddedTogether_AreStacked_NewestAtTheBottom()
        {
            Add("Gel");
            Add("Torch");
            Add("Wood");

            Assert.Equal(100f, GetY("Wood"));
            Assert.Equal(100f - DamageNumberManager.LabelSpacing, GetY("Torch"));
            Assert.Equal(100f - 2 * DamageNumberManager.LabelSpacing, GetY("Gel"));
        }

        [Fact]
        public void LabelsAddedInDifferentFrames_NeverOverlap()
        {
            for (int i = 0; i < 6; i++)
            {
                // The player moves up and down between pickups
                Add(i.ToString(), 100f + (i % 3) * 7f);
                Update(0.1);

                var heights = _manager.Labels.Select(l => l.Position.Y).OrderBy(y => y).ToList();
                for (int j = 1; j < heights.Count; j++)
                    Assert.True(heights[j] - heights[j - 1] >= DamageNumberManager.LabelSpacing - 0.01f);
            }
        }

        [Fact]
        public void LabelsWithRoom_AreNotMoved()
        {
            Add("Above", 100f - DamageNumberManager.LabelSpacing);
            Add("Below", 100f + DamageNumberManager.LabelSpacing);
            Add("New");

            Assert.Equal(100f - DamageNumberManager.LabelSpacing, GetY("Above"));
            Assert.Equal(100f + DamageNumberManager.LabelSpacing, GetY("Below"));
        }
    }
}
