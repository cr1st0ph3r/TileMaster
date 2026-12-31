using Newtonsoft.Json;

namespace TileMaster.Model
{
    /// <summary>How a mob runs at the player now and then, straight on until a wall stops it.</summary>
    public class MobCharge
    {
        /// <summary>What running into the player does, instead of its <see cref="ReferenceMob.AttackPower"/>.</summary>
        [JsonProperty(Required = Required.Always)]
        public int Damage { get; set; }

        /// <summary>In pixels per second.</summary>
        [JsonProperty(Required = Required.Always)]
        public float Speed { get; set; }

        /// <summary>Seconds from the end of a charge to the next, and until the first one.</summary>
        [JsonProperty(Required = Required.Always)]
        public float Interval { get; set; }

        /// <summary>Seconds it stands with the head down before it runs. It already chose the side.</summary>
        [JsonProperty(Required = Required.Always)]
        public float WindUp { get; set; }

        /// <summary>Seconds it can do nothing after it ran into a wall.</summary>
        [JsonProperty(Required = Required.Always)]
        public float StunSeconds { get; set; }

        /// <summary>Tiles to the player, to the side, under which it doesn't start one.</summary>
        public const float MinDistance = 4f;

        /// <summary>Tiles that the player can stand higher or lower for it to start one.</summary>
        public const float MaxHeightDifference = 2f;

        /// <summary>Seconds after which it stops where there is no wall.</summary>
        public const float MaxDuration = 2f;
    }
}
