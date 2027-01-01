namespace TileMaster.Entity.Enums
{
    /// <summary>The kinds of places on the surface, and those in the caves. See <see cref="Map.BiomeFinder"/>.</summary>
    public enum Biome
    {
        Forest = 0,
        Desert = 1,
        TundraForest = 2,
        /// <summary>Caves of mud and fungal grass. Only underground.</summary>
        Fungal = 3,
        /// <summary>The dark and barren ground of the void. The only one both on the surface and underground.</summary>
        Void = 4,
        /// <summary>The inside of a geode, of any color. Only underground.</summary>
        Geode = 5,
        /// <summary>The caverns of ash and fire at the very bottom of the world. Not the same as <see cref="Layer.Underworld"/>, which is all of the depths.</summary>
        Underworld = 6,
        /// <summary>The sealed rooms of dungeon brick in the rock. Only underground.</summary>
        Dungeon = 7,
        /// <summary>A forest of big trees over ground of mud. On the surface and underground, like the void.</summary>
        DarkForest = 8
    }
}
