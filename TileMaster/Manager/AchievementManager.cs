using System;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Map;
using TileMaster.Model;

namespace TileMaster.Manager
{
    /// <summary>
    /// Unlocks the <see cref="Achievement"/>s of the player. They are checked now and then instead of when something happens,
    /// so an achievement can be about anything the player has or has done, also before it was added to the game.
    /// </summary>
    public class AchievementManager
    {
        /// <summary>Seconds between checks.</summary>
        public const float CheckInterval = 0.5f;

        private readonly Map.Map _map;
        private readonly Player _player;
        private float _timer = CheckInterval;

        /// <summary>Raised once for each achievement, when the player unlocks it.</summary>
        public event Action<Achievement> Unlocked;

        public AchievementManager(Map.Map map, Player player)
        {
            _map = map;
            _player = player;
        }

        public void Update(float seconds)
        {
            _timer -= seconds;
            if (_timer > 0) return;

            _timer = CheckInterval;
            RememberBiome();
            foreach (var achievement in Achievement.All)
            {
                if (achievement.IsUnlocked(_player) || !achievement.IsAccomplished(_player)) continue;

                _player.Records.Achievements.Add(achievement.Id);
                Unlocked?.Invoke(achievement);
            }
        }

        private void RememberBiome()
        {
            // It counts the blocks around, which is not worth it once there is nothing left to find
            var visited = _player.Records.VisitedBiomes;
            if (visited.Count == Enum.GetValues<Biome>().Length) return;

            if (BiomeFinder.GetBiome(_map, _player.GridX, _player.GridY) is Biome biome) visited.Add(biome);
        }
    }
}
