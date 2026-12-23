using Microsoft.Xna.Framework;
using TileMaster.Entity;
using Xunit;

namespace TileMaster.Test
{
    public class InteractionRangeTests
    {
        [Theory]
        [InlineData(0, 0, true)]
        [InlineData(Player.InteractionRange, 0, true)]
        [InlineData(-Player.InteractionRange, 0, true)]
        [InlineData(Player.InteractionRange + 1, 0, false)]
        [InlineData(-Player.InteractionRange - 1, 0, false)]
        [InlineData(0, Player.InteractionRange + 1, false)]
        [InlineData(Player.InteractionRange, Player.InteractionRange, false)]
        public void Player_OnlyReachesItemsNearby(int dx, int dy, bool expected)
        {
            var item = new Point(50, 50);
            var player = new Player();
            player.SetPosition(new Vector2(item.X + dx, item.Y + dy) * Global.TileSize);

            Assert.Equal(expected, player.CanReach(item));
        }
    }
}
