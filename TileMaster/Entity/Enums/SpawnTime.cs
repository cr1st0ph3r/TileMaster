namespace TileMaster.Entity.Enums
{
    /// <summary>The part of the day in which a mob appears. See <see cref="Model.MobSpawnRule.Time"/>.</summary>
    public enum SpawnTime
    {
        /// <summary>While the sun shines, so not under clouds.</summary>
        Day = 0,
        Night = 1
    }
}
