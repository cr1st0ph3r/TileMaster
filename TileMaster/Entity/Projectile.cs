using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using TileMaster.Entity.Enums;
using TileMaster.Helper;
using TileMaster.Manager;
using TileMaster.Model;

namespace TileMaster.Entity
{
    public class Projectile : Entity
    {
        /// <summary>Size of the hitbox when the texture is missing.</summary>
        private const int DefaultSize = 4;
        /// <summary>How long it stays in the block it hit, in seconds, if its item has <see cref="Item.SticksToBlocks"/>.</summary>
        public const float StuckTime = 30f;
        /// <summary>The last part of <see cref="StuckTime"/>, in which it disappears little by little.</summary>
        private const float FadeTime = 1f;
        /// <summary>The part of its length that is hidden inside the block it is stuck in.</summary>
        private const float BuriedFraction = 0.25f;

        public Item AmmunitionItem { get; private set; }
        /// <summary>What shot it, or null if it was not a weapon that takes ammunition. Its <see cref="Item.HitDebuff"/> and <see cref="Item.Trail"/> also count, whatever the ammunition is.</summary>
        public Item Weapon { get; init; }
        /// <summary>The particles it leaves on its path, or null for none. Those of the weapon replace those of the ammunition.</summary>
        public Trail Trail => Weapon?.Trail ?? AmmunitionItem.Trail;
        public bool IsActive { get; set; } = true;
        /// <summary>Whether it hit a block and stays there. It doesn't move or hurt anymore.</summary>
        public bool IsStuck { get; private set; }
        public float DistanceTraveled { get; private set; }
        public float MaxDistance { get; private set; }
        /// <summary>What it does to any mob. What <see cref="Bonuses"/> has for the mob is added to it.</summary>
        public int Damage { get; set; }
        /// <summary>What it does to <see cref="TargetPlayer"/>, if that is not the same as <see cref="Damage"/>.</summary>
        public int? PlayerDamage { get; init; }
        /// <summary>Which of the <see cref="Bonuses"/> count for it.</summary>
        public CombatStyle Style { get; init; } = CombatStyle.Ranged;
        /// <summary>Those of who shot it at that moment, of the weapon and of the ammunition.</summary>
        public Bonuses Bonuses { get; init; } = new Bonuses();
        public float Knockback { get; set; }
        /// <summary>Decides whether a hit gives the <see cref="Item.HitDebuff"/> of its item and of its <see cref="Weapon"/>.</summary>
        public Random Random { get; init; } = Random.Shared;
        /// <summary>The mobs it can hit. The list can change while it flies.</summary>
        public IReadOnlyList<Mob> Targets { get; init; } = Array.Empty<Mob>();

        /// <summary>The player who shot it, or null. The rest of what the hits of their attacks do is up to them, see <see cref="Player.FinishHit"/>.</summary>
        public Player Shooter { get; init; }

        /// <summary>Whether a trap shot it. The player gets no experience for the mobs it kills.</summary>
        public bool IsFromTrap { get; init; }

        /// <summary>Whether it goes on through mobs and the player, and hurts each of them once. Blocks still stop it.</summary>
        public bool Pierces { get; init; }
        /// <summary>Those it already went through.</summary>
        private readonly HashSet<Entity> _pierced = new HashSet<Entity>();

        /// <summary>The player it can hit, for those thrown by mobs or shot by traps, or null.</summary>
        public Player TargetPlayer { get; init; }

        /// <summary>It hit a block, a mob or the player. Not raised when it only flew too far.</summary>
        public event Action Hit;

        private float _stuckTimeLeft;
        /// <summary>Where the hitbox would be one step further, inside the block that holds it.</summary>
        private Rectangle _stuckIn;

        public Projectile(Item ammoItem, Vector2 startPosition, Vector2 initialVelocity, float maxDistance, int damage, float knockback)
        {
            AmmunitionItem = ammoItem;
            Teleport(startPosition);
            this.velocity = initialVelocity;
            this.MaxDistance = maxDistance;
            this.Damage = damage;
            this.Knockback = knockback;

            Texture = ammoItem.Texture;
            rectangle = GetHitboxAt(position);
        }

        // As wide as the shaft of an arrow and not as long: the hitbox doesn't turn with the texture, and a long one
        // would hit the wall at the side when shooting up or down next to it
        private Rectangle GetHitboxAt(Vector2 position)
        {
            int size = Texture != null ? Math.Min(Texture.Width, Texture.Height) : DefaultSize;
            return new Rectangle((int)position.X, (int)position.Y, size, size);
        }

        /// <summary>Spells shine on their own. Their book is not a light source, or it would shine in the hand.</summary>
        private bool Shines => AmmunitionItem.IsLightSource || AmmunitionItem.ManaCost > 0;

        /// <summary>The light it gives, or null when it doesn't shine.</summary>
        public override LightSource? GetLight()
        {
            if (!IsActive || !Shines) return null;
            return new LightSource(rectangle.Center.X / Global.TileSize, rectangle.Center.Y / Global.TileSize, AmmunitionItem);
        }

        public override void Update(GameTime gameTime, Map.Map map)
        {
            if (!IsActive) return;

            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (IsStuck)
            {
                _stuckTimeLeft -= dt;
                if (_stuckTimeLeft <= 0f) IsActive = false;
                return;
            }

            // Apply gravity if affected
            if (AmmunitionItem.AffectedByGravity)
            {
                velocity.Y += Gravity * dt;
            }

            // Update rotation based on velocity
            if (velocity.LengthSquared() > 0.001f)
            {
                Rotation = (float)Math.Atan2(velocity.Y, velocity.X);
            }

            // Movement
            Vector2 start = position;
            Vector2 movement = velocity * dt;
            // One pixel at a time, to stop right at what it hits first
            int steps = Math.Max(1, (int)Math.Ceiling(movement.Length()));
            for (int i = 1; i <= steps; i++)
            {
                Vector2 next = start + movement * i / steps;
                Rectangle nextRectangle = GetHitboxAt(next);

                if (IsHittingBlock(nextRectangle, map))
                {
                    if (AmmunitionItem.SticksToBlocks)
                    {
                        IsStuck = true;
                        _stuckIn = nextRectangle;
                        _stuckTimeLeft = StuckTime;
                        velocity = Vector2.Zero;
                    }
                    else
                    {
                        IsActive = false;
                    }
                    Hit?.Invoke();
                    return;
                }

                position = next;
                rectangle = nextRectangle;
                if (TryHitMob(map) || TryHitPlayer(map))
                {
                    Hit?.Invoke();
                    if (Pierces) continue;
                    IsActive = false;
                    return;
                }
            }

            DistanceTraveled += movement.Length();
            if (DistanceTraveled >= MaxDistance)
            {
                IsActive = false;
                return;
            }

            // Boundary check
            CheckBoundaries(map);
            
            // If CheckBoundaries snapped us, it might mean we hit something or went out of bounds
            if (position.Y >= ((map.TilesHigh - 2) * Global.TileSize) - 11)
            {
                IsActive = false;
            }
        }

        /// <summary>
        /// Whether it is stuck and becomes an item again now: the player is near and has room for it, or the block that held it is gone.
        /// </summary>
        public bool CanBeCollected(Player player, Map.Map map)
        {
            if (!IsActive || !IsStuck) return false;
            if (!IsHittingBlock(_stuckIn, map, unloaded: true)) return true;

            return PickupManager.IsNear(player, rectangle) && player.GetRoomFor(AmmunitionItem) > 0;
        }

        /// <summary>It also breaks on a player that nothing can hurt right now.</summary>
        private bool TryHitPlayer(Map.Map map)
        {
            if (TargetPlayer == null || TargetPlayer.Health <= 0 || !rectangle.Intersects(TargetPlayer.GetRectangle())) return false;

            if (Pierces && !_pierced.Add(TargetPlayer)) return false;

            // While nothing can hurt the player, it gives no debuff either
            bool hurts = !TargetPlayer.IsImmune;
            TargetPlayer.TakeDamage(PlayerDamage ?? Damage, GetKnockback(TargetPlayer));
            if (hurts) ApplyDebuffs(TargetPlayer, map);
            return true;
        }

        /// <summary>Gives the debuffs of the ammunition and of the weapon. If both have the same one, only that of the ammunition, so its chance doesn't grow.</summary>
        private void ApplyDebuffs(Entity target, Map.Map map)
        {
            AmmunitionItem.HitDebuff?.Apply(target, map, Random);
            if (Weapon?.HitDebuff is HitDebuff debuff && debuff.Type != AmmunitionItem.HitDebuff?.Type) debuff.Apply(target, map, Random);
        }

        /// <summary>Repelled horizontally with a slight upward pop.</summary>
        private Vector2 GetKnockback(Entity target)
        {
            Vector2 direction = new Vector2(Math.Sign(velocity.X), -0.4f);
            if (direction.X == 0) direction.X = (position.X < target.GetPosition().X) ? 1 : -1;
            direction.Normalize();
            return direction * Knockback * 150f; // Scaling knockback
        }

        private bool TryHitMob(Map.Map map)
        {
            foreach (var mob in Targets)
            {
                if (rectangle.Intersects(mob.GetRectangle()))
                {
                    if (Pierces && !_pierced.Add(mob)) continue;

                    int damage = Bonuses.GetDamage(Damage, Style, mob);
                    bool wasAlive = mob.Health > 0;
                    if (IsFromTrap) mob.TakeTrapDamage(damage, GetKnockback(mob));
                    else mob.TakeDamage(damage, GetKnockback(mob));
                    Shooter?.FinishHit(mob, wasAlive, Bonuses, map, Random);
                    ApplyDebuffs(mob, map);
                    return true;
                }
            }
            return false;
        }

        /// <summary>Whether a rectangle, in world pixels, overlaps a block. Only the filled half of slopes counts.</summary>
        /// <param name="unloaded">What to answer where the map is not loaded, because the player is far away.</param>
        internal static bool IsHittingBlock(Rectangle rect, Map.Map map, bool unloaded = false)
        {
            int left = MathHelper.Clamp(rect.Left / Global.TileSize, 0, map.TilesWide - 1);
            int right = MathHelper.Clamp((rect.Right - 1) / Global.TileSize, 0, map.TilesWide - 1);
            int top = MathHelper.Clamp(rect.Top / Global.TileSize, 0, map.TilesHigh - 1);
            int bottom = MathHelper.Clamp((rect.Bottom - 1) / Global.TileSize, 0, map.TilesHigh - 1);

            for (int y = top; y <= bottom; y++)
            {
                for (int x = left; x <= right; x++)
                {
                    var tile = map.GetTileAt(x, y);
                    if (tile == null && unloaded) return true;
                    if (tile == null || !tile.IsOccupied) continue;
                    if (!tile.IsSlope || SlopeCollisionHelper.IsRectangleInsideSlope(rect, x, y, tile.SlopeRotation)) return true;
                }
            }
            return false;
        }

        public override void Draw(SpriteBatch spriteBatch, Color light)
        {
            if (!IsActive) return;

            if (Texture != null)
            {
                // Lights glow on their own, like the placed ones
                if (Shines) light = Color.White;
                if (IsStuck) light *= MathHelper.Clamp(_stuckTimeLeft / FadeTime, 0f, 1f);

                // The texture points right: its right end is the one inside the block
                int buried = IsStuck ? (int)(Texture.Width * BuriedFraction) : 0;
                var visiblePart = new Rectangle(0, 0, Texture.Width - buried, Texture.Height);

                // Draw with rotation around center
                Vector2 origin = new Vector2(Texture.Width / 2f, Texture.Height / 2f);
                // The hitbox is at the center of the texture
                spriteBatch.Draw(Texture, DrawPosition + new Vector2(rectangle.Width, rectangle.Height) / 2f, visiblePart, light, Rotation, origin, 1f, SpriteEffects.None, 0f);
            }
        }
    }
}
