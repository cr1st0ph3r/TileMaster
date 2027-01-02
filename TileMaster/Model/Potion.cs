using TileMaster.Entity.Enums;

namespace TileMaster.Model
{
    /// <summary>What an item does to the player who drinks it, or eats it. It can heal, give mana and give a status effect, also together.</summary>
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

        /// <summary>Where it takes the player, or null for nowhere.</summary>
        public TeleportDestination? Teleports { get; set; }

        /// <summary>The event it brings at the next dusk, or null for none. See <see cref="Manager.WorldEventManager.Plan"/>.</summary>
        public WorldEvent? Brings { get; set; }

        /// <summary>Whether it is food. Its effect takes the place of that of the last meal, and it doesn't count as a potion.</summary>
        public bool IsMeal { get; set; }

        /// <summary>The effects that meals give, of which the player has one at most.</summary>
        public static readonly StatusEffect[] MealEffects = { StatusEffect.WellFed, StatusEffect.Hearty, StatusEffect.Feasted };
    }
}
