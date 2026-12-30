using TileMaster.Entity.Enums;

namespace TileMaster.Model
{
    /// <summary>What an item does to the player who drinks it. It can heal, give mana and give a status effect, also together.</summary>
    public class Potion
    {
        /// <summary>Seconds after a potion that heals until another one can be drunk.</summary>
        public const float HealingCooldown = 30f;

        /// <summary>Health recovered at once.</summary>
        public int Heals { get; set; }

        /// <summary>Mana recovered at once.</summary>
        public int Mana { get; set; }

        /// <summary>The effect it gives, or null for none.</summary>
        public StatusEffect? Effect { get; set; }

        /// <summary>How long the effect lasts.</summary>
        public float Seconds { get; set; }
    }
}
