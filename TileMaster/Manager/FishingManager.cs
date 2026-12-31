using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Map;
using TileMaster.Model;

namespace TileMaster.Manager
{
    /// <summary>What the line of the player is doing.</summary>
    public enum FishingState
    {
        /// <summary>There is no line out.</summary>
        None,
        Flying,
        /// <summary>It fell on the ground, where nothing bites.</summary>
        Ashore,
        Floating,
        /// <summary>Something bit, and is caught if the line is pulled in now.</summary>
        Biting,
        /// <summary>It was pulled in and flies back to the player, with what is on it.</summary>
        Reeling
    }

    /// <summary>
    /// The fishing line of the player. The first use of a rod casts it and the next one pulls it in, which takes a moment. While its float is in the water,
    /// something bites now and then: how often depends on the bait and on how much water there is, and what it is also on the biome and
    /// the depth, see <see cref="FishingRules"/>. It is not saved.
    /// </summary>
    public class FishingManager
    {
        /// <summary>How long the line is, in tiles.</summary>
        public const int LineTiles = 30;

        /// <summary>In pixels per second. Gets about 12 tiles far on flat ground.</summary>
        private const float CastSpeed = 450f;
        private const float MaxFallSpeed = 900f;
        /// <summary>How fast the float gets to the surface from below, in pixels per second.</summary>
        private const float RiseSpeed = 90f;
        /// <summary>Of the float, in pixels.</summary>
        private const int Size = 4;
        private const float HintTime = 2.5f;

        private readonly Map.Map _map;
        private readonly Player _player;
        private readonly Random _random;

        private Vector2 _velocity;
        /// <summary>Seconds until something may bite, or until what bit is gone.</summary>
        private float _timer;
        private FishingCatch _hooked;

        // The way back: where it began, how high it goes over the straight line, and the time it takes
        private Vector2 _reelStart;
        private float _reelHeight;
        private float _reelTime;
        private float _reelDuration;
        private const float ReelSpeed = 550f;
        private const float MinReelSeconds = 0.3f;
        private const float MaxReelSeconds = 0.65f;
        /// <summary>As a part of the distance, from the one that looks best to those that are tried when there are blocks in the way.</summary>
        private static readonly float[] ReelHeights = { 0.35f, 0.6f, 0.15f, 0f };

        public FishingState State { get; private set; }

        /// <summary>The middle of the float now and before the last step, in world pixels. Only while the line is out.</summary>
        public Vector2 Position { get; private set; }
        public Vector2 PreviousPosition { get; private set; }

        /// <summary>What flies to the player on the line, or null for nothing, and how many of them.</summary>
        public Item Caught => State == FishingState.Reeling && _hooked != null ? Global.ReferenceItems[_hooked.ItemId] : null;
        public int CaughtQuantity { get; private set; }
        /// <summary>Seconds since the line was pulled in.</summary>
        public float ReelTime => _reelTime;

        /// <summary>Raised when the float falls into the water, or is pulled out of it, with where, in world pixels.</summary>
        public event Action<Vector2> Splashed;

        /// <summary>Raised when something bites, with where, in world pixels.</summary>
        public event Action<Vector2> Bitten;

        public FishingManager(Map.Map map, Player player, Random random = null)
        {
            _map = map;
            _player = player;
            _random = random ?? Random.Shared;
        }

        /// <summary>Casts the line towards a place, in world pixels, or pulls it in if it is out.</summary>
        public void Use(Item rod, Vector2 target)
        {
            if (State == FishingState.Reeling) return;
            if (State != FishingState.None) PullIn();
            else Cast(rod, target);
        }

        private void Cast(Item rod, Vector2 target)
        {
            if (FindBait() == null)
            {
                Hint("You need bait to fish. Catch snails and bugs with a bug net.");
                return;
            }

            _player.Swing(rod, target);
            Position = PreviousPosition = GetCenter();
            Vector2 direction = target - Position;
            // To the right if the target is the player
            _velocity = (direction != Vector2.Zero ? Vector2.Normalize(direction) : Vector2.UnitX) * CastSpeed;
            State = FishingState.Flying;
            _player.LineEnd = Position;
        }

        /// <summary>Takes the line out of the water, with what is on it. It flies back to the player in an arc, like it was cast.</summary>
        private void PullIn()
        {
            if (State != FishingState.Biting) _hooked = null;
            if (State is FishingState.Floating or FishingState.Biting) Splashed?.Invoke(Position);
            CaughtQuantity = _hooked != null && Global.ReferenceItems[_hooked.ItemId].IsFish && Happens(_player.ActiveBonuses.DoubleCatchChance) ? 2 : 1;

            State = FishingState.Reeling;
            _reelStart = Position;
            _reelTime = 0f;
            float distance = Vector2.Distance(Position, GetCenter());
            _reelDuration = Math.Clamp(distance / ReelSpeed, MinReelSeconds, MaxReelSeconds);
            _reelHeight = distance * ReelHeights.FirstOrDefault(height => IsReelFree(distance * height), ReelHeights[0]);
            _player.PullRod(_player.HeldItem, Position);
        }

        /// <summary>Along the arc to where the player is by now.</summary>
        private Vector2 GetReelPosition(float part, float height) =>
            Vector2.Lerp(_reelStart, GetCenter(), part) - new Vector2(0f, 4f * height * part * (1f - part));

        private bool IsReelFree(float height)
        {
            const int Steps = 24;
            return Enumerable.Range(1, Steps - 1).All(i =>
            {
                Vector2 place = GetReelPosition(i / (float)Steps, height);
                return !Projectile.IsHittingBlock(new Rectangle((int)place.X - Size / 2, (int)place.Y - Size / 2, Size, Size), _map, unloaded: true);
            });
        }

        private void Reel(float dt)
        {
            _reelTime += dt;
            Position = GetReelPosition(Math.Min(1f, _reelTime / _reelDuration), _reelHeight);
            _player.LineEnd = Position;
            if (_reelTime >= _reelDuration) End();
        }

        /// <summary>Takes the line away at once. The player still gets what was already pulled out of the water.</summary>
        public void End()
        {
            var caught = Caught;
            int experience = _hooked?.Experience ?? 0;
            State = FishingState.None;
            _hooked = null;
            _player.LineEnd = null;
            if (caught == null) return;

            // It goes to the inventory from there, or falls if there is no room
            _map.pickups.Spawn(GetCenter(), caught, CaughtQuantity, _player);
            _player.Practise(SkillTree.Fishing, experience);
        }

        public void Update(GameTime step)
        {
            if (State == FishingState.None) return;
            // Another item was selected
            if (_player.HeldItem?.IsFishingRod != true || _player.Health <= 0)
            {
                End();
                return;
            }

            float dt = (float)step.ElapsedGameTime.TotalSeconds;
            PreviousPosition = Position;
            if (State == FishingState.Reeling)
            {
                Reel(dt);
                return;
            }
            if (State is FishingState.Flying or FishingState.Ashore) Fly(dt);
            else Float(dt);
            if (State is FishingState.None or FishingState.Reeling) return;

            if (Vector2.Distance(Position, GetCenter()) > LineTiles * Global.TileSize)
            {
                Hint("The line is not long enough.");
                PullIn();
                return;
            }
            _player.LineEnd = Position;
        }

        /// <summary>One pixel at a time, to stop right at what it touches first.</summary>
        private void Fly(float dt)
        {
            _velocity.Y = Math.Min(_velocity.Y + Entity.Entity.Gravity * dt, MaxFallSpeed);
            Vector2 movement = _velocity * dt;
            int steps = Math.Max(1, (int)MathF.Ceiling(movement.Length()));
            Vector2 pixel = movement / steps;
            State = FishingState.Flying;
            for (int i = 0; i < steps; i++)
            {
                if (pixel.X != 0f && !TryMove(new Vector2(pixel.X, 0f))) _velocity.X = pixel.X = 0f;
                if (pixel.Y != 0f && !TryMove(new Vector2(0f, pixel.Y)))
                {
                    if (pixel.Y > 0f)
                    {
                        State = FishingState.Ashore;
                        _velocity.X = pixel.X = 0f;
                    }
                    _velocity.Y = pixel.Y = 0f;
                }

                // Only while it falls, so that a player who stands in the water can cast it out of there
                var tile = GetTile();
                if (_velocity.Y < 0f || tile == null || tile.Water == 0 || Position.Y < GetSurface(tile)) continue;
                if (tile.IsLava)
                {
                    Hint("The lava burns the line.");
                    End();
                    return;
                }
                Land(tile);
                return;
            }
        }

        private bool TryMove(Vector2 movement)
        {
            Vector2 next = Position + movement;
            var bounds = new Rectangle((int)next.X - Size / 2, (int)next.Y - Size / 2, Size, Size);
            if (Projectile.IsHittingBlock(bounds, _map, unloaded: true)) return false;
            Position = next;
            return true;
        }

        private void Land(CollisionTile tile)
        {
            State = FishingState.Floating;
            _velocity = Vector2.Zero;
            Wait();
            Splashed?.Invoke(Position);

            if (_map.water.GetVolume(tile, FishingRules.MinWater) < FishingRules.MinWater) Hint("There is too little water here for fish.");
            else if (!FishingRules.HasFish(Global.FishingCatches, GetBiome(tile), _map.GetLayer(tile.Y))) Hint("Nothing seems to live in this water.");
        }

        private void Float(float dt)
        {
            var tile = GetTile();
            if (tile == null || tile.Water == 0 || tile.IsLava)
            {
                // The water is gone
                _hooked = null;
                State = FishingState.Flying;
                return;
            }
            float way = GetSurface(tile) - Position.Y;
            Position += new Vector2(0f, Math.Clamp(way, -RiseSpeed * dt, RiseSpeed * dt));

            _timer -= dt;
            if (_timer > 0f) return;

            if (State == FishingState.Biting)
            {
                _hooked = null;
                State = FishingState.Floating;
                Wait();
                if (HasBaitLeft()) Hint("It got away.");
                return;
            }
            Wait();
            if (HasBaitLeft()) TryBite(tile);
        }

        private void TryBite(CollisionTile tile)
        {
            var bait = FindBait();
            int power = Math.Clamp(bait.BaitPower + _player.ActiveBonuses.FishingPower, 0, 100);
            int water = _map.water.GetVolume(tile, FishingRules.MaxWater);
            if (_random.NextDouble() >= FishingRules.GetBiteChance(power, water)) return;

            var bite = FishingRules.Pick(Global.FishingCatches, GetBiome(tile), _map.GetLayer(tile.Y), water, power, _random);
            if (bite == null) return;

            // It eats the bait, whether it is caught or not, unless a bonus saves it
            if (!Happens(_player.ActiveBonuses.BaitSaving)) _player.ConsumeItem(bait.Id, 1);
            _hooked = bite;
            State = FishingState.Biting;
            _timer = FishingRules.BiteSeconds;
            Bitten?.Invoke(Position);
        }

        private bool Happens(float chance) => chance > 0f && _random.NextDouble() < chance;

        private void Wait() => _timer = MathHelper.Lerp(FishingRules.MinWait, FishingRules.MaxWait, (float)_random.NextDouble());

        /// <summary>Pulls the line in if there is nothing to put on it anymore.</summary>
        private bool HasBaitLeft()
        {
            if (FindBait() != null) return true;
            Hint("You are out of bait.");
            PullIn();
            return false;
        }

        /// <summary>The bait that is used next, or null: the first one in the action bar, then in the inventory, like ammunition.</summary>
        private Item FindBait() =>
            Enumerable.Range(0, Player.ActionBarSlots).Select(i => _player.ActionBar.GetValueOrDefault(i))
                .Concat(Enumerable.Range(0, Player.InventorySlots).Select(i => _player.Inventory.GetValueOrDefault(i)))
                .FirstOrDefault(stack => stack?.Item?.BaitPower > 0 && stack.Quantity > 0)?.Item;

        private CollisionTile GetTile() => _map.GetTileAt((int)Position.X / Global.TileSize, (int)Position.Y / Global.TileSize);

        private Biome? GetBiome(CollisionTile tile) => BiomeFinder.GetBiome(_map, tile.X, tile.Y);

        /// <summary>The height of the water in a tile, in world pixels. Above the tile if there is more water over it.</summary>
        private float GetSurface(CollisionTile tile)
        {
            var above = _map.GetTileAt(tile.X, tile.Y - 1);
            if (above?.Water > 0) return tile.Y * Global.TileSize - 1;
            // Inside of the tile, also when it is nearly empty
            return (tile.Y + 1) * Global.TileSize - Math.Max(1, WaterRenderer.GetDepth(tile, above));
        }

        private Vector2 GetCenter() => _player.GetPosition() + _player.GetRectangle().Size.ToVector2() / 2f;

        private void Hint(string message) => _map.Notify(message, Color.Yellow, HintTime);
    }
}
