using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.UI;
using Xunit;

namespace TileMaster.Test
{
    public class PlayerStatsTests
    {
        private readonly Player _player = new Player();

        public PlayerStatsTests() => TestHelper.Initialize();

        // The first equipment slots are the head, the chest, the legs and the feet
        private void Wear(params Items[] items)
        {
            for (int slot = 0; slot < items.Length; slot++) _player.Equipment[slot] = new InventoryItem(Global.ReferenceItems[(int)items[slot]], 1);
        }

        private void WearCactus() => Wear(Items.CactusHelmet, Items.CactusChestplate, Items.CactusLeggings, Items.CactusBoots, Items.CactusGloves);

        [Fact]
        public void WithNothing_OnlyTheLevelAndTheDefenseShow() => Assert.Equal(new[] { "Level 1 (0 / 100 experience)", "0 defense" }, PlayerStats.For(_player));

        [Fact]
        public void DefenseFromOnePlace_IsNotSplit()
        {
            Wear(Items.WoodenHelmet, Items.WoodenChestplate, Items.WoodenLeggings);
            Assert.Equal(new[] { "Level 1 (0 / 100 experience)", "3 defense" }, PlayerStats.For(_player));
        }

        [Fact]
        public void WholeSet_ShowsItsBonus()
        {
            WearCactus();
            Assert.Equal(new[] { "Level 1 (0 / 100 experience)", "7 (5 + 2) defense", "Attackers take 1 damage" }, PlayerStats.For(_player));
        }

        [Fact]
        public void StatusEffects_ShowWhileTheyLast()
        {
            WearCactus();
            _player.AddEffect(StatusEffect.Ironskin, 10);
            _player.AddEffect(StatusEffect.Swiftness, 10);
            _player.AddEffect(StatusEffect.LavaWard, 10);
            Assert.Equal(new[] { "Level 1 (0 / 100 experience)", "11 (5 + 2 + 4) defense", "Attackers take 1 damage", "+25% walking speed", "Immune to lava" }, PlayerStats.For(_player));
        }

        [Fact]
        public void HarmfulEffects_ShowWhatTheyTake()
        {
            _player.AddEffect(StatusEffect.Frozen, 10);
            Assert.Equal(new[] { "Level 1 (0 / 100 experience)", "0 defense", "-50% walking speed", "-50% jump height" }, PlayerStats.For(_player));
        }

        [Fact]
        public void BrokenArmor_ShowsTheDefenseThatIsLeft()
        {
            WearCactus();
            _player.AddEffect(StatusEffect.BrokenArmor, 10);
            Assert.Equal(new[] { "Level 1 (0 / 100 experience)", "3 (5 + 2) defense", "Attackers take 1 damage", "-50% defense" }, PlayerStats.For(_player));
        }
    }
}
