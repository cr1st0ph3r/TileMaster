namespace TileMaster.Map
{
    public class WorldData
    {
        /// <summary>The <see cref="Manager.SaveDataManager.CurrentVersion"/> of the game that saved it. 0 in saves from before there were versions.</summary>
        public int Version { get; set; }

        public int WorldHeight { get; set; }
        public int WorldWidth { get; set; }

        /// <summary>Time of the day, see <see cref="Manager.DayNightCycle"/>. Older saves without it start in the morning.</summary>
        public float TimeOfDay { get; set; } = Manager.DayNightCycle.StartTime;

        /// <summary>See <see cref="Manager.WeatherCycle.Current"/>. Older saves without it start sunny.</summary>
        public Entity.Enums.Weather Weather { get; set; }

        /// <summary>See <see cref="Manager.WeatherCycle.TimeLeft"/>.</summary>
        public float WeatherTimeLeft { get; set; }

        /// <summary>See <see cref="Manager.WorldEventManager.Current"/>. Older saves without it have none.</summary>
        public Entity.Enums.WorldEvent Event { get; set; }
        /// <summary>See <see cref="Manager.WorldEventManager.Planned"/>. Older saves without it have none.</summary>
        public Entity.Enums.WorldEvent PlannedEvent { get; set; }

        /// <summary>See <see cref="Manager.SaplingManager.TimeLeft"/>. Older saves don't have it.</summary>
        public System.Collections.Generic.Dictionary<int, double> Saplings { get; set; } = new System.Collections.Generic.Dictionary<int, double>();

        /// <summary>See <see cref="Manager.GrowthManager.Time"/>. Older saves start counting when they are loaded.</summary>
        public double PlayTime { get; set; }

        /// <summary>See <see cref="Manager.GrowthManager.GetSaveData"/>. Older saves don't have it.</summary>
        public System.Collections.Generic.Dictionary<int, double> LastGrown { get; set; } = new System.Collections.Generic.Dictionary<int, double>();
    }
}
