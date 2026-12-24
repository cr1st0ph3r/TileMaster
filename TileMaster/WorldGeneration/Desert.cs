using System;

namespace TileMaster.WorldGeneration
{
    /// <summary>The columns of the desert, both included.</summary>
    /// <param name="HasOasis">Whether the middle is kept flat for a lake. There may still be none, if caves are in the way.</param>
    public sealed record Desert(int Left, int Right, bool HasOasis)
    {
        /// <summary>Tiles on each side of the center without dunes, if there is an oasis.</summary>
        public const int OasisRadius = 32;

        public int Center => (Left + Right) / 2;

        public bool IsOasis(int x) => HasOasis && Math.Abs(x - Center) <= OasisRadius;
    }
}
