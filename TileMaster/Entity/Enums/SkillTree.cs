namespace TileMaster.Entity.Enums
{
    /// <summary>
    /// The trees of skills, in the order in which they are shown: the main ones, one for each <see cref="CombatStyle"/>, and then the secondary ones,
    /// which have a level and points of their own, see <see cref="Model.PracticeRules"/>. Saves have their names, so they must not be renamed.
    /// </summary>
    public enum SkillTree
    {
        Melee,
        Ranged,
        Magic,
        Fishing,
        Alchemy,
        Blacksmithing,
        Jewelcrafting,
        Cooking
    }
}
