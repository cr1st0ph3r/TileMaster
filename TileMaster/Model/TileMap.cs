namespace TileMaster.Model
{
    public class TileMap
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int X { get; set; }
        public int Y { get; set; }
        /// <summary>The size in tiles, for the sprites that take several.</summary>
        public int Width { get; set; } = 1;
        public int Height { get; set; } = 1;
        public int[] Alt { get; set; }
    }
}
