using System.Linq;

namespace TileMaster.Map
{
    /// <summary>A size a new world can have. Each has twice the area of the one before, but huge has four times that of big.</summary>
    /// <param name="Width">In chunks.</param>
    /// <param name="Height">In chunks.</param>
    public record WorldSize(string Name, int Width, int Height)
    {
        public static readonly WorldSize Small = new WorldSize("Small", 48, 24);
        public static readonly WorldSize Medium = new WorldSize("Medium", 72, 32);
        public static readonly WorldSize Big = new WorldSize("Big", 96, 48);
        public static readonly WorldSize Huge = new WorldSize("Huge", 192, 96);

        public static readonly WorldSize[] All = { Small, Medium, Big, Huge };

        /// <summary>The name of the size of a world, or its measures in tiles if it is none of these.</summary>
        public static string GetName(int width, int height) =>
            All.FirstOrDefault(size => size.Width == width && size.Height == height)?.Name
            ?? $"{width * Global.ChunkSize} x {height * Global.ChunkSize}";
    }
}
