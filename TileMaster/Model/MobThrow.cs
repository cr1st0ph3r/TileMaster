using Newtonsoft.Json;
using TileMaster.Entity.Enums;

namespace TileMaster.Model
{
    /// <summary>What a mob throws at the player from a distance. Up close it only hits on contact, like the others.</summary>
    public class MobThrow
    {
        /// <summary>Name of the thrown thing. Its texture is in the folder of the mob with this name. It is not an item: nobody can pick it up.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Name { get; set; }

        /// <summary>Like <see cref="ReferenceMob.AttackPower"/>, for what it throws. Above 0.</summary>
        [JsonProperty(Required = Required.Always)]
        public int Damage { get; set; }

        public int Knockback { get; set; } = 1;

        /// <summary>Speed towards the player, in pixels per second, above 0. How high it is thrown is on top of it, so slower ones make a higher arc.</summary>
        [JsonProperty(Required = Required.Always)]
        public float Speed { get; set; }

        /// <summary>Seconds from one throw to the next, above 0.</summary>
        [JsonProperty(Required = Required.Always)]
        public float Interval { get; set; }

        /// <summary>How far the player has to be, in tiles, at least and at most.</summary>
        [JsonProperty(Required = Required.Always)]
        public float MinDistance { get; set; }
        [JsonProperty(Required = Required.Always)]
        public float MaxDistance { get; set; }

        /// <summary>Played when it throws, or null for none.</summary>
        public Sound? Sound { get; set; }
    }
}
