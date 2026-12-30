using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class MagicTests
    {
        private static readonly GameTime Frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0));

        private readonly Map.Map _map = TestHelper.CreateTestMap();
        private readonly StillPlayer _player = new StillPlayer();
        private readonly List<Mob> _mobs = new();
        private readonly ProjectileManager _projectiles;
        private readonly PlayerActions _actions;
        private readonly List<string> _messages = new();

        /// <summary>Player with a hitbox but no sprite, that stands on the floor at row 20.</summary>
        private class StillPlayer : Player
        {
            protected override bool HasHitbox => true;
            public StillPlayer()
            {
                // Without textures, but updating the player needs the animations
                var animations = new[] { "Idle", "Walk", "Jump", "Fall" }.ToDictionary(name => name, _ => new Animation(null, 1));
                typeof(Player).GetField("_animations", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(this, animations);
                _animationManager = new AnimationManager(animations["Idle"]);
            }
        }

        public MagicTests()
        {
            _projectiles = new ProjectileManager(_map, _player, _mobs);
            _actions = new PlayerActions(_map, _player, _projectiles, new BombManager(_map, _player, _mobs));
            _map.Notified += (message, _, _) => _messages.Add(message);
            _player.Teleport(new Vector2(200, 200));
        }

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        private Mob AddMob(Mobs type = Mobs.Zombie, int level = 20)
        {
            var mob = new Mob();
            mob.Load(null, new Vector2(300, 200), DataLoader.LoadMobs(Global.ReferenceItems)[(int)type], level);
            _mobs.Add(mob);
            return mob;
        }

        private void Use(Items item, bool isClick = true)
        {
            _player.ActionBar[0] = new InventoryItem(Get(item), 1);
            _player.UseCooldown = 0;
            _actions.UseItem(new MapCursor(_map, _mobs.FirstOrDefault()?.GetRectangle().Center.ToVector2() ?? new Vector2(400, 220)), 0, false, isClick);
        }

        /// <summary>Empties the mana but for a rest.</summary>
        private void SpendMana(int left = 0) => Assert.True(_player.TrySpendMana(_player.Mana - left));

        [Theory]
        [InlineData(Items.ArcaneTome)]
        [InlineData(Items.FireTome)]
        [InlineData(Items.IceTome)]
        public void Tome_CastsItsSpellAtTheCursor_ForMana_AndIsKept(Items tome)
        {
            var mob = AddMob();

            Use(tome, isClick: false); // also while the button is held

            var bolt = Assert.Single(_projectiles.Projectiles);
            Assert.Equal((Get(tome), Get(tome).WeaponDamage, CombatStyle.Magic), (bolt.AmmunitionItem, bolt.Damage, bolt.Style));
            Assert.NotNull(bolt.GetLight());
            Assert.NotNull(Get(tome).Trail);
            Assert.Equal(Player.BaseMana - Get(tome).ManaCost, _player.Mana);
            Assert.Equal(1, _player.ActionBar[0].Quantity);
            Assert.Equal(Get(tome).UseTime, _player.UseCooldown);

            for (int i = 0; i < 60; i++) _projectiles.Update(Frame);
            Assert.Empty(_projectiles.Projectiles);
            Assert.True(mob.Health < mob.MaxHealth);
        }

        [Fact]
        public void Tome_WithoutEnoughMana_CastsNothing_AndSaysSo()
        {
            int cost = Get(Items.ArcaneTome).ManaCost;
            SpendMana(cost - 1);
            Use(Items.ArcaneTome);
            Assert.Empty(_projectiles.Projectiles);
            Assert.Equal(cost - 1, _player.Mana);
            Assert.Equal("Not enough mana!", Assert.Single(_messages));
        }

        [Fact]
        public void Tome_GivesNoLightInTheHand()
        {
            _player.HeldItem = Get(Items.FireTome);
            Assert.Empty(_player.GetLights());
        }

        [Fact]
        public void Mana_ComesBackWithTime_UpToTheMaximum()
        {
            SpendMana();
            for (int i = 0; i < 5 * 60; i++) _player.Update(Frame, _map, new KeyboardState());
            Assert.InRange(_player.Mana, 5 * Player.ManaRegenerationRate - 1, 5 * Player.ManaRegenerationRate + 1);

            for (int i = 0; i < 60 * 60; i++) _player.Update(Frame, _map, new KeyboardState());
            Assert.Equal(_player.MaxMana, _player.Mana);
        }

        [Fact]
        public void Respawn_GivesAllTheManaBack()
        {
            SpendMana();
            _player.Respawn(Vector2.Zero);
            Assert.Equal(_player.MaxMana, _player.Mana);
        }

        [Fact]
        public void ManaPotion_GivesMana_AndIsKeptWhenItIsFull()
        {
            Use(Items.ManaPotion);
            Assert.NotNull(_player.ActionBar[0]);
            Assert.Equal("Your mana is already full.", Assert.Single(_messages));

            SpendMana(20);
            Use(Items.ManaPotion);
            Assert.Null(_player.ActionBar[0]);
            Assert.Equal(20 + Get(Items.ManaPotion).Potion.Mana, _player.Mana);
            Use(Items.ManaPotion); // no cooldown, and never above the maximum
            Assert.Equal(_player.MaxMana, _player.Mana);
        }

        [Fact]
        public void Ice_SlowsMobsDown_WhileItLasts()
        {
            float Walk(bool frozen)
            {
                var map = TestHelper.CreateTestMap(8, 2);
                for (int x = 0; x < map.TilesWide; x++) map.SetTile(map.GetTileAt(x, 20), (int)TileType.Stone);
                var target = new StillPlayer();
                target.Teleport(new Vector2(3000, 278));
                var mob = new Mob { Target = target };
                mob.Load(null, new Vector2(100, 272), DataLoader.LoadMobs(Global.ReferenceItems)[(int)Mobs.Zombie]);
                float speed = mob.MoveSpeed;
                if (frozen) mob.AddEffect(StatusEffect.Frozen, 10);
                for (int i = 0; i < 3 * 60; i++) mob.Update(Frame, map);
                Assert.Equal(speed, mob.MoveSpeed);
                return mob.GetPosition().X - 100;
            }

            Assert.InRange(Walk(true) / Walk(false), 0.45f, 0.55f);
        }

        [Fact]
        public void IceTome_FreezesWhatItHits()
        {
            var mob = AddMob();
            Use(Items.IceTome);
            for (int i = 0; i < 60; i++) _projectiles.Update(Frame);
            Assert.Equal(StatusEffect.Frozen, Assert.Single(mob.Effects).Key);
        }

        [Theory]
        [InlineData("\"ManaCost\": 5")]
        [InlineData("\"ManaCost\": 5, \"IsTool\": true, \"IsWeapon\": true, \"ToolAction\": 2")]
        [InlineData("\"IsTool\": true, \"IsWeapon\": true, \"ToolAction\": 6")]
        [InlineData("\"ManaCost\": -5, \"IsTool\": true, \"IsWeapon\": true, \"ToolAction\": 6")]
        public void SpellsThatDontWork_AreReported(string properties)
        {
            Assert.Throws<InvalidDataException>(() => DataLoader.ParseItems($"[{{ \"Id\": 0, \"Name\": \"Test\", {properties} }}]"));
        }

        [Theory]
        [InlineData(Items.ArcaneTome, Items.Paleroot, 2)]
        [InlineData(Items.FireTome, Items.Coal, 5)]
        [InlineData(Items.IceTome, Items.Ice, 10)]
        public void Tomes_AreMadeAtTheCraftingTable(Items tome, Items special, int amount)
        {
            var crafting = new CraftingManager();
            _player.AddItem(Get(Items.PalmWood), 10);
            _player.AddItem(Get(Items.Gel), 5);
            _player.AddItem(Get(special), amount);
            Assert.True(crafting.Craft(_player, Assert.Single(crafting.GetAvailableRecipes(_player, "Crafting Table"), r => r.OutputItemId == (int)tome)));
            Assert.Equal(Get(tome).Name, Assert.Single(_player.OwnedItems).Name);
        }
    }
}
