namespace TileMaster.Entity.Enums
{
    /// <summary>What a mob with a <see cref="Model.MobSwing"/> or a <see cref="Model.MobCharge"/> is doing besides walking. It stands still in all of them but <see cref="Charging"/>.</summary>
    public enum MobAction
    {
        None,
        /// <summary>Getting up from its throne. It hurts nobody yet.</summary>
        Waking,
        /// <summary>The sword is over the head, which warns of the blow.</summary>
        RaisingSword,
        /// <summary>The blade comes down, and hurts whoever is in its reach.</summary>
        Swinging,
        /// <summary>The head goes down, which warns of the charge.</summary>
        Bracing,
        /// <summary>Running to one side until a wall stops it.</summary>
        Charging,
        /// <summary>After running into a wall. It hurts nobody.</summary>
        Stunned
    }
}
