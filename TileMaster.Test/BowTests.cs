using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using Xunit;

namespace TileMaster.Test
{
    public class BowTests
    {
        private readonly Map.Map _map = TestHelper.CreateTestMap();

        private static Item Get(Items item) => Global.ReferenceItems.Single(i => i.Id == (int)item);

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

        [Fact]
        public void FireArrow_DealsMoreDamageThanTheWoodenOne()
        {
            Assert.True(Get(Items.FireArrow).WeaponDamage > Get(Items.WoodenArrow).WeaponDamage);
        }

        [Fact]
        public void VoidArrow_Deals25PercentMoreThanTheFireArrow_WithTheBow()
        {
            int bow = Get(Items.WoodenBow).WeaponDamage;
            Assert.Equal(1.25 * (bow + Get(Items.FireArrow).WeaponDamage), bow + Get(Items.VoidArrow).WeaponDamage);
        }

        [Fact]
        public void VoidBow_DealsDoubleTheDamageOfTheWoodenOne_AndHasTheEffectOfTheVoidArrow()
        {
            var bow = Get(Items.VoidBow);
            var arrow = Get(Items.VoidArrow);
            Assert.Equal(2 * Get(Items.WoodenBow).WeaponDamage, bow.WeaponDamage);
            Assert.Equal((arrow.HitDebuff.Type, arrow.HitDebuff.Seconds, arrow.HitDebuff.Chance), (bow.HitDebuff.Type, bow.HitDebuff.Seconds, bow.HitDebuff.Chance));
            Assert.Equal((arrow.Trail.Width, arrow.Trail.Seconds, arrow.Trail.Spacing), (bow.Trail.Width, bow.Trail.Seconds, bow.Trail.Spacing));
            Assert.Equal(arrow.Trail.Colors, bow.Trail.Colors);
        }

        [Theory]
        [InlineData(Items.WoodenArrow)]
        [InlineData(Items.FireArrow)]
        [InlineData(Items.VoidArrow)]
        public void VoidBow_GivesItsTrailToAnyArrow_ButNotMoreDamage(Items arrow)
        {
            var projectiles = new ProjectileManager(_map, new Player(), new List<Mob>());
            projectiles.Shoot(Get(Items.VoidBow), Get(arrow), new Vector2(500, 0));
            projectiles.Shoot(Get(Items.WoodenBow), Get(arrow), new Vector2(500, 0));

            var (fromVoid, fromWood) = (projectiles.Projectiles[0], projectiles.Projectiles[1]);
            Assert.Same(Get(Items.VoidBow).Trail, fromVoid.Trail);
            Assert.Same(Get(arrow).Trail, fromWood.Trail);
            Assert.Equal(Get(Items.VoidBow).WeaponDamage + Get(arrow).WeaponDamage, fromVoid.Damage);
        }

        [Theory]
        [InlineData(Items.WoodenArrow)]
        [InlineData(Items.FireArrow)]
        [InlineData(Items.VoidArrow)]
        public void Bow_UsesArrows(Items arrow)
        {
            var bow = Get(Items.WoodenBow);
            var player = new Player();
            player.ActionBar[0] = new InventoryItem(Get(Items.Pebble), 5);
            Assert.False(player.HasAmmo(bow.RequiredAmmoType, out _));

            player.ActionBar[1] = new InventoryItem(Get(arrow), 1);
            Assert.True(player.HasAmmo(bow.RequiredAmmoType, out var ammo));
            Assert.Equal((int)arrow, ammo.Item.Id);

            player.ConsumeAmmo(bow.RequiredAmmoType);
            Assert.False(player.HasAmmo(bow.RequiredAmmoType, out _));
            Assert.Equal(5, player.ActionBar[0].Quantity);
        }

        [Fact]
        public void Slingshot_DoesNotUseArrows()
        {
            var player = new Player();
            player.ActionBar[0] = new InventoryItem(Get(Items.WoodenArrow), 5);
            Assert.False(player.HasAmmo(Get(Items.Slingshot).RequiredAmmoType, out _));
        }

        [Fact]
        public void Arrow_FliesUpNextToAWall()
        {
            const int Wall = 11;
            for (int y = 0; y < _map.TilesHigh; y++) _map.GetTileAt(Wall, y).IsOccupied = true;
            var arrow = Get(Items.WoodenArrow).Clone();
            arrow.Texture = FakeTexture(16, 5);
            // From the center of a player that touches the wall
            var projectile = new Projectile(arrow, new Vector2(Wall * Global.TileSize - 9, 300), new Vector2(0, -1200), 1600, 0, 0);

            for (int i = 0; i < 5; i++) projectile.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0)), _map);

            Assert.True(projectile.IsActive);
        }


        private Projectile Shoot(Items ammo, Vector2 position, Vector2 velocity, float seconds = 0.5f)
        {
            var item = Get(ammo).Clone();
            item.Texture = FakeTexture(ammo == Items.Pebble ? 6 : 16, ammo == Items.Pebble ? 6 : 5);
            item.AffectedByGravity = false;
            var projectile = new Projectile(item, position, velocity, 1600, 0, 0);
            Wait(projectile, seconds);
            return projectile;
        }

        private void Wait(Projectile projectile, float seconds)
        {
            for (int i = 0; i < seconds * 60; i++) projectile.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0)), _map);
        }

        [Theory]
        [InlineData(1, 0)]
        [InlineData(-1, 0)]
        [InlineData(0, 1)]
        [InlineData(0, -1)]
        public void Arrow_SticksToTheSideItHits(int directionX, int directionY)
        {
            // From the tile (20, 20) to a block 4 tiles away
            var block = _map.GetTileAt(20 + 4 * directionX, 20 + 4 * directionY);
            block.IsOccupied = true;
            var arrow = Shoot(Items.WoodenArrow, new Vector2(325, 325), new Vector2(directionX, directionY) * 1200);

            var bounds = new Rectangle(block.X * Global.TileSize, block.Y * Global.TileSize, Global.TileSize, Global.TileSize);
            Assert.True(arrow.IsStuck && arrow.IsActive);
            Assert.False(arrow.GetRectangle().Intersects(bounds));
            bounds.Inflate(1, 1);
            Assert.True(arrow.GetRectangle().Intersects(bounds), $"{arrow.GetRectangle()} doesn't touch {bounds}");
            Assert.Equal(MathF.Atan2(directionY, directionX), arrow.Rotation, 0.001f);
        }

        [Theory]
        [InlineData(0, 1)]  // / filled below, hit from the left: stops halfway
        [InlineData(3, 1)]  // \ filled above
        [InlineData(1, -1)] // \ filled below, hit from the right
        [InlineData(2, -1)] // / filled above
        public void Arrow_SticksToTheSurfaceOfSlopes(int rotation, int direction)
        {
            var slope = _map.GetTileAt(20, 20);
            slope.IsOccupied = true;
            slope.IsSlope = true;
            slope.SlopeRotation = rotation;
            var arrow = Shoot(Items.WoodenArrow, new Vector2(325 - 60 * direction, 325), new Vector2(1200 * direction, 0));

            Assert.True(arrow.IsStuck);
            // Inside the tile, in its open half
            int left = arrow.GetRectangle().Left - 320, right = arrow.GetRectangle().Right - 320;
            Assert.True(direction > 0 ? right is > 2 and < 14 : left is > 2 and < 14, $"{left} to {right}");
        }

        [Fact]
        public void StuckArrow_DisappearsAfterAWhile()
        {
            _map.GetTileAt(24, 20).IsOccupied = true;
            var arrow = Shoot(Items.WoodenArrow, new Vector2(325, 325), new Vector2(1200, 0));

            Wait(arrow, Projectile.StuckTime - 2);
            Assert.True(arrow.IsActive);
            Wait(arrow, 3);
            Assert.False(arrow.IsActive);
            Assert.False(arrow.CanBeCollected(PlayerAt(22), _map));
        }

        private class TestPlayer : Player
        {
            protected override bool HasHitbox => true;
        }

        private static Player PlayerAt(int column)
        {
            var player = new TestPlayer();
            player.SetPosition(new Vector2(column, 19) * Global.TileSize);
            return player;
        }

        [Fact]
        public void StuckArrow_IsCollectedByAPlayerNearIt_WithRoom()
        {
            _map.GetTileAt(24, 20).IsOccupied = true;
            var arrow = Shoot(Items.WoodenArrow, new Vector2(325, 325), new Vector2(1200, 0));
            Assert.True(arrow.IsStuck);

            Assert.False(arrow.CanBeCollected(PlayerAt(18), _map));
            var player = PlayerAt(21);
            Assert.True(arrow.CanBeCollected(player, _map));

            for (int i = 0; i < Player.ActionBarSlots; i++) player.ActionBar[i] = new InventoryItem(Get(Items.Stone), Get(Items.Stone).StackSize);
            for (int i = 0; i < Player.InventorySlots; i++) player.Inventory[i] = new InventoryItem(Get(Items.Stone), Get(Items.Stone).StackSize);
            Assert.False(arrow.CanBeCollected(player, _map));
        }

        [Fact]
        public void StuckArrow_ComesBackWhenItsBlockIsRemoved_ButNotWhenItIsUnloaded()
        {
            var block = _map.GetTileAt(24, 20);
            block.IsOccupied = true;
            var arrow = Shoot(Items.WoodenArrow, new Vector2(325, 325), new Vector2(1200, 0));
            var player = PlayerAt(5);

            var chunk = _map.Chunks[block.ChunkId - 1];
            _map.Chunks[block.ChunkId - 1] = null!;
            Assert.False(arrow.CanBeCollected(player, _map));
            _map.Chunks[block.ChunkId - 1] = chunk;

            block.IsOccupied = false;
            Assert.True(arrow.CanBeCollected(player, _map));
        }

        [Fact]
        public void FlyingArrow_IsNotCollected()
        {
            var arrow = Shoot(Items.WoodenArrow, new Vector2(325, 325), new Vector2(60, 0), 0.1f);
            Assert.False(arrow.CanBeCollected(PlayerAt(20), _map));
        }

        [Fact]
        public void Pebble_DoesNotStick()
        {
            _map.GetTileAt(24, 20).IsOccupied = true;
            var pebble = Shoot(Items.Pebble, new Vector2(325, 325), new Vector2(1200, 0));
            Assert.False(pebble.IsActive || pebble.IsStuck);
        }

        [Fact]
        public void FireArrow_LightsItsSurroundings_InFlightAndWhileStuck()
        {
            _map.GetTileAt(24, 20).IsOccupied = true;

            var flying = Shoot(Items.FireArrow, new Vector2(325, 325), new Vector2(60, 0), 0.1f);
            Assert.False(flying.IsStuck);
            Assert.Equal((20, 20), (flying.GetLight()!.Value.X, flying.GetLight()!.Value.Y));

            // In the open tile next to the block, or it would also light the other side of a wall
            var stuck = Shoot(Items.FireArrow, new Vector2(325, 325), new Vector2(1200, 0));
            Assert.True(stuck.IsStuck);
            Assert.Equal((23, 20), (stuck.GetLight()!.Value.X, stuck.GetLight()!.Value.Y));

            var all = new Rectangle(0, 0, _map.TilesWide, _map.TilesHigh);
            _map.tileShadeMgr.ComputeLighting(all, Layer.Caverns, 0, Color.Black, new[] { stuck.GetLight()!.Value });
            Assert.True(_map.GetTileAt(22, 20).GetLight().R > 100);

            Wait(stuck, Projectile.StuckTime + 1);
            Assert.Null(stuck.GetLight());
            Assert.Null(Shoot(Items.WoodenArrow, new Vector2(325, 325), new Vector2(1200, 0)).GetLight());
        }
        [Theory]
        [InlineData(Items.WoodenBow, 1, Items.Wood, 10)]
        [InlineData(Items.WoodenArrow, 5, Items.Wood, 1, Items.Stone, 1)]
        [InlineData(Items.FireArrow, 5, Items.WoodenArrow, 5, Items.Gel, 1)]
        [InlineData(Items.VoidArrow, 5, Items.VoidWood, 1, Items.Stone, 1)]
        [InlineData(Items.VoidBow, 1, Items.VoidWood, 10)]
        public void BowAndArrows_AreCraftedAtTheCraftingTable(Items output, int quantity, params object[] ingredients)
        {
            var crafting = new CraftingManager();
            var recipe = crafting.Recipes.Single(r => r.OutputItemId == (int)output);
            var player = new Player();
            for (int i = 0; i < ingredients.Length; i += 2) player.AddItem(Get((Items)ingredients[i]), (int)ingredients[i + 1]);

            Assert.Equal("Crafting Table", recipe.RequiredStation);
            Assert.True(crafting.Craft(player, recipe));
            var made = Assert.Single(player.ActionBar.Values, i => i?.Item != null);
            Assert.Equal(((int)output, quantity), (made.Item.Id, made.Quantity));
        }
    }
}
