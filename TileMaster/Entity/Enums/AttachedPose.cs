namespace TileMaster.Entity.Enums
{
    /// <summary>How an item that hangs from blocks, like a torch, is drawn. Depends on what holds it.</summary>
    public enum AttachedPose
    {
        /// <summary>On the floor, on a background wall or under a ceiling.</summary>
        Upright,
        /// <summary>Held by a block on its left, leaning to the right.</summary>
        OnLeftBlock,
        /// <summary>Held by a block on its right, leaning to the left.</summary>
        OnRightBlock
    }
}
