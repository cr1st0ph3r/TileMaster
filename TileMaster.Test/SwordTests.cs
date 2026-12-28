using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using Xunit;

namespace TileMaster.Test
{
    public class SwordTests
    {
        private const float Dt = 1f / 60f;
        private static readonly Vector2 PlayerPosition = new Vector2(300, 200);

        private readonly Map.Map _map = TestHelper.CreateTestMap();
        private readonly Item _sword;
        private readonly TestPlayer _player = new TestPlayer();

        public SwordTests()
        {
            _sword = Global.ReferenceItems[(int)Items.SteelSword].Clone();
            _sword.Texture = FakeTexture(24, 24);
            // Whatever the real one does, a zombie takes three hits
            _sword.WeaponDamage = 10;
        }

        // Only the size matters, so skip the constructor that requires a graphics device
        private static Texture2D FakeTexture(int width, int height)
        {
            var texture = (Texture2D)RuntimeHelpers.GetUninitializedObject(typeof(Texture2D));
            GC.SuppressFinalize(texture);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(Texture2D).GetField("width", flags)!.SetValue(texture, width);
            typeof(Texture2D).GetField("height", flags)!.SetValue(texture, height);
            return texture;
        }

        private class TestPlayer : Player
        {
            protected override bool HasHitbox => true;
            public ToolSwing CurrentSwing => (ToolSwing)typeof(Player)
                .GetField("_swing", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(this)!;
            public TestPlayer() => SetPosition(PlayerPosition);
        }

        /// <summary>A zombie whose closest side is at a distance from the player's hitbox. Negative is to the left.</summary>
        private static Mob ZombieAt(float distance)
        {
            var reference = DataLoader.LoadMobs(DataLoader.LoadItems(null))[(int)Mobs.Zombie];
            var mob = new Mob();
            float x = distance < 0 ? PlayerPosition.X + distance - reference.HitboxWidth : PlayerPosition.X + 18 + distance;
            mob.Load(null, new Vector2(x, PlayerPosition.Y), reference);
            return mob;
        }

        private void SwingOnce(Item item, bool left, float dt, params Mob[] mobs)
        {
            _player.Swing(item, _player.GetPosition() + new Vector2(left ? -100 : 100, 0));
            for (int i = 0; i < 100 && _player.CurrentSwing.IsActive; i++)
            {
                _player.CurrentSwing.Update(dt);
                _player.HitMobs(mobs, _map);
            }
            Assert.False(_player.CurrentSwing.IsActive);
        }

        [Theory]
        [InlineData(false, Dt)]
        [InlineData(true, Dt)]
        [InlineData(false, 0.04f)] // the longest frame allowed
        public void Swing_HitsEachMobInFrontOnce(bool left, float dt)
        {
            int side = left ? -1 : 1;
            var near = ZombieAt(5 * side);
            var alsoNear = ZombieAt(12 * side);
            var behind = ZombieAt(-15 * side);
            var far = ZombieAt(60 * side);

            SwingOnce(_sword, left, dt, near, alsoNear, behind, far);

            Assert.Equal(near.MaxHealth - _sword.WeaponDamage, near.Health);
            Assert.Equal(alsoNear.MaxHealth - _sword.WeaponDamage, alsoNear.Health);
            Assert.Equal(behind.MaxHealth, behind.Health);
            Assert.Equal(far.MaxHealth, far.Health);
            Assert.Equal(side, Math.Sign(near.velocity.X));
        }

        [Fact]
        public void IronSword_PushesFurtherThanOthers_AndSteelFurtherStill()
        {
            float Push(Items item)
            {
                var sword = Global.ReferenceItems[(int)item].Clone();
                sword.Texture = FakeTexture(24, 24);
                var zombie = ZombieAt(5);
                SwingOnce(sword, false, Dt, zombie);
                return zombie.velocity.X;
            }

            float bronze = Push(Items.BronzeSword), iron = Push(Items.IronSword), steel = Push(Items.SteelSword);
            Assert.True(0 < bronze && bronze < iron && iron < steel, $"{bronze}, {iron}, {steel}");
        }

        [Fact]
        public void EverySwing_HitsAgain()
        {
            var zombie = ZombieAt(5);
            for (int i = 0; i < 3; i++) SwingOnce(_sword, false, Dt, zombie);
            Assert.Equal(0, zombie.Health);
        }

        [Fact]
        public void Walls_StopTheSword()
        {
            int wall = (int)(PlayerPosition.X + 18) / Global.TileSize + 1;
            for (int y = 0; y < _map.TilesHigh; y++) _map.GetTileAt(wall, y).IsOccupied = true;
            var zombie = ZombieAt((wall + 1) * Global.TileSize - PlayerPosition.X - 18);

            // In reach without the wall
            SwingOnce(_sword, false, Dt, zombie);
            Assert.Equal(zombie.MaxHealth, zombie.Health);
            for (int y = 0; y < _map.TilesHigh; y++) _map.GetTileAt(wall, y).IsOccupied = false;
            SwingOnce(_sword, false, Dt, zombie);
            Assert.True(zombie.Health < zombie.MaxHealth);
        }

        [Fact]
        public void Pickaxe_DoesNotHurt()
        {
            var pickaxe = Global.ReferenceItems[(int)Items.Pickaxe].Clone();
            pickaxe.Texture = FakeTexture(16, 16);
            var zombie = ZombieAt(0);
            SwingOnce(pickaxe, false, Dt, zombie);
            Assert.Equal(zombie.MaxHealth, zombie.Health);
        }

        [Fact]
        public void SteelSword_IsCraftedAtTheAnvil_ForTwiceTheIron()
        {
            var crafting = new CraftingManager();
            var recipe = crafting.Recipes.Single(r => r.OutputItemId == (int)Items.SteelSword);
            Assert.Equal("Anvil", recipe.RequiredStation);
            var iron = crafting.Recipes.Single(r => r.OutputItemId == (int)Items.IronSword);
            int Ingots(Model.Recipe r) => r.Ingredients.Single(i => i.ItemId == (int)Items.IronIngot).Quantity;
            Assert.Equal(2 * Ingots(iron), Ingots(recipe));
            _player.ActionBar[0] = new InventoryItem(Global.ReferenceItems[(int)Items.IronIngot], 12);
            _player.ActionBar[1] = new InventoryItem(Global.ReferenceItems[(int)Items.Wood], 1);

            Assert.True(crafting.Craft(_player, recipe));
            Assert.Contains(_player.ActionBar.Values, i => i?.Item?.Name == "Steel Sword");
        }
    }
}