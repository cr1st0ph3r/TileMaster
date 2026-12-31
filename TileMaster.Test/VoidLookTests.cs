using Microsoft.Xna.Framework;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using Xunit;

namespace TileMaster.Test
{
    public class VoidLookTests
    {
        private const float Frame = 1f / 60;

        private readonly VoidLook _look = new VoidLook(new Random(1));

        public VoidLookTests() => TestHelper.Initialize();

        private void Run(float seconds, bool isWorn, Vector2 position = default)
        {
            for (int i = 0; i < seconds * 60; i++) _look.Update(Frame, isWorn, position, 20, 44);
        }

        [Fact]
        public void OnlyTheWholeVoidArmor_ChangesThePlayer()
        {
            var player = new Player();
            void Wear(params Items[] items)
            {
                for (int i = 0; i < items.Length; i++) player.Equipment[i] = new InventoryItem(Global.ReferenceItems[(int)items[i]], 1);
            }

            Wear(Items.IronHelmet, Items.IronChestplate, Items.IronLeggings, Items.IronBoots, Items.IronGloves);
            Assert.False(player.HasVoidLook);
            Wear(Items.VoidHelmet, Items.VoidChestplate, Items.VoidLeggings, Items.VoidBoots);
            Assert.False(player.HasVoidLook);
            Wear(Items.VoidHelmet, Items.VoidChestplate, Items.VoidLeggings, Items.VoidBoots, Items.VoidGloves);
            Assert.True(player.HasVoidLook);
            Assert.Equal(VoidLook.Glow, Assert.Single(player.GetLights()).Item);
            player.Equipment[0] = null;
            Assert.False(player.HasVoidLook);
            Assert.Empty(player.GetLights());
        }

        [Fact]
        public void WithoutTheSet_NothingIsSeen()
        {
            Run(2, false);
            Assert.Equal((0f, 0f, 0), (_look.Strength, _look.EdgeOpacity, _look.Wisps.Count));
        }

        [Fact]
        public void CompletingTheSet_LeavesABurst_AndThenAFewWisps()
        {
            _look.Update(Frame, true, Vector2.Zero, 20, 44);
            Assert.Equal(VoidLook.BurstWisps, _look.Wisps.Count);
            Assert.InRange(_look.Strength, 0.01f, 0.1f);

            Run(5, true);
            Assert.Equal(1f, _look.Strength);
            Assert.InRange(_look.Wisps.Count, 6, 24);
        }

        [Fact]
        public void Edge_Pulses()
        {
            Run(1, true);
            var seen = new List<float>();
            for (int i = 0; i < 60 * 3; i++)
            {
                Run(Frame, true);
                seen.Add(_look.EdgeOpacity);
            }
            Assert.True(seen.Min() > 0.3f && seen.Max() < 0.85f && seen.Max() - seen.Min() > 0.4f);
        }

        [Fact]
        public void TakingAPieceOff_FadesItOut()
        {
            Run(2, true);
            Run(0.2f, false);
            Assert.InRange(_look.Strength, 0.1f, 0.9f);
            Run(2, false);
            Assert.Equal((0f, 0), (_look.Strength, _look.Wisps.Count));
        }

        [Fact]
        public void Wisps_Rise_AndStayBehindThePlayer()
        {
            _look.Update(Frame, true, Vector2.Zero, 20, 44);
            var before = _look.Wisps[0];
            _look.Update(Frame, true, new Vector2(500, 0), 20, 44);
            var after = _look.Wisps[0];
            Assert.True(after.Position.Y < before.Position.Y);
            Assert.InRange(after.Position.X, before.Position.X - 1, before.Position.X + 1);
        }
    }
}
