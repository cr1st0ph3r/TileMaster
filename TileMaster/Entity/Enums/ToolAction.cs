namespace TileMaster.Entity.Enums
{
    /// <summary>
    /// Defines the action a tool can perform
    /// </summary>
    public enum ToolAction
    {
        /// <summary>
        /// Mine the block and remove from map
        /// </summary>
        MineBlock = 0,
        /// <summary>
        /// Hammer action to change block slope
        /// </summary>
        TransformBlock = 1,
        /// <summary>
        /// Hammer action to change block slope
        /// </summary>
        RangedWeapon = 2,
        /// <summary>
        /// Hurts the mobs touched by the item while it is swung. Needs a SwingTime
        /// </summary>
        MeleeWeapon = 3,
        /// <summary>
        /// Takes liquid from the map, or pours the one it holds, see <see cref="Item.BucketLiquid"/>
        /// </summary>
        Bucket = 4,
        /// <summary>
        /// Cuts the leaves of trees and keeps them, see <see cref="Map.TreeSpecies.IsFoliage"/>
        /// </summary>
        CutLeaves = 5,
        /// <summary>
        /// Casts the spell of a book, which flies as a <see cref="Projectile"/>. Uses up <see cref="Item.ManaCost"/>
        /// </summary>
        CastSpell = 6,
        /// <summary>
        /// Casts a fishing line, or pulls it in, see <see cref="Manager.FishingManager"/>
        /// </summary>
        Fish = 7,
        /// <summary>
        /// Catches the critters touched by the item while it is swung, see <see cref="Model.ReferenceMob.CaughtItem"/>. Needs a SwingTime
        /// </summary>
        CatchCritter = 8,
        /// <summary>
        /// Lays and cuts wires, which are only seen by who carries the tool, see <see cref="Manager.WiringManager"/>
        /// </summary>
        LayWire = 9,
    }
}
