using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using System;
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
        /// <summary>Seconds between hits while touching lava, or a tile that hurts like cactus.</summary>
        private const float TileDamageInterval = 0.7f;
        private float _tileDamageTimer;
        private bool _immuneToContactDamage;
        private bool _immuneToLava;
        private int _hitboxWidth;
        private int _hitboxHeight;
        // From the corner of the hitbox to the corner of the sprite. The hitbox is centered at the bottom of the sprite
        private Vector2 _spriteOffset;
        // Remembered so the mob keeps facing the same way after stopping
        private bool _facingLeft;
        private Vector2 _hand;
        /// <summary>Seconds between the sounds it makes on its own.</summary>
        public const float MinIdleSoundInterval = 6f;
        public const float MaxIdleSoundInterval = 18f;
        private Sound? _jumpSound;
        private Sound? _idleSound;
        private Sound? _hurtSound;
        private Sound? _deathSound;
        private Sound? _fallSound;
        private float _idleSoundTimer;

        /// <summary>Raised when the mob makes a sound.</summary>
        public event Action<Mob, Sound> SoundMade;

        public string Name { get; private set; }

        /// <summary>The <see cref="ReferenceMob.Id"/> of its kind.</summary>
        public int ReferenceId { get; private set; }

        /// <summary>See <see cref="ReferenceMob.Family"/>.</summary>
        public MobFamily? Family { get; private set; }

        /// <summary>How strong it is for its kind, see <see cref="LevelRules"/>. Always 1 for critters.</summary>
        public int Level { get; private set; } = 1;

        /// <summary>Whether the player hurt it, and not only lava or cacti. Without it, its defeat gives no experience and does not count for achievements.</summary>
        public bool WasAttacked { get; private set; }

        public bool RetreatsAtDawn { get; private set; }

        /// <summary>See <see cref="ReferenceMob.DoorDamage"/>.</summary>
        public int DoorDamage { get; private set; }

        /// <summary>Seconds until it can hit a door again. Kept by <see cref="MobManager"/>.</summary>
        public float DoorCooldown { get; set; }

        /// <summary>What its hits give to the player, or null.</summary>
        public HitDebuff HitDebuff { get; private set; }

        /// <summary>See <see cref="ReferenceMob.Throw"/>.</summary>
        public MobThrow Throw { get; private set; }

        /// <summary>What a throw does before the difficulty, at the level of the mob.</summary>
        public int ThrowPower { get; private set; }

        /// <summary>What flies when it throws. Only for its looks and its name: it is not in Items.json.</summary>
        public Item ThrownItem { get; private set; }

        /// <summary>Seconds it stands still with the arm up before it lets go.</summary>
        public const float ThrowWindUp = 0.4f;

        /// <summary>Seconds until it can throw again.</summary>
        private float _throwCooldown;
        private float _windUpLeft;

        /// <summary>Whether it stands with the arm up, about to throw.</summary>
        public bool IsThrowing => _windUpLeft > 0;

        public bool CanThrow => Throw != null && !IsThrowing && _throwCooldown <= 0;

        /// <summary>Whether what it throws could reach its target now: near enough, and with no block in between. Only kept for those with a <see cref="MobThrow.KeepDistance"/>, by <see cref="MobManager"/>.</summary>
        public bool HasTargetInSight { get; set; }

        /// <summary>See <see cref="ReferenceMob.IsBoss"/>.</summary>
        public bool IsBoss { get; private set; }

        /// <summary>Where a boss last stood after getting somewhere, and the seconds since then. Kept by <see cref="MobManager"/>.</summary>
        public Vector2? ProgressPosition { get; set; }
        public float TimeWithoutProgress { get; set; }

        /// <summary>Where a boss was the last time it was stuck, or null. Kept by <see cref="MobManager"/>.</summary>
        public Vector2? StuckPosition { get; set; }

        /// <summary>See <see cref="ReferenceMob.Summon"/>.</summary>
        public MobSummon Summon { get; private set; }

        /// <summary>Seconds until it can call for help again. Kept by <see cref="MobManager"/>.</summary>
        public float SummonCooldown { get; set; }

        /// <summary>The mob that called this one to help it, or null.</summary>
        public Mob SummonedBy { get; set; }

        private Item _wornItem;

        protected override IEnumerable<Item> WornItems
        {
            get { if (_wornItem != null) yield return _wornItem; }
        }

        /// <summary>What it can leave when it is defeated. See <see cref="ReferenceMob.Drops"/>.</summary>
        public IReadOnlyList<MobDrop> Drops { get; private set; }

        /// <summary>Whether the mob is leaving the screen instead of chasing. Kept by <see cref="MobManager"/>.</summary>
        public bool IsRetreating { get; set; }

        /// <summary>Whether it hangs still from a ceiling, see <see cref="Fly.Roost"/>.</summary>
        public bool IsRoosting => Movement is Fly { IsRoosting: true };

        /// <summary>Seconds since the mob was last on screen. Kept by <see cref="MobManager"/>.</summary>
        public float OffScreenTime { get; set; }

        protected override int HitboxWidth => _hitboxWidth;
        protected override int HitboxHeight => _hitboxHeight;
        protected override bool HasHitbox => _hitboxWidth > 0;
        protected override bool IsFacingLeft => _facingLeft;
        protected override bool IsImmuneToContactDamage => _immuneToContactDamage;
        protected override bool IsImmuneToLava => _immuneToLava;

        /// <summary>See <see cref="ReferenceMob.ImmuneToLava"/>.</summary>
        public bool LivesInLava => _immuneToLava;

        public override void AddEffect(StatusEffect effect, float seconds)
        {
            if (_immuneToLava && effect == StatusEffect.Burning) return;
            base.AddEffect(effect, seconds);
        }

        /// <param name="content">Where the sprites are loaded from, or null to run without graphics.</param>
        /// <param name="level">Makes it stronger than its reference, which has the values of level 1.</param>
        public void Load(ContentManager content, Vector2 position, ReferenceMob reference, int level = 1)
        {
            // Load textures (Ideally these are SpriteSheets with multiple frames)
            var idleTexture = content?.Load<Texture2D>($"Entities/{reference.Name}/{reference.Name}");
            // Keep reference for base entity logic if needed, though AnimationManager handles drawing now
            Texture = idleTexture;

            _hitboxWidth = reference.HitboxWidth > 0 ? reference.HitboxWidth : idleTexture?.Width / reference.IdleFrames ?? 0;
            _hitboxHeight = reference.HitboxHeight > 0 ? reference.HitboxHeight : idleTexture?.Height ?? 0;
            Teleport(position);
            Name = reference.Name;
            ReferenceId = reference.Id;
            Family = reference.Family;
            RetreatsAtDawn = reference.RetreatsAtDawn;
            DoorDamage = reference.DoorDamage;
            Drops = reference.Drops;
            HitDebuff = reference.HitDebuff;
            Throw = reference.Throw;
            if (Throw != null)
            {
                ThrowPower = LevelRules.GetMobAttack(Throw.Damage, level);
                ThrownItem = new Item { Name = Throw.Name, AmmoType = Throw.AmmoType, Texture = content?.Load<Texture2D>($"Entities/{reference.Name}/{Throw.Name}") };
            }
            IsBoss = reference.IsBoss;
            Summon = reference.Summon;
            SummonCooldown = Summon?.Interval ?? 0f;
            _wornItem = reference.WornItem == null ? null : Global.ReferenceItems[reference.WornItemId];
            if (reference.HeldItem != null) _hand = new Vector2(reference.HeldItem.HandX, reference.HeldItem.HandY);
            MoveSpeed = reference.MoveSpeed;
            if (reference.JumpVelocity > 0) JumpVelocity = reference.JumpVelocity;
            _jumpSound = reference.JumpSound;
            _idleSound = reference.IdleSound;
            _hurtSound = reference.HurtSound;
            _deathSound = reference.DeathSound;
            _fallSound = reference.FallSound;
            // Anywhere in the interval, so that mobs that appear together don't sound together
            _idleSoundTimer = Random.Shared.NextSingle() * MaxIdleSoundInterval;
            WalkFrames = reference.WalkFrames;
            MobType = reference.MobType;
            Level = level;
            MaxHealth = LevelRules.GetMobHealth(reference.Health, level);
            Health = MaxHealth;
            AttackPower = LevelRules.GetMobAttack(reference.AttackPower, level);
            Defense = reference.Defense;
            _immuneToContactDamage = reference.ImmuneToContactDamage;
            _immuneToLava = reference.ImmuneToLava;
            Movement = reference.Movement switch
            {
                "Hop" => new Hop(reference.HopInterval),
                "Fly" => new Fly(),
                "Snail" => new Snail(),
                _ => new Walk(),
            };
            if (Movement is Snail)
            {
                CanFlip = false;
            }

            if (idleTexture == null) return;

            var idle = new Animation(idleTexture, reference.IdleFrames);
            _spriteOffset = new Vector2((_hitboxWidth - idle.FrameWidth) / 2, _hitboxHeight - idle.FrameHeight);
            _animations = new Dictionary<string, Animation>();
            _animations.Add("Idle", idle);
            if (WalkFrames > 1)
            {
                _animations.Add("Walk", new Animation(content.Load<Texture2D>($"Entities/{reference.Name}/Walk"), WalkFrames, reference.WalkFrameSpeed, isLooping: Movement is not Hop));
            }
            if (reference.DamageFrames > 0)
            {
                _animations.Add("Damage", new Animation(content.Load<Texture2D>($"Entities/{reference.Name}/Damage"), reference.DamageFrames, isLooping: false));
            }

            if (Throw != null)
            {
                _animations.Add("Throw", new Animation(content.Load<Texture2D>($"Entities/{reference.Name}/Throw"), 1));
            }

            _animationManager = new AnimationManager(_animations["Idle"]);
        }

        public override void Update(GameTime gameTime, Map.Map map)
        {
            // Only for this step, so that the end of an effect needs no undoing
            float ownSpeed = MoveSpeed;
            foreach (var effect in EffectRules) MoveSpeed *= effect.SpeedFactor;
            Movement.Move(gameTime, this, map);
            MoveSpeed = ownSpeed;
            base.Update(gameTime, map);
            TrackFall(map);
            UpdateHeldLight(map);
            UpdateEffects((float)gameTime.ElapsedGameTime.TotalSeconds, map);
            HurtByTiles(gameTime, map);
            UpdateIdleSound(gameTime);
            // It may still slide while it throws to the other side
            if (velocity.X != 0 && !IsThrowing) _facingLeft = velocity.X < 0;
            if (_animationManager != null) UpdateAnimation(gameTime);
        }

        /// <summary>Leaves the ground, with the sound of its jumps.</summary>
        public void Jump()
        {
            velocity.Y = -JumpVelocity;
            IsOnSolidBlock = false;
            if (_jumpSound is Sound sound) SoundMade?.Invoke(this, sound);
        }

        /// <summary>Raises the arm to throw at a target. <see cref="UpdateThrow"/> tells when it lets go.</summary>
        public void StartThrow(Entity target)
        {
            _windUpLeft = ThrowWindUp;
            _throwCooldown = Throw.Interval;
            _facingLeft = target.GetRectangle().Center.X < GetRectangle().Center.X;
        }

        /// <returns>Whether it lets go now of what it was about to throw.</returns>
        public bool UpdateThrow(float dt)
        {
            if (_throwCooldown > 0) _throwCooldown -= dt;
            if (!IsThrowing) return false;

            _windUpLeft -= dt;
            if (IsThrowing) return false;

            if (Throw.Sound is Sound sound) SoundMade?.Invoke(this, sound);
            return true;
        }

        /// <summary>Falls are only heard. They don't hurt mobs.</summary>
        protected override void OnFell(float height)
        {
            if (_fallSound is Sound sound) SoundMade?.Invoke(this, sound);
        }

        private void UpdateIdleSound(GameTime gameTime)
        {
            if (_idleSound is not Sound sound) return;

            _idleSoundTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (_idleSoundTimer > 0) return;

            _idleSoundTimer = MathHelper.Lerp(MinIdleSoundInterval, MaxIdleSoundInterval, Random.Shared.NextSingle());
            SoundMade?.Invoke(this, sound);
        }

        private void HurtByTiles(GameTime gameTime, Map.Map map)
        {
            if (_tileDamageTimer > 0) _tileDamageTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (_tileDamageTimer > 0) return;

            int damage = GetDamageFromTiles(map);
            if (damage == 0) return;
            _tileDamageTimer = TileDamageInterval;
            LoseHealth(damage, Vector2.Zero);
        }

        protected override void HurtByEffects(int damage) => LoseHealth(damage, Vector2.Zero);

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
            else if (IsThrowing)
            {
                _animationManager.Play(_animations["Throw"]);
            }
            else
            {
                // Mobs that hop still slide a bit after landing, but only the air counts as moving
                // Those that fly never stop flapping
                bool isMoving = Movement switch
                {
                    Hop => !IsOnSolidBlock,
                    Fly => !IsRoosting,
                    _ => velocity.X != 0,
                };
                if (isMoving)
                    _animationManager.Play(_animations.ContainsKey("Walk") ? _animations["Walk"] : _animations["Idle"]);
                else
                    _animationManager.Play(_animations["Idle"]);
            }

            _animationManager.Update(gameTime);
            _animationManager.Position = position + _spriteOffset + (Origin != Vector2.Zero ? new Vector2(rectangle.Width / 2f, rectangle.Height / 2f) : Vector2.Zero);
        }

        public override void Draw(SpriteBatch spriteBatch, Color light)
        {
            light = ApplyTint(light);
            // Behind the body, so the hand covers the handle
            DrawHeldItem(spriteBatch, light);
            base.Draw(spriteBatch, light);
        }

        private void DrawHeldItem(SpriteBatch spriteBatch, Color light)
        {
            if (HeldItem?.Texture == null || _animationManager == null) return;

            var texture = HeldItem.GetTexture(IsHeldLightOut);
            Vector2 hand = _hand;
            Vector2 grip = new Vector2(HeldItem.GripX, HeldItem.GripY);
            var effects = SpriteEffects.None;
            if (CanFlip && IsFacingLeft)
            {
                effects = SpriteEffects.FlipHorizontally;
                hand.X = _animationManager.CurrentAnimation.FrameWidth - hand.X;
                grip.X = texture.Width - grip.X;
            }
            // Lights glow on their own, like the placed ones
            spriteBatch.Draw(texture, DrawPosition + _spriteOffset + hand, null, HeldItem.IsLightSource && !IsHeldLightOut ? Color.White : light, 0f, grip, 1f, effects, 0f);
        }

        /// <summary>For the attacks of the player. What it touches hurts it on its own.</summary>
        public override void TakeDamage(int damage, Vector2 knockback)
        {
            WasAttacked = true;
            LoseHealth(damage, knockback);
        }

        private void LoseHealth(int damage, Vector2 knockback)
        {
            base.TakeDamage(damage, knockback);
            _damageTimer = DamageAnimationDuration;
            if ((Health <= 0 ? _deathSound ?? _hurtSound : _hurtSound) is Sound sound) SoundMade?.Invoke(this, sound);
        }
    }
}
