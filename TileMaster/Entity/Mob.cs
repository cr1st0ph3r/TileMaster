using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;
using TileMaster.Entity.Enums;
using TileMaster.Entity.MobMovement;
using TileMaster.Manager;
using TileMaster.Model;

namespace TileMaster.Entity
{
    public class Mob : Entity
    {
        private Dictionary<string, Animation> _animations;
        public Entity Target { get; set; }
        public Movement Movement { get; set; }
        public MobType MobType { get; set; }
        public int WalkFrames { get; set; }
        public int DamageFrames { get; set; }
        private float _damageTimer;
        private const float DamageAnimationDuration = 0.5f; // half a second animation
        private int _hitboxWidth;
        private int _hitboxHeight;
        // From the corner of the hitbox to the corner of the sprite. The hitbox is centered at the bottom of the sprite
        private Vector2 _spriteOffset;
        // Remembered so the mob keeps facing the same way after stopping
        private bool _facingLeft;
        private Vector2 _hand;

        // Where items are held, as a fraction of their texture size: the lower part of the handle
        private static readonly Vector2 HeldItemGrip = new Vector2(3 / 16f, 12 / 16f);

        /// <summary>The item in its hand, or null. Given by <see cref="MobManager"/> when the mob spawns.</summary>
        public Item HeldItem { get; set; }

        public string Name { get; private set; }

        public bool RetreatsAtDawn { get; private set; }

        /// <summary>Whether the mob is leaving the screen instead of chasing. Kept by <see cref="MobManager"/>.</summary>
        public bool IsRetreating { get; set; }

        /// <summary>Seconds since the mob was last on screen. Kept by <see cref="MobManager"/>.</summary>
        public float OffScreenTime { get; set; }

        protected override int HitboxWidth => _hitboxWidth;
        protected override int HitboxHeight => _hitboxHeight;
        protected override bool HasHitbox => _hitboxWidth > 0;
        protected override bool IsFacingLeft => _facingLeft;

        /// <param name="content">Where the sprites are loaded from, or null to run without graphics.</param>
        public void Load(ContentManager content, Vector2 position, ReferenceMob reference)
        {
            // Load textures (Ideally these are SpriteSheets with multiple frames)
            var idleTexture = content?.Load<Texture2D>($"Entities/{reference.Name}/{reference.Name}");
            // Keep reference for base entity logic if needed, though AnimationManager handles drawing now
            Texture = idleTexture;

            _hitboxWidth = reference.HitboxWidth > 0 ? reference.HitboxWidth : idleTexture?.Width ?? 0;
            _hitboxHeight = reference.HitboxHeight > 0 ? reference.HitboxHeight : idleTexture?.Height ?? 0;
            SetPosition(position);
            Name = reference.Name;
            RetreatsAtDawn = reference.RetreatsAtDawn;
            if (reference.HeldItem != null) _hand = new Vector2(reference.HeldItem.HandX, reference.HeldItem.HandY);
            MoveSpeed = reference.MoveSpeed;
            WalkFrames = reference.WalkFrames;
            MobType = reference.MobType;
Health = reference.Health;
            MaxHealth = reference.Health;
            AttackPower = reference.AttackPower;
            Defense = reference.Defense;
            Movement = reference.Movement switch
            {
                "Hop" => new Hop(),
                "Fly" => new Fly(),
                "Snail" => new Snail(),
                _ => new Walk(),
            };
            if (Movement is Snail)
            {
                CanFlip = false;
            }

            if (idleTexture == null) return;

            _spriteOffset = new Vector2((_hitboxWidth - idleTexture.Width) / 2, _hitboxHeight - idleTexture.Height);
            _animations = new Dictionary<string, Animation>();
            _animations.Add("Idle", new Animation(idleTexture, 1)); // Assuming 1 frame for now
            if (WalkFrames > 1)
            {
                _animations.Add("Walk", new Animation(content.Load<Texture2D>($"Entities/{reference.Name}/Walk"), WalkFrames, reference.WalkFrameSpeed));
            }
            if (reference.DamageFrames > 0)
            {
                _animations.Add("Damage", new Animation(content.Load<Texture2D>($"Entities/{reference.Name}/Damage"), reference.DamageFrames, isLooping: false));
            }

            _animationManager = new AnimationManager(_animations["Idle"]);
        }

        public override void Update(GameTime gameTime, Map.Map map)
        {
            if (Game._state == GameState.Running)
            {
                Movement.Move(gameTime, this, map);
                base.Update(gameTime, map);
            }
            if (velocity.X != 0) _facingLeft = velocity.X < 0;
            if (_animationManager != null) UpdateAnimation(gameTime);
        }

        private void UpdateAnimation(GameTime gameTime)
        {
            if (_damageTimer > 0)
            {
                _damageTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
                if (_animations.ContainsKey("Damage"))
                {
                    _animationManager.Play(_animations["Damage"]);
                }
            }
            else
            {
                if (velocity.X != 0)
                    _animationManager.Play(_animations.ContainsKey("Walk") ? _animations["Walk"] : _animations["Idle"]);
                else
                    _animationManager.Play(_animations["Idle"]);
            }

            _animationManager.Update(gameTime);
            _animationManager.Position = position + _spriteOffset + (Origin != Vector2.Zero ? new Vector2(rectangle.Width / 2f, rectangle.Height / 2f) : Vector2.Zero);
        }

        /// <summary>The light of the held item, or null when it gives none.</summary>
        public LightSource? GetLight()
        {
            if (HeldItem == null || !HeldItem.IsLightSource) return null;

            // At head height inside the hitbox, not at the hand: the hand reaches into walls, and would light their other side
            return new LightSource(rectangle.Center.X / Global.TileSize, (rectangle.Top + rectangle.Height / 4) / Global.TileSize, HeldItem);
        }

        public override void Draw(SpriteBatch spriteBatch, Color light)
        {
            // Behind the body, so the hand covers the handle
            DrawHeldItem(spriteBatch, light);
            base.Draw(spriteBatch, light);
        }

        private void DrawHeldItem(SpriteBatch spriteBatch, Color light)
        {
            if (HeldItem?.Texture == null || _animationManager == null) return;

            var texture = HeldItem.Texture;
            Vector2 hand = _hand;
            Vector2 grip = HeldItemGrip * new Vector2(texture.Width, texture.Height);
            var effects = SpriteEffects.None;
            if (CanFlip && IsFacingLeft)
            {
                effects = SpriteEffects.FlipHorizontally;
                hand.X = _animationManager.CurrentAnimation.FrameWidth - hand.X;
                grip.X = texture.Width - grip.X;
            }
            // Lights glow on their own, like the placed ones
            spriteBatch.Draw(texture, position + _spriteOffset + hand, null, HeldItem.IsLightSource ? Color.White : light, 0f, grip, 1f, effects, 0f);
        }

        public override void TakeDamage(int damage, Vector2 knockback)
        {
            base.TakeDamage(damage, knockback);
            _damageTimer = DamageAnimationDuration;
        }

        public void DrawHealthDisplay(SpriteBatch spriteBatch, SpriteFont font, Vector2 worldPosition)
        {
            string healthText = $"{Health}/{MaxHealth}";
            Vector2 textSize = font.MeasureString(healthText);
            float centerX = worldPosition.X + (GetRectangle().Width / 2f) - (textSize.X / 2f);
            Vector2 textPosition = new Vector2(centerX, worldPosition.Y + GetRectangle().Height + 5);
            
            // Use existing text rendering pattern with shadow
            spriteBatch.DrawString(font, healthText, textPosition, Color.Black);
            spriteBatch.DrawString(font, healthText, textPosition + Vector2.One, Color.Red);
        }
    }
}
