namespace TileMaster.Entity.Enums
{
    /// <summary>The ways to fight. Each weapon belongs to one, see <see cref="Item.Style"/>, and each has a tree of skills, see <see cref="Model.SkillRules"/>.</summary>
    public enum CombatStyle
    {
        Melee,
        Ranged,
        Magic
    }
}
