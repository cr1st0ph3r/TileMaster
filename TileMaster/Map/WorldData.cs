namespace TileMaster.Map
{
    public class WorldData
    {
        public int WorldHeight { get; set; }
        public int WorldWidth { get; set; }

        /// <summary>Time of the day, see <see cref="Manager.DayNightCycle"/>. Older saves without it start in the morning.</summary>
        public float TimeOfDay { get; set; } = Manager.DayNightCycle.StartTime;

        /// <summary>See <see cref="Manager.SaplingManager.TimeLeft"/>. Older saves don't have it.</summary>
        public System.Collections.Generic.Dictionary<int, double> Saplings { get; set; } = new System.Collections.Generic.Dictionary<int, double>();
    }
}
