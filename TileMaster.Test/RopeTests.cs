using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Helper;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>Ropes, and the shears and leaves they are made with. There is a floor at row 50, and a rope hangs in column 30.</summary>
    public class RopeTests
    {
        private const int Size = 16;
        private const int PlayerHeight = 42;
        private const int Floor = 50;
        private const int Column = 30;
        /// <summary>Row of what holds the rope.</summary>
        private const int Top = 30;

        private readonly Map.Map _map = TestHelper.CreateTestMap(2, 2);
        private readonly TestPlayer _player = new TestPlayer();
        private readonly PlayerActions _actions;
        private readonly List<string> _messages = new();

        public RopeTests()
        {
            var mobs = new List<Mob>();
            _actions = new PlayerActions(_map, _player, new ProjectileManager(_map, _player, mobs), new BombManager(_map, _player, mobs));
            _map.Notified += (message, _, _) => _messages.Add(message);
            for (int x = 0; x < _map.TilesWide; x++) Set(x, Floor, TileType.Stone);
        }

        private class TestPlayer : Player
        {
            public TestPlayer()
            {
                var animations = new[] { "Idle", "Walk", "Jump", "Fall" }.ToDictionary(name => name, _ => new Animation(null, 1));
                typeof(Player).GetField("_animations", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(this, animations);
                _animationManager = new AnimationManager(animations["Idle"]);
            }

            protected override bool HasHitbox => true;
        }

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        private void Set(int x, int y, TileType type) => _map.SetTile(_map.GetTileAt(x, y), (int)type);

        private TileType At(int x, int y) => (TileType)_map.GetTileAt(x, y).TileId;

        private void SetRope(int first, int last)
        {
            for (int y = first; y <= last; y++) Set(Column, y, TileType.Rope);
        }

        /// <summary>A platform with a rope under it, from there to a row.</summary>
        private void SetPlatformWithRope(int last)
        {
            for (int x = Column - 3; x <= Column + 3; x++) Set(x, Top, TileType.WoodenPlatform);
            SetRope(Top + 1, last);
        }

        /// <summary>Puts the player over the rope, with its feet at the top of a row.</summary>
        private void PutFeetAt(int row) => _player.Teleport(new Vector2(Column * Size, row * Size - PlayerHeight));

        private float Feet => _player.GetPosition().Y + PlayerHeight;

        private void Run(float seconds, params Keys[] keys) => Run(60, seconds, keys);

        private void Run(int fps, float seconds, params Keys[] keys)
        {
            var frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / fps));
            for (int i = 0; i < Math.Max(1, seconds * fps); i++) _player.Update(frame, _map, new KeyboardState(keys));
        }

        private void Use(Items item, int x, int y, int quantity = 100)
        {
            if (_player.ActionBar.GetValueOrDefault(0)?.Item != Get(item)) _player.ActionBar[0] = new InventoryItem(Get(item), quantity);
            _player.UseCooldown = 0;
            _actions.UseItem(new MapCursor(_map, new Vector2(x + 0.5f, y + 0.5f) * Size), 0, false, true);
        }

        /// <summary>How many were dropped, also those that the game puts on the ground after the step.</summary>
        private int CountOnGround(Items item)
        {
            int fallen = _map.UpdateModifiedTiles().Where(i => i.Item == Get(item)).Sum(i => i.Quantity);
            return fallen + _map.pickups.GetItems().Where(i => i.Stack.ItemId == (int)item).Sum(i => i.Stack.Quantity);
        }

        [Theory]
        [InlineData(30)]
        [InlineData(60)]
        [InlineData(240)]
        public void Up_ClimbsFromTheFloor_OntoThePlatform(int fps)
        {
            SetPlatformWithRope(Floor - 1);
            PutFeetAt(Floor);
            Run(fps, 0.2f);

            Run(fps, 4f, Keys.W);

            Assert.Equal(Top * Size, Feet);
            Assert.True(_player.IsOnSolidBlock);
            Assert.False(_player.IsClimbing);
        }

        [Theory]
        [InlineData(30)]
        [InlineData(60)]
        [InlineData(240)]
        public void Down_ClimbsFromThePlatform_ToTheFloor(int fps)
        {
            SetPlatformWithRope(Floor - 1);
            PutFeetAt(Top);
            Run(fps, 0.2f);
            Assert.True(_player.IsOnSolidBlock);
            int health = _player.Health;

            Run(fps, 0.5f, Keys.S);
            Assert.True(_player.IsClimbing);
            Run(fps, 4f, Keys.S);

            Assert.Equal(Floor * Size, Feet);
            Assert.True(_player.IsOnSolidBlock);
            Assert.Equal(health, _player.Health);
        }

        [Fact]
        public void WithoutKeys_ThePlayerHangsStill()
        {
            SetPlatformWithRope(Floor - 1);
            PutFeetAt(Floor);
            Run(1f, Keys.W);
            float feet = Feet;
            Assert.True(feet < (Floor - 5) * Size);

            Run(2f);

            Assert.True(_player.IsClimbing);
            Assert.Equal(feet, Feet);
        }

        [Fact]
        public void WithoutTheUpKey_TheRopeIsInNobodysWay()
        {
            SetRope(Floor - 6, Floor - 1);
            PutFeetAt(Floor);
            _player.Teleport(_player.GetPosition() - new Vector2(4 * Size, 0));

            Run(1.5f, Keys.D);

            Assert.True(_player.GetPosition().X > (Column + 2) * Size);
            Assert.Equal(Floor * Size, Feet);
        }

        [Fact]
        public void Down_StopsAtTheEndOfTheRope_AndSpaceLetsGo()
        {
            SetPlatformWithRope(Top + 8);
            PutFeetAt(Top);
            Run(0.1f);

            Run(4f, Keys.S);
            Assert.True(_player.IsClimbing);
            float feet = Feet;
            Run(1f);
            Assert.Equal(feet, Feet);

            Run(0.05f, Keys.S, Keys.Space);
            Assert.False(_player.IsClimbing);
            Run(2f);
            Assert.Equal(Floor * Size, Feet);
        }

        [Fact]
        public void Down_StopsAtAPlatformUnderTheRope()
        {
            const int landing = Top + 9;
            SetPlatformWithRope(landing - 1);
            for (int x = Column - 3; x <= Column + 3; x++) Set(x, landing, TileType.WoodenPlatform);
            PutFeetAt(Top);
            Run(0.1f);

            Run(3f, Keys.S);

            Assert.Equal(landing * Size, Feet);
            Assert.True(_player.IsOnSolidBlock);
        }

        [Fact]
        public void Jump_LeavesTheRope_AndTheUpKeyGrabsItAgainOnceSpaceIsReleased()
        {
            SetPlatformWithRope(Floor - 1);
            PutFeetAt(Floor - 8);
            Run(0.1f, Keys.W);
            float feet = Feet;

            Run(0.1f, Keys.W, Keys.Space);
            Assert.False(_player.IsClimbing);
            Assert.True(feet - Feet > Player.ClimbSpeed * 0.15f, "should be faster than climbing");

            Run(0.1f, Keys.W);
            Assert.True(_player.IsClimbing);
        }

        [Fact]
        public void MovingAside_LetsGo()
        {
            SetPlatformWithRope(Floor - 1);
            PutFeetAt(Floor - 5);
            Run(0.1f, Keys.W);
            Assert.True(_player.IsClimbing);

            Run(0.5f, Keys.D);
            Run(1f);

            Assert.False(_player.IsClimbing);
            Assert.Equal(Floor * Size, Feet);
        }

        [Fact]
        public void GrabbingTheRope_BreaksAFall()
        {
            SetRope(Floor - 6, Floor - 1);
            PutFeetAt(Floor - 30);
            _player.IsOnSolidBlock = true;
            Set(Column, Floor - 30, TileType.Stone);
            Run(0.1f);
            _map.SetTileAsAir(_map.GetTileAt(Column, Floor - 30));
            int health = _player.Health;

            Run(1.2f, Keys.W);
            Run(2f, Keys.S);

            Assert.Equal(Floor * Size, Feet);
            Assert.Equal(health, _player.Health);
        }

        [Theory]
        [InlineData(TileType.Stone, true)]
        [InlineData(TileType.WoodenPlatform, true)]
        [InlineData(TileType.TreeTrunk, true)]
        [InlineData(TileType.Air, false)]
        [InlineData(TileType.TreeLeaf, false)]
        public void Rope_HangsFromCeilingsPlatformsAndTrunks(TileType holder, bool holds)
        {
            PutFeetAt(Top + 4);
            Set(Column, Top, holder);

            Use(Items.Rope, Column, Top + 1);

            Assert.Equal(holds ? TileType.Rope : TileType.Air, At(Column, Top + 1));
            Assert.Equal(holds ? 99 : 100, _player.ActionBar[0].Quantity);
            Assert.Equal(!holds, _messages.Any(message => message.StartsWith("Ropes can only hang")));
        }

        [Fact]
        public void UsingMoreRope_MakesItLongerDownToTheFloor()
        {
            PutFeetAt(Top);
            Set(Column, Top, TileType.WoodenPlatform);

            // On what holds it, then on the rope, further than the player reaches
            for (int i = 0; i < 40; i++) Use(Items.Rope, Column, i == 0 ? Top : Top + 1);

            for (int y = Top + 1; y < Floor; y++) Assert.Equal(TileType.Rope, At(Column, y));
            Assert.Equal(100 - (Floor - Top - 1), _player.ActionBar[0].Quantity);
        }

        [Fact]
        public void MiningTheRope_GivesAllThatHangsFromThere()
        {
            Set(Column, Top, TileType.Stone);
            SetRope(Top + 1, Top + 10);
            PutFeetAt(Top + 5);

            Use(Items.CopperPickaxe, Column, Top + 4);

            Assert.Equal(7, CountOnGround(Items.Rope));
            Assert.Equal(TileType.Rope, At(Column, Top + 3));
            for (int y = Top + 4; y <= Top + 10; y++) Assert.Equal(TileType.Air, At(Column, y));
        }

        [Fact]
        public void WithoutWhatHeldIt_TheRopeComesDown()
        {
            Set(Column, Top, TileType.Stone);
            SetRope(Top + 1, Top + 10);

            _map.SetTileAsAir(_map.GetTileAt(Column, Top));

            Assert.Equal(10, CountOnGround(Items.Rope));
            Assert.Equal(TileType.Air, At(Column, Top + 1));
        }

        [Theory]
        [InlineData(TileType.TreeLeaf, true)]
        [InlineData(TileType.SnowyPineLeaf, true)]
        [InlineData(TileType.PinkIpeBlossom, true)]
        [InlineData(TileType.FungalCap, false)]
        [InlineData(TileType.QuartzCrystal, false)]
        [InlineData(TileType.TreeTrunk, false)]
        [InlineData(TileType.Stone, false)]
        public void Shears_CutLeavesAndNothingElse(TileType type, bool cuts)
        {
            Set(Column, Floor - 3, type);
            PutFeetAt(Floor);

            Use(Items.Shears, Column, Floor - 3, 1);

            Assert.Equal(cuts ? TileType.Air : type, At(Column, Floor - 3));
            Assert.Equal(cuts ? 1 : 0, CountOnGround(Items.Leaves));
        }

        [Fact]
        public void OtherTools_GetNoLeaves()
        {
            Set(Column, Floor - 3, TileType.TreeLeaf);
            PutFeetAt(Floor);

            Use(Items.CopperPickaxe, Column, Floor - 3, 1);

            Assert.Equal(TileType.Air, At(Column, Floor - 3));
            Assert.Equal(0, CountOnGround(Items.Leaves));
        }

        [Theory]
        [InlineData(TileType.TreeTrunk, TileType.TreeLeaf, true, 6)]
        [InlineData(TileType.VoidTrunk, TileType.VoidLeaf, true, 6)]
        [InlineData(TileType.TreeTrunk, TileType.TreeLeaf, false, 0)]
        [InlineData(TileType.FungalTrunk, TileType.FungalCap, true, 0)]
        public void FelledTree_GivesItsLeaves_IfThePlayerCarriesShears(TileType trunk, TileType leaf, bool hasShears, int leaves)
        {
            const int foot = Column + 2; // next to the player
            for (int y = Floor - 5; y < Floor; y++) Set(foot, y, trunk);
            for (int x = foot - 1; x <= foot + 1; x++)
                for (int y = Floor - 7; y <= Floor - 6; y++) Set(x, y, leaf);
            PutFeetAt(Floor);
            if (hasShears) _player.Inventory[5] = new InventoryItem(Get(Items.Shears), 1);

            for (int i = 0; i < 50 && At(foot, Floor - 1) != TileType.Air; i++) Use(Items.VoidPickaxe, foot, Floor - 1, 1);

            Assert.Equal(TileType.Air, At(foot, Floor - 6));
            Assert.Equal(leaves, CountOnGround(Items.Leaves));
        }

        [Fact]
        public void Recipes_AreFromLeavesByHand_AndFromCopperAtTheAnvil()
        {
            var recipes = Data.DataLoader.LoadRecipes(Global.ReferenceItems);
            var rope = recipes.Single(r => r.OutputItemId == (int)Items.Rope);
            var shears = recipes.Single(r => r.OutputItemId == (int)Items.Shears);

            Assert.True(string.IsNullOrEmpty(rope.RequiredStation));
            Assert.True(Assert.Single(rope.Ingredients).Accepts((int)Items.Leaves));
            Assert.Equal("Anvil", shears.RequiredStation);
        }
    }
}
