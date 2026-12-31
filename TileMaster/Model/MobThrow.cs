using Newtonsoft.Json;
using TileMaster.Entity.Enums;

namespace TileMaster.Model
{
    /// <summary>What a mob throws at the player from a distance. Up close it only hits on contact, like the others.</summary>
    public class MobThrow
    {
        /// <summary>Name of the thrown thing. Its texture is in the folder of the mob with this name, unless it is a <see cref="Spell"/>. It is not an item: nobody can pick it up.</summary>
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

        /// <summary>
        /// How far from the player, in tiles, the mob wants to be while it sees them: closer than this it goes away, and from there it stands
        /// and throws. 0 for those that keep coming.
        /// </summary>
        public float KeepDistance { get; set; }

        /// <summary>Where it starts, in pixels below the top of the mob, or null for the height of a raised arm.</summary>
        public int? StartY { get; set; }

        /// <summary>For those that shoot: what it is, which decides how it sounds when it hits something. Nobody can pick it up either.</summary>
        public AmmoType AmmoType { get; set; }

        /// <summary>
        /// For those that cast a spell: the name in Items.json of the book it is from, or null. It looks, flies, shines and sounds like
        /// that of the player, and gives the same debuff. The damage and the speed are those of here.
        /// </summary>
        public string Spell { get; set; }
        /// <summary>Id of <see cref="Spell"/>, found by <see cref="Data.DataLoader.ParseMobs"/>.</summary>
        [JsonIgnore]
        public int SpellId { get; set; }

        /// <summary>Played when it throws, or null for none.</summary>
        public Sound? Sound { get; set; }
    }
}
