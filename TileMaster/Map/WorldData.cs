namespace TileMaster.Map
{
    public class WorldData
    {
        public int WorldHeight { get; set; }
        public int WorldWidth { get; set; }

        /// <summary>Time of the day, see <see cref="Manager.DayNightCycle"/>. Older saves without it start in the morning.</summary>
        public float TimeOfDay { get; set; } = Manager.DayNightCycle.StartTime;
    }
}
