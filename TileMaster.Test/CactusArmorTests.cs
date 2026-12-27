using Microsoft.Xna.Framework;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class CactusArmorTests
    {
        private static readonly Rectangle Everywhere = new Rectangle(-100000, -100000, 200000, 200000);
        private static readonly Items[] Pieces = { Items.CactusHelmet, Items.CactusChestplate, Items.CactusLeggings, Items.CactusBoots };

        private readonly Map.Map _map = TestHelper.CreateTestMap();
        private readonly StillPlayer _player = new StillPlayer();

        /// <summary>Player with a hitbox but no sprite.</summary>
        private class StillPlayer : Player
        {
            protected override bool HasHitbox => true;
            public StillPlayer() => SetPosition(new Vector2(200, 200));
        }

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        // The first equipment slots are the head, the chest, the legs and the feet
        private void Wear(int pieces)
        {
            for (int slot = 0; slot < pieces; slot++) _player.Equipment[slot] = new InventoryItem(Get(Pieces[slot]), 1);
        }

        private Mob Touch(MobManager mobs, int health = 5, int defense = 0, MobType type = MobType.Enemy) => mobs.Spawn(new ReferenceMob
        {
            Name = "Test", Movement = "Walk", HitboxWidth = 16, HitboxHeight = 16, Health = health, Defense = defense, AttackPower = 14, MobType = type
        }, _player.GetPosition());

        private static void Update(MobManager mobs) => mobs.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60f)), Everywhere, Everywhere);

        [Fact]
        public void Pieces_AreMadeLikeTheWoodenOnes_ButOfCactus()
        {
            var recipes = new CraftingManager().Recipes;
            var wooden = new[] { Items.WoodenHelmet, Items.WoodenChestplate, Items.WoodenLeggings };
            foreach (var (cactus, wood) in Pieces.Zip(wooden))
            {
                Assert.Equal((Get(wood).EquipmentType, Get(wood).Defense, Get(wood).StackSize), (Get(cactus).EquipmentType, Get(cactus).Defense, Get(cactus).StackSize));

                var recipe = Assert.Single(recipes, r => r.OutputItemId == (int)cactus);
                var original = Assert.Single(recipes, r => r.OutputItemId == (int)wood);
                Assert.Equal(original.RequiredStation, recipe.RequiredStation);
                var ingredient = Assert.Single(recipe.Ingredients);
                Assert.Equal((int)Items.Cactus, ingredient.ItemId);
                Assert.Equal(Assert.Single(original.Ingredients).Quantity, ingredient.Quantity);
            }
        }

        [Fact]
        public void Boots_AreMadeOfCactus()
        {
            var recipe = Assert.Single(new CraftingManager().Recipes, r => r.OutputItemId == (int)Items.CactusBoots);
            Assert.Equal("Crafting Table", recipe.RequiredStation);
            Assert.Equal(((int)Items.Cactus, 4), (Assert.Single(recipe.Ingredients).ItemId, recipe.Ingredients[0].Quantity));
        }

        [Theory]
        [InlineData(0, 0, 0)]
        [InlineData(2, 2, 0)] // not the whole set
        [InlineData(3, 3, 0)] // without the boots
        [InlineData(4, 6, 1)]
        public void WholeSet_AddsDefense_AndHurtsAttackers(int pieces, int defense, int returned)
        {
            Wear(pieces);
            var mobs = new MobManager(_map, _player, null);
            var mob = Touch(mobs);

            // The player can't be hurt again so soon, so neither can the mob
            for (int i = 0; i < 3; i++) Update(mobs);

            Assert.Equal(defense, _player.Defense);
            Assert.Equal(14 - defense, _player.MaxHealth - _player.Health);
            Assert.Equal(returned, mob.MaxHealth - mob.Health);
        }

        [Fact]
        public void Attackers_AreHurtInSpiteOfTheirDefense()
        {
            Wear(Pieces.Length);
            var mobs = new MobManager(_map, _player, null);
            var mob = Touch(mobs, defense: 6);
            Update(mobs);
            Assert.Equal(1, mob.MaxHealth - mob.Health);
        }

        [Fact]
        public void Critters_AreNotHurt()
        {
            Wear(Pieces.Length);
            var mobs = new MobManager(_map, _player, null);
            var mob = Touch(mobs, type: MobType.Critter);
            Update(mobs);
            Assert.Equal(mob.MaxHealth, mob.Health);
        }

        [Fact]
        public void Attacker_CanBeDefeated()
        {
            Wear(Pieces.Length);
            var mobs = new MobManager(_map, _player, null);
            Touch(mobs, health: 1);
            Update(mobs);
            Update(mobs);
            Assert.Empty(mobs.Mobs);
        }
    }
}
