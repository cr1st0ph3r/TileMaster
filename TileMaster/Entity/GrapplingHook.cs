using Microsoft.Xna.Framework;
using System;
using TileMaster.Helper;

namespace TileMaster.Entity
{
    /// <summary>
    /// The hook of the player and its chain. The chain only pulls: closer to the hook than <see cref="Length"/> it hangs loose,
    /// and at its full length the player swings around the hook like a pendulum. It goes through blocks, only the hook stops at them.
    /// </summary>
    public class GrapplingHook
    {
        private enum HookState { None, Flying, Holding, Returning }

        /// <summary>How fast the hook flies, in pixels per second.</summary>
        public const float FlySpeed = 1200f;
        private const float ReturnSpeed = 1600f;
        /// <summary>How fast the chain is pulled in, in pixels per second.</summary>
        public const float ReelSpeed = 300f;
        /// <summary>The chain is never pulled in further, in pixels. It lets the player get up beside a hook in a wall.</summary>
        private const float MinLength = 10f;
        /// <summary>With less chain than this, in pixels, the player has arrived at the hook. Under a ceiling the head keeps it from getting shorter.</summary>
        private const float ArrivedLength = 26f;
        /// <summary>The chain never pulls faster than this, in pixels per second, or the player could go through blocks.</summary>
        private const float MaxPullSpeed = 900f;
        /// <summary>Pixels between the places where a flying hook looks for a block.</summary>
        private const float SearchStep = 2f;

        private HookState _state;
        private Vector2 _direction;
        // Whether the chain was pulled in during the last step
        private bool _wasReeling;
        private float _lengthBefore;
        // Whether the player has arrived at the hook, and hangs there without moving
        private bool _isClinging;

        /// <summary>The item it was shot with, or null before the first shot.</summary>
        public Item Item { get; private set; }
        /// <summary>The tip of the hook, in world pixels.</summary>
        public Vector2 Position { get; private set; }
        /// <summary>Where it was before the last step, to draw it between the two.</summary>
        public Vector2 PreviousPosition { get; private set; }
        /// <summary>How much chain there is between the player and the hook that holds, in pixels.</summary>
        public float Length { get; private set; }
        /// <summary>Whether the chain pulled at the player in the last step.</summary>
        public bool IsTaut { get; private set; }

        /// <summary>Whether it is seen: on its way, holding on, or coming back.</summary>
        public bool IsOut => _state != HookState.None;
        public bool IsFlying => _state == HookState.Flying;
        /// <summary>Whether it is stuck in a block, and holds the player.</summary>
        public bool IsHolding => _state == HookState.Holding;
        /// <summary>Whether the player was pulled all the way to it.</summary>
        public bool HasArrived => IsHolding && Length <= ArrivedLength;

        /// <summary>The longest the chain gets, in pixels.</summary>
        private float Reach => Item.HookReach * Global.TileSize;

        /// <summary>Raised when the hook is shot.</summary>
        public event Action Shot;
        /// <summary>Raised when the hook gets stuck in a block.</summary>
        public event Action Attached;

        /// <summary>Shoots it, also while it is still coming back from the last time.</summary>
        /// <param name="from">The middle of the player, in world pixels.</param>
        public void Shoot(Item item, Vector2 from, Vector2 target)
        {
            Vector2 way = target - from;
            if (way == Vector2.Zero) return;

            Item = item;
            _direction = Vector2.Normalize(way);
            Position = PreviousPosition = from;
            IsTaut = _wasReeling = _isClinging = false;
            _state = HookState.Flying;
            Shot?.Invoke();
        }

        /// <summary>Lets go, or gives up on the way. The hook comes back on its own.</summary>
        public void Release()
        {
            if (IsFlying || IsHolding) _state = HookState.Returning;
            IsTaut = false;
        }

        /// <summary>Takes it away at once, like when the player is suddenly somewhere else.</summary>
        public void Cancel()
        {
            _state = HookState.None;
            IsTaut = false;
        }

        /// <summary>Moves the hook. Call once per step, before the player moves.</summary>
        /// <param name="body">The middle of the player.</param>
        public void Update(float dt, Vector2 body, Map.Map map)
        {
            PreviousPosition = Position;
            switch (_state)
            {
                case HookState.Flying:
                    Fly(FlySpeed * dt, body, map);
                    break;
                case HookState.Holding when !CanHold(map, Position):
                    // The block was mined, or its chunk is gone
                    Release();
                    break;
                case HookState.Returning:
                    Vector2 way = body - Position;
                    float step = ReturnSpeed * dt;
                    if (way.Length() <= step) Cancel();
                    else Position += Vector2.Normalize(way) * step;
                    break;
            }
        }

        private void Fly(float distance, Vector2 body, Map.Map map)
        {
            for (float left = distance; left > 0f; left -= SearchStep)
            {
                Position += _direction * Math.Min(left, SearchStep);
                if (Vector2.Distance(Position, body) > Reach)
                {
                    Release();
                    return;
                }
                if (!CanHold(map, Position)) continue;

                Length = Math.Max(MinLength, Vector2.Distance(Position, body));
                _state = HookState.Holding;
                Attached?.Invoke();
                return;
            }
        }

        /// <summary>Blocks and platforms hold it. Trees, plants and what stands around don't.</summary>
        private static bool CanHold(Map.Map map, Vector2 place)
        {
            if (place.X < 0f || place.Y < 0f || place.X >= map.Width || place.Y >= map.Height) return false;

            var tile = map.GetTileAt((int)place.X / Global.TileSize, (int)place.Y / Global.TileSize);
            return tile != null && (tile.IsOccupied || PlatformHelper.IsPlatform(tile));
        }

        /// <summary>What is left of the speed of the player after the chain pulled at it. Only while it <see cref="IsHolding"/>.</summary>
        /// <param name="body">The middle of the player.</param>
        /// <param name="isStanding">On the ground the chain gets longer and shorter as the player walks, up to its reach.</param>
        /// <param name="isReeling">Whether the chain is being pulled in.</param>
        public Vector2 Pull(Vector2 body, Vector2 velocity, float dt, bool isStanding, bool isReeling)
        {
            float distance = Vector2.Distance(body, Position);
            if (isStanding && !isReeling)
            {
                IsTaut = _wasReeling = _isClinging = false;
                Length = MathHelper.Clamp(distance, MinLength, Reach);
                // At its end it stops the player like a wall
                if (distance >= Reach && velocity.X * (body.X - Position.X) > 0f) velocity.X = 0f;
                return velocity;
            }

            // Still, or the chain and the block beside the player would push against each other
            _isClinging |= HasArrived && !isReeling;
            if (_isClinging)
            {
                IsTaut = true;
                return Vector2.Zero;
            }

            if (_wasReeling && !isReeling && distance > 0f)
            {
                // Stops where it is, instead of flying on towards the hook. What swings to the side stays
                Vector2 toHook = (Position - body) / distance;
                velocity -= toHook * Math.Max(0f, Vector2.Dot(velocity, toHook));
            }
            _wasReeling = isReeling;
            if (isReeling)
            {
                _lengthBefore = Length;
                Length = Math.Max(MinLength, Math.Min(Length, distance) - ReelSpeed * dt);
            }

            Vector2 away = body + velocity * dt - Position;
            IsTaut = away.Length() >= Length;
            if (!IsTaut) return velocity;

            // To the nearest place that the chain reaches, which turns the speed along the circle around the hook
            Vector2 pulled = (Position + Vector2.Normalize(away) * Length - body) / dt;
            return pulled.Length() > MaxPullSpeed ? Vector2.Normalize(pulled) * MaxPullSpeed : pulled;
        }

        /// <summary>Call after the player moved while the chain was pulled in: when a block was in the way, the chain stays longer.</summary>
        public void StopReeling(Vector2 body)
        {
            if (_isClinging) return;

            Length = MathHelper.Clamp(Vector2.Distance(body, Position), Length, Math.Max(Length, Reach));
            _isClinging = HasArrived && Length >= _lengthBefore;
        }
    }
}
