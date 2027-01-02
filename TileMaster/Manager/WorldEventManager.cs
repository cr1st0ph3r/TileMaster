using System;
using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Model;

namespace TileMaster.Manager
{
    /// <summary>
    /// Starts the events of the world at dusk, by chance, and ends them at dawn. What each one does is in <see cref="WorldEventRules"/>.
    /// </summary>
    public class WorldEventManager
    {
        private readonly DayNightCycle dayNight;
        private readonly Random random;
        private bool wasSunUp;

        public WorldEventManager(DayNightCycle dayNight, Random random = null)
        {
            this.dayNight = dayNight;
            this.random = random ?? new Random();
            wasSunUp = dayNight.IsSunUp;
        }

        /// <summary>The event that is happening now.</summary>
        public WorldEvent Current { get; private set; }

        /// <summary>The event that the next dusk brings for sure, or none to leave it to chance.</summary>
        public WorldEvent Planned { get; private set; }

        /// <summary>How much more often enemies appear now.</summary>
        public float SpawnRateFactor => WorldEventRules.All.TryGetValue(Current, out var rules) ? rules.SpawnRateFactor : 1f;

        /// <summary>Raised when an event starts, but not when a world is loaded in the middle of one.</summary>
        public event Action<WorldEvent> Started;

        /// <summary>Raised with the event that ended.</summary>
        public event Action<WorldEvent> Ended;

        /// <summary>Call it after the clock moved.</summary>
        public void Update(int playerLevel)
        {
            bool isSunUp = dayNight.IsSunUp;
            if (isSunUp == wasSunUp) return;

            wasSunUp = isSunUp;
            if (isSunUp) End();
            else if (Current == WorldEvent.None && !StartPlanned()) StartByChance(playerLevel);
        }

        /// <summary>Lets an event start at the next dusk, whatever the chance and the level say. During a night that is the dusk of the day after.</summary>
        public void Plan(WorldEvent worldEvent) => Planned = worldEvent;

        private bool StartPlanned()
        {
            var planned = Planned;
            Planned = WorldEvent.None;
            return Start(planned);
        }

        private void StartByChance(int playerLevel)
        {
            foreach (var (worldEvent, rules) in WorldEventRules.All)
            {
                if (playerLevel < rules.MinPlayerLevel || random.NextDouble() >= rules.Chance) continue;

                Start(worldEvent);
                return;
            }
        }

        /// <summary>Starts an event now, whatever the chance and the level say, and ends the one before.</summary>
        /// <returns>False by day, when there are none.</returns>
        public bool Start(WorldEvent worldEvent)
        {
            if (dayNight.IsSunUp || !WorldEventRules.All.ContainsKey(worldEvent)) return false;
            if (Current == worldEvent) return true;

            End();
            // This dusk needs no other
            wasSunUp = false;
            Current = worldEvent;
            Started?.Invoke(worldEvent);
            return true;
        }

        /// <summary>Ends the event, if there is one.</summary>
        public void End()
        {
            if (Current == WorldEvent.None) return;

            var ended = Current;
            Current = WorldEvent.None;
            Ended?.Invoke(ended);
        }

        /// <summary>Puts back the event of a saved world. Call it after the time of the day was put back, so that loading at night is no new dusk.</summary>
        /// <param name="planned">See <see cref="Planned"/>.</param>
        public void Restore(WorldEvent worldEvent, WorldEvent planned = WorldEvent.None)
        {
            Planned = WorldEventRules.All.ContainsKey(planned) ? planned : WorldEvent.None;
            wasSunUp = dayNight.IsSunUp;
            Current = !wasSunUp && WorldEventRules.All.ContainsKey(worldEvent) ? worldEvent : WorldEvent.None;
        }
    }
}
