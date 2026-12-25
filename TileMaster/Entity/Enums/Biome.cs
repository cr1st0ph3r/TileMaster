namespace TileMaster.Entity.Enums
{
    /// <summary>The kinds of places on the surface, and those in the caves. See <see cref="Map.BiomeFinder"/>.</summary>
    public enum Biome
    {
        Forest = 0,
        Desert = 1,
        TundraForest = 2,
        /// <summary>Caves of mud and fungal grass. The only one underground.</summary>
        Fungal = 3
    }
}
