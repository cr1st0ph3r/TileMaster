using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using TileMaster.Entity.Enums;
using TileMaster.Entity.MobMovement;
using TileMaster.Helper;
using TileMaster.Model;

namespace TileMaster.Entity
{
    /// <summary>
    /// Stays near the player and throws itself at the enemies that come close. Nothing hurts it, and enemies don't notice it.
    /// </summary>
    /// <remarks>
    /// It moves like other mobs, so sooner or later a wall, a pit or a ledge keeps it from following. Then it returns
    /// (<see cref="IsReturning"/>): it flies through everything until it is beside the player again.
    /// </remarks>
    public class Companion : Mob
    {
        /// <summary>Further than this (tiles) from the player, it returns at once.</summary>
        public const int MaxDistance = 25;

        /// <summary>It attacks the enemies that are at most this far (tiles) from the player.</summary>
        public const int AttackRange = 15;

        /// <summary>It is beside the player when it sees them from at most this far (tiles).</summary>
        public const int NearDistance = 8;

        /// <summary>Seconds without being beside the player after which it returns from any distance, like from a pit or from behind a wall.</summary>
        public const float MaxTimeApart = 5f;

        /// <summary>Seconds between its hits.</summary>
        public const float HitInterval = 0.6f;

        /// <summary>It rests once it is this close (tiles) to the player, and follows again from the second distance on.</summary>
        private const float RestDistance = 2.5f;
        private const float FollowDistance = 5f;

        /// <summary>How far (tiles) the ground can be below the feet of the player for it to come down there. It can jump back up from it.</summary>
        private const int MaxDrop = 3;

        /// <summary>How close (horizontal pixels) it has to be under an enemy to jump at it, and the seconds between those jumps.</summary>
        private const float JumpAtDistance = 48f;
        private const float JumpAtInterval = 0.9f;

        /// <summary>How sharply those that fly turn, see <see cref="Fly.DefaultAcceleration"/>. Much more than bats, or they would take long to come back to an enemy.</summary>
        public const float FlyAcceleration = 5f;

        /// <summary>The part of its speed with which one that flies goes around the player while there is nothing to do.</summary>
        private const float IdleSpeedFactor = 0.35f;

        /// <summary>How far (pixels) above the head of the player it flies then.</summary>
        private const int HoverHeight = 12;

        /// <summary>Seconds the player has to stay around the same place for one that flies to hang from the ceiling, and how far (tiles) they can move meanwhile.</summary>
        public const float HangDelay = 4f;
        public const int StayDistance = 3;

        /// <summary>How high (tiles) above the head of the player a ceiling can be for it to hang there.</summary>
        private const int MaxCeilingHeight = 5;

        private static readonly Vector2 Knockback = new Vector2(90f, -80f);

        private readonly int _minDamage;
        private readonly int _maxDamage;
        private readonly Movement _ownMovement;
        // The same, or null if it hops
        private readonly Fly _fly;
        // A place to fly to, instead of someone
        private readonly Entity _place = new Entity();
        private readonly float _ownSpeed;
        private Vector2 _playerPlace;
        private float _playerStayTime;
        private readonly Movement _glide = new Glide();
        private float _timeApart;
        private float _hitCooldown;
        private float _jumpCooldown;
        private bool _isResting;

        /// <summary>The item that called it, see <see cref="Item.Companion"/>.</summary>
        public Item CalledBy { get; }

        /// <summary>Whether it flies back to the player, through blocks.</summary>
        public bool IsReturning { get; private set; }

        /// <param name="content">Where the sprites are loaded from, or null to run without graphics.</param>
        /// <param name="center">Where it appears, in world pixels.</param>
        public Companion(Item calledBy, ReferenceMob reference, ContentManager content, Vector2 center)
        {
            CalledBy = calledBy;
            _minDamage = reference.AttackPower;
            _maxDamage = reference.MaxAttackPower;
            Load(content, center - new Vector2(reference.HitboxWidth, reference.HitboxHeight) / 2f, reference);
            _ownMovement = Movement;
            _fly = Movement as Fly;
            _ownSpeed = MoveSpeed;
        }

        private Vector2 Center => GetRectangle().Center.ToVector2();

        /// <summary>One step: decides what it goes for, moves it, and lets it hit what it touches.</summary>
        /// <param name="mobs">Those around, also the ones it leaves alone.</param>
        public void Update(GameTime gameTime, Map.Map map, Player player, IReadOnlyList<Mob> mobs, Random random)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            _hitCooldown -= dt;
            _jumpCooldown -= dt;

            float distance = Vector2.Distance(Center, player.GetRectangle().Center.ToVector2()) / Global.TileSize;
            bool isNear = distance <= NearDistance && map.IsInSight(Center, player.GetRectangle().Center.ToVector2());
            // A block that was placed or fell there
            bool isInBlock = IsRectCollidingWithMap(GetRectangle(), map, out _, out _);

            if (IsReturning)
            {
                if (isNear && !isInBlock && (_fly != null ? IsDry(map) : CanComeDown(map, player))) StopReturning();
            }
            Mob enemy = IsReturning ? null : FindEnemy(map, player, mobs);
            if (!IsReturning)
            {
                if (isNear) _timeApart = 0f;
                // A fight takes as long as it takes
                else if (enemy == null) _timeApart += dt;
                if (distance > MaxDistance || isInBlock || _timeApart >= MaxTimeApart)
                {
                    IsReturning = true;
                    enemy = null;
                }
            }

            Movement = IsReturning ? _glide : _ownMovement;
            _isResting = isNear && distance <= (_isResting ? FollowDistance : RestDistance);
            Target = IsReturning ? player : enemy ?? (_isResting ? null : (Entity)player);
            if (_fly != null) Fly(map, player, enemy, isNear && distance <= FollowDistance, dt);
            else if (enemy != null) JumpAt(enemy);
            base.Update(gameTime, map);
            HitEnemy(mobs, random);
        }

        /// <summary>For those that fly: without an enemy it flutters around the head of the player, and hangs from the ceiling above while they stay there.</summary>
        private void Fly(Map.Map map, Player player, Mob enemy, bool isBeside, float dt)
        {
            Vector2 playerCenter = player.GetRectangle().Center.ToVector2();
            _playerStayTime += dt;
            if (Vector2.Distance(playerCenter, _playerPlace) > StayDistance * Global.TileSize)
            {
                _playerPlace = playerCenter;
                _playerStayTime = 0f;
            }

            bool wantsToHang = !IsReturning && enemy == null && _playerStayTime >= HangDelay;
            if (_fly.IsRoosting)
            {
                // One that comes near wakes it, so it has none
                if (wantsToHang) Target = null;
                else _fly.Wake();
            }
            MoveSpeed = enemy == null && isBeside ? _ownSpeed * IdleSpeedFactor : _ownSpeed;
            if (_fly.IsRoosting || IsReturning || enemy != null) return;

            Rectangle bounds = player.GetRectangle();
            int column = bounds.Center.X / Global.TileSize;
            if (wantsToHang && FindCeiling(map, column, bounds.Top / Global.TileSize) is int ceiling)
            {
                var perch = new Vector2((column + 0.5f) * Global.TileSize, ceiling + HitboxHeight / 2f);
                if (Vector2.Distance(Center, perch) < Global.TileSize / 2f)
                {
                    SetPosition(perch - new Vector2(HitboxWidth, HitboxHeight) / 2f);
                    _fly.Roost();
                    Target = null;
                    return;
                }
                _place.SetPosition(perch);
                Target = _place;
            }
            else if (isBeside)
            {
                var above = new Vector2(bounds.Center.X, bounds.Top - HoverHeight);
                // Under a low ceiling it flies to the player
                if (map.GetTileAt((int)above.X / Global.TileSize, (int)above.Y / Global.TileSize)?.IsOccupied != false) return;
                _place.SetPosition(above);
                Target = _place;
            }
        }

        /// <summary>The height, in world pixels, of the lower side of the first block above a tile, or null if there is none near or it is a slope.</summary>
        private static int? FindCeiling(Map.Map map, int x, int y)
        {
            // Right above the head it would be in the way
            for (int row = y - 1; row >= y - 1 - MaxCeilingHeight; row--)
            {
                var tile = map.GetTileAt(x, row);
                if (tile == null) return null;
                if (tile.IsOccupied) return tile.IsSlope || row == y - 1 ? null : (row + 1) * Global.TileSize;
                if (tile.Water > 0) return null;
            }
            return null;
        }

        private bool IsDry(Map.Map map) => map.GetTileAt((int)Center.X / Global.TileSize, (int)Center.Y / Global.TileSize) is { Water: <= 0 };

        private void StopReturning()
        {
            IsReturning = false;
            _timeApart = 0f;
            velocity = Vector2.Zero;
        }

        /// <summary>
        /// Whether there is something to stand on below it, about as high as the player stands. Otherwise it would fall and have to return
        /// again, over and over, like while the player hangs on a rope. Under water it would float up, away from a player who dives.
        /// </summary>
        private bool CanComeDown(Map.Map map, Player player)
        {
            int x = (int)Center.X / Global.TileSize;
            int y = (int)Center.Y / Global.TileSize;
            if (!IsDry(map)) return false;

            int lowest = (player.GetRectangle().Bottom - 1) / Global.TileSize + 1 + MaxDrop;
            for (y++; y <= lowest; y++)
            {
                var tile = map.GetTileAt(x, y);
                if (tile == null) return false;
                if (tile.IsOccupied || tile.Water > 0 || PlatformHelper.IsPlatform(tile)) return true;
            }
            return false;
        }

        /// <summary>The enemy closest to the player, of those within its range that it sees. Those that hang from a ceiling are left to sleep.</summary>
        private Mob FindEnemy(Map.Map map, Player player, IReadOnlyList<Mob> mobs)
        {
            Mob closest = null;
            float closestDistance = AttackRange * Global.TileSize;
            foreach (var mob in mobs)
            {
                if (!IsEnemy(mob)) continue;
                float distance = Vector2.Distance(mob.GetRectangle().Center.ToVector2(), player.GetRectangle().Center.ToVector2());
                if (distance > closestDistance || !map.IsInSight(Center, mob.GetRectangle().Center.ToVector2())) continue;

                closest = mob;
                closestDistance = distance;
            }
            return closest;
        }

        private static bool IsEnemy(Mob mob) => mob.MobType == MobType.Enemy && mob.Health > 0 && !mob.IsRoosting;

        /// <summary>Jumps at an enemy that is right above it, like a bat. Hops only go to the sides.</summary>
        private void JumpAt(Mob enemy)
        {
            Rectangle bounds = enemy.GetRectangle();
            if (!IsOnSolidBlock || _jumpCooldown > 0 || bounds.Bottom > GetRectangle().Top || Math.Abs(bounds.Center.X - Center.X) > JumpAtDistance) return;

            _jumpCooldown = JumpAtInterval;
            Jump();
        }

        private void HitEnemy(IReadOnlyList<Mob> mobs, Random random)
        {
            if (_hitCooldown > 0) return;

            foreach (var mob in mobs)
            {
                if (!IsEnemy(mob) || !mob.GetRectangle().Intersects(GetRectangle())) continue;

                _hitCooldown = HitInterval;
                int side = mob.GetRectangle().Center.X < Center.X ? -1 : 1;
                // Counts as an attack of the player, who gets the experience
                mob.TakeDamage(random.Next(_minDamage, _maxDamage + 1), new Vector2(Knockback.X * side, Knockback.Y));
                return;
            }
        }

        public override void TakeDamage(int damage, Vector2 knockback)
        {
        }

        public override void AddEffect(StatusEffect effect, float seconds)
        {
        }

        /// <summary>See-through while it flies through blocks.</summary>
        public override void Draw(SpriteBatch spriteBatch, Color light) => base.Draw(spriteBatch, IsReturning ? light * 0.6f : light);
    }
}
