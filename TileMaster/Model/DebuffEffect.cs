using System.Collections.Generic;
using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;

namespace TileMaster.Model
{
    /// <summary>What a debuff does to the player while it lasts.</summary>
    /// <param name="SpeedFactor">Multiplies how fast the player walks.</param>
    /// <param name="JumpHeightFactor">Multiplies how high the player jumps.</param>
    /// <param name="Tint">Multiplies the colors of the player.</param>
    public sealed record DebuffEffect(float SpeedFactor, float JumpHeightFactor, Color Tint)
    {
        private static readonly Dictionary<Debuff, DebuffEffect> Effects = new Dictionary<Debuff, DebuffEffect>
        {
            // Half the height and not half the takeoff speed, which would leave a quarter of the height
            [Debuff.Frozen] = new DebuffEffect(0.5f, 0.5f, new Color(120, 190, 255))
        };

        public static DebuffEffect For(Debuff debuff) => Effects[debuff];
    }
}
