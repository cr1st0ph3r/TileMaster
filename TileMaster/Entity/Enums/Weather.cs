namespace TileMaster.Entity.Enums
{
    /// <summary>What the sky is like. See <see cref="Manager.WeatherCycle"/>.</summary>
    public enum Weather
    {
        Sunny = 0,
        Overcast = 1,
        Rainy = 2,
        /// <summary>Rain with fog.</summary>
        FoggyRain = 3
    }
}
