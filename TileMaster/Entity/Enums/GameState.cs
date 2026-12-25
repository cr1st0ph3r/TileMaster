namespace TileMaster.Entity.Enums
{
    public enum GameState
    {
        Menu,
        /// <summary>A world is being created. The menu background stays meanwhile.</summary>
        Loading,
        Running,
        Paused
    }
}
