using Microsoft.Xna.Framework;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>Dying stops the world for a moment, and takes the experience towards the next level.</summary>
    public class DeathTests
    {
        private readonly DeathPause _pause = new DeathPause();
        private readonly Player _player = new Player();

        [Fact]
        public void Pause_TakesThreeSeconds_AndEndsOnce()
        {
            Assert.False(_pause.Update(1f));

            _pause.Start(44);
            Assert.True(_pause.IsActive);
            Assert.Equal(44, _pause.LostExperience);
            Assert.False(_pause.Update(2.9f));
            Assert.True(_pause.IsActive);

            Assert.True(_pause.Update(0.2f));
            Assert.False(_pause.IsActive);
            Assert.False(_pause.Update(0.2f));
        }

        [Fact]
        public void Pause_CanBeEndedEarly()
        {
            _pause.Start(0);
            _pause.End();
            Assert.False(_pause.IsActive);
            Assert.False(_pause.Update(5f));
        }

        [Fact]
        public void LoseExperience_KeepsTheLevel_AndTheSecondarySkills()
        {
            _player.AddExperience(150);
            _player.Practise(SkillTree.Fishing, 30);
            int maxHealth = _player.MaxHealth;

            Assert.Equal(50, _player.LoseExperience());
            Assert.Equal((2, 0, maxHealth), (_player.Level, _player.Experience, _player.MaxHealth));
            Assert.Equal(30, _player.Practice[SkillTree.Fishing]);
            Assert.Equal(0, _player.LoseExperience());
        }

        [Fact]
        public void LoseExperience_LeavesTheDeadPlayerDead()
        {
            _player.AddExperience(50);
            _player.TakeDamage(1000, Vector2.Zero);
            _player.LoseExperience();
            Assert.Equal(0, _player.Health);
        }
    }
}
