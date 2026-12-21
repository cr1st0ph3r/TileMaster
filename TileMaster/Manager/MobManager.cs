using Microsoft.Xna.Framework;
using TileMaster.Entity;

namespace TileMaster.Manager
{
    public class MobManager
    {
        /// <summary>
        /// Returns true when the mob's position is outside <paramref name="persistenceArea"/> (world pixels),
        /// meaning it should be despawned. See <see cref="Camera.GetPersistenceArea(float)"/>.
        /// </summary>
        public static bool IsOutsidePersistenceArea(Mob mob, Rectangle persistenceArea)
        {
            Vector2 position = mob.GetPosition();
            return position.X < persistenceArea.Left
                || position.X >= persistenceArea.Right
                || position.Y < persistenceArea.Top
                || position.Y >= persistenceArea.Bottom;
        }
    }
}
