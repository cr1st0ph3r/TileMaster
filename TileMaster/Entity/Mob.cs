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

        /// <summary>See <see cref="ReferenceMob.WalkSound"/>.</summary>
        public Sound? WalkSound { get; private set; }

        /// <summary>Horizontal speed, in pixels per second, under which it is only coming to a stop.</summary>
        private const float MinWalkSpeed = 10f;

        /// <summary>Whether it moves over the ground now, or is on its wings if it flies.</summary>
        public bool IsWalking => Health > 0 && (Movement is Fly { IsRoosting: false } || IsOnSolidBlock && Math.Abs(velocity.X) >= MinWalkSpeed);

        public string Name { get; private set; }

        /// <summary>The <see cref="ReferenceMob.Id"/> of its kind.</summary>
        public int ReferenceId { get; private set; }

        /// <summary>See <see cref="ReferenceMob.Family"/>.</summary>
        public MobFamily? Family { get; private set; }

        /// <summary>The light of the enemies while the player has <see cref="Bonuses.RevealsEnemies"/>. Red for danger, and with little reach, so that caves still need a torch.</summary>
        public static readonly Item EnemyGlow = new Item { Name = "Enemy Glow", IsLightSource = true, LightColor = new Color(255, 90, 70), LightIntensity = 0.6f };

        /// <summary>How strong it is for its kind, see <see cref="LevelRules"/>. Always 1 for critters.</summary>
        public int Level { get; private set; } = 1;

        /// <summary>Whether the player hurt it, and not only lava or cacti. Without it, its defeat gives no experience and does not count for achievements.</summary>
        public bool WasAttacked { get; private set; }

        public bool RetreatsAtDawn { get; private set; }

        /// <summary>See <see cref="ReferenceMob.RetreatsAtDusk"/>.</summary>
        public bool RetreatsAtDusk { get; private set; }

        /// <summary>See <see cref="ReferenceMob.DoorDamage"/>.</summary>
        public int DoorDamage { get; private set; }

        /// <summary>Seconds until it can hit a door again. Kept by <see cref="MobManager"/>.</summary>
        public float DoorCooldown { get; set; }

        /// <summary>What its hits give to the player, or null.</summary>
        public HitDebuff HitDebuff { get; private set; }

        /// <summary>What it throws next, one of <see cref="ReferenceMob.AllThrows"/>.</summary>
        public MobThrow Throw { get; private set; }

        /// <summary>Everything it can throw, with its damage at the level of the mob and what flies.</summary>
        private readonly List<(MobThrow Rule, int Power, Item Item)> _throws = new List<(MobThrow Rule, int Power, Item Item)>();

        /// <summary>What a throw does before the difficulty, at the level of the mob.</summary>
        public int ThrowPower { get; private set; }

        /// <summary>What flies when it throws. Only for its looks and its name: it is not in Items.json, unless it is the book of a <see cref="MobThrow.Spell"/>.</summary>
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

        /// <summary>See <see cref="ReferenceMob.Swing"/>.</summary>
        public MobSwing Swing { get; private set; }

        /// <summary>See <see cref="ReferenceMob.Charge"/>.</summary>
        public MobCharge Charge { get; private set; }

        /// <summary>What running into the player does before the difficulty, at the level of the mob.</summary>
        public int ChargePower { get; private set; }

        /// <summary>See <see cref="ReferenceMob.Rage"/>.</summary>
        public MobRage Rage { get; private set; }

        /// <summary>Whether it has so little health left that its <see cref="Rage"/> started.</summary>
        public bool IsEnraged => Rage != null && Health <= MaxHealth * Rage.BelowHealth;

        /// <summary>Whether the player was already told that it <see cref="IsEnraged"/>. Kept by <see cref="MobManager"/>.</summary>
        public bool HasShownRage { get; set; }

        /// <summary>What it is doing besides walking. <see cref="MobManager"/> decides what comes next.</summary>
        public MobAction Action { get; private set; }
        private float _actionTimeLeft;

        /// <summary>Seconds until it can hit with its weapon, or charge, again. Kept by <see cref="MobManager"/>.</summary>
        public float SwingCooldown { get; set; }
        public float ChargeCooldown { get; set; }

        /// <summary>The side it charges to: -1 for left, 1 for right.</summary>
        public int ChargeDirection => _facingLeft ? -1 : 1;

        public float ChargeSpeed => Charge.Speed * (IsEnraged ? Rage.SpeedFactor : 1f);

        /// <summary>The tile, the top left one, of the throne it got up from, or null. The throne is gone once it is defeated.</summary>
        public Point? Throne { get; set; }

        private float _knockbackFactor = 1f;

        // Only the burning eyes of all its sprites, side by side, and where those of each animation start
        private Texture2D _eyes;
        private readonly Dictionary<Animation, int> _eyeFrames = new Dictionary<Animation, int>();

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

        /// <summary>What a bug net turns it into, or null if it can't be caught.</summary>
        public Item CaughtItem { get; private set; }

        private Item _wornItem;

        protected override IEnumerable<Item> WornItems
        {
            get { if (_wornItem != null) yield return _wornItem; }
        }

        /// <summary>What it can leave when it is defeated. See <see cref="ReferenceMob.Drops"/>.</summary>
        public IReadOnlyList<MobDrop> Drops { get; private set; }

        /// <summary>Whether the mob is leaving the screen instead of chasing. Kept by <see cref="MobManager"/>.</summary>
        public bool IsRetreating { get; set; }

        /// <summary>Whether it hangs still from a ceiling, see <see cref="Fly.Roost"/>, or on a thread, see <see cref="Ambush.Hang"/>.</summary>
        public bool IsRoosting => Movement is Fly { IsRoosting: true } or Ambush { IsHanging: true };

        /// <summary>Seconds without losing health after which its <see cref="Regeneration"/> starts.</summary>
        public const float RegenerationDelay = 4f;

        /// <summary>See <see cref="ReferenceMob.Regeneration"/>.</summary>
        public float Regeneration { get; private set; }
        private float _timeUnhurt;
        // The part of a point of health it has already recovered
        private float _recovered;

        private static readonly Color ThreadColor = new Color(226, 232, 214) * 0.7f;
        private static Texture2D _pixel;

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

        /// <summary>Its lights, also those it only has for a player who sees enemies glow.</summary>
        public IEnumerable<LightSource> GetLights(bool revealsEnemies)
        {
            foreach (var light in GetLights()) yield return light;
            if (revealsEnemies && MobType == MobType.Enemy) yield return CreateLight(EnemyGlow);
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
            RetreatsAtDusk = reference.RetreatsAtDusk;
            Regeneration = reference.Regeneration;
            DoorDamage = reference.DoorDamage;
            Drops = reference.Drops;
            HitDebuff = reference.HitDebuff;
            foreach (var rule in reference.AllThrows)
            {
                var item = rule.Spell != null ? Global.ReferenceItems[rule.SpellId] : new Item { Name = rule.Name, AmmoType = rule.AmmoType, Texture = content?.Load<Texture2D>($"Entities/{reference.Name}/{rule.Name}") };
                _throws.Add((rule, LevelRules.GetMobAttack(rule.Damage, level), item));
            }
            if (_throws.Count > 0) (Throw, ThrowPower, ThrownItem) = _throws[0];
            Swing = reference.Swing;
            Charge = reference.Charge;
            if (Charge != null)
            {
                ChargePower = LevelRules.GetMobAttack(Charge.Damage, level);
                ChargeCooldown = Charge.Interval;
            }
            Rage = reference.Rage;
            _knockbackFactor = reference.KnockbackFactor;
            IsBoss = reference.IsBoss;
            Summon = reference.Summon;
            SummonCooldown = Summon?.Interval ?? 0f;
            CaughtItem = reference.CaughtItem == null ? null : Global.ReferenceItems[reference.CaughtItemId];
            _wornItem = reference.WornItem == null ? null : Global.ReferenceItems[reference.WornItemId];
            if (reference.HeldItem != null) _hand = new Vector2(reference.HeldItem.HandX, reference.HeldItem.HandY);
            MoveSpeed = reference.MoveSpeed;
            if (reference.JumpVelocity > 0) JumpVelocity = reference.JumpVelocity;
            _jumpSound = reference.JumpSound;
            _idleSound = reference.IdleSound;
            WalkSound = reference.WalkSound;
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
                "Fly" => new Fly(MobType == MobType.Companion ? Companion.FlyAcceleration : Fly.DefaultAcceleration),
                "Broom" => new Broom(),
                "Flutter" => new Flutter(),
                "Snail" => new Snail(),
                "Ambush" => new Ambush(),
                // Critters turn around at a wall
                _ => new Walk { CanJump = MobType != MobType.Critter },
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

            if (Movement is Ambush)
            {
                _animations.Add("Hang", new Animation(content.Load<Texture2D>($"Entities/{reference.Name}/Hang"), 1));
            }

            if (Throw != null)
            {
                _animations.Add("Throw", new Animation(content.Load<Texture2D>($"Entities/{reference.Name}/Throw"), 1));
            }

            if (Swing != null)
            {
                foreach (string pose in new[] { "Raise", "Swing" }) _animations.Add(pose, new Animation(content.Load<Texture2D>($"Entities/{reference.Name}/{pose}"), 1));
            }
            if (Charge != null)
            {
                _animations.Add("Charge", new Animation(content.Load<Texture2D>($"Entities/{reference.Name}/Charge"), WalkFrames, reference.WalkFrameSpeed / 2f));
                foreach (string pose in new[] { "Brace", "Stunned" }) _animations.Add(pose, new Animation(content.Load<Texture2D>($"Entities/{reference.Name}/{pose}"), 1));
            }
            if (Rage != null)
            {
                // The eyes of the damage sprite are those of the one standing
                _eyes = content.Load<Texture2D>($"Entities/{reference.Name}/Eyes");
                int frame = 0;
                foreach (string name in new[] { "Idle", "Walk", "Charge", "Raise", "Swing", "Brace", "Stunned" })
                {
                    if (!_animations.TryGetValue(name, out var animation)) continue;
                    _eyeFrames.Add(animation, frame);
                    frame += animation.FrameCount;
                }
            }

            _animationManager = new AnimationManager(_animations["Idle"]);
        }

        public override void Update(GameTime gameTime, Map.Map map)
        {
            // Only for this step, so that the end of an effect needs no undoing
            float ownSpeed = MoveSpeed;
            foreach (var effect in EffectRules) MoveSpeed *= effect.SpeedFactor;
            if (IsEnraged) MoveSpeed *= Rage.SpeedFactor;
            Movement.Move(gameTime, this, map);
            MoveSpeed = ownSpeed;
            base.Update(gameTime, map);
            TrackFall(map);
            UpdateHeldLight(map);
            UpdateEffects((float)gameTime.ElapsedGameTime.TotalSeconds, map);
            HurtByTiles(gameTime, map);
            Recover((float)gameTime.ElapsedGameTime.TotalSeconds);
            UpdateIdleSound(gameTime);
            // It may still slide while it throws to the other side
            if (velocity.X != 0 && !IsThrowing && Action == MobAction.None) _facingLeft = velocity.X < 0;
            if (_animationManager != null) UpdateAnimation(gameTime);
        }

        /// <summary>Gives it back health, if it is one that does and nothing hurt it for a while.</summary>
        private void Recover(float dt)
        {
            _timeUnhurt += dt;
            if (Regeneration <= 0 || Health <= 0 || Health >= MaxHealth || _timeUnhurt < RegenerationDelay)
            {
                _recovered = 0f;
                return;
            }
            _recovered += Regeneration * dt;
            int points = (int)_recovered;
            _recovered -= points;
            Health = Math.Min(MaxHealth, Health + points);
        }

        /// <summary>Leaves the ground, with the sound of its jumps.</summary>
        public void Jump()
        {
            velocity.Y = -JumpVelocity;
            IsOnSolidBlock = false;
            if (_jumpSound is Sound sound) SoundMade?.Invoke(this, sound);
        }

        /// <summary>Chooses what it throws next, if it has more than one thing to throw.</summary>
        public void PickThrow(Random random)
        {
            if (_throws.Count > 1) (Throw, ThrowPower, ThrownItem) = _throws[random.Next(_throws.Count)];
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

        /// <summary>Starts to do something else.</summary>
        /// <param name="target">Whom it turns to, or null to stay as it is.</param>
        public void StartAction(MobAction action, float seconds, Entity target = null)
        {
            Action = action;
            _actionTimeLeft = seconds;
            if (target != null) _facingLeft = target.GetRectangle().Center.X < GetRectangle().Center.X;
        }

        /// <returns>What it finished doing now, or null.</returns>
        public MobAction? UpdateAction(float dt)
        {
            if (Action == MobAction.None) return null;

            _actionTimeLeft -= dt;
            if (_actionTimeLeft > 0) return null;

            var finished = Action;
            Action = MobAction.None;
            return finished;
        }

        /// <summary>Called when a wall ends its charge.</summary>
        public void RunIntoWall()
        {
            StartAction(MobAction.Stunned, Charge.StunSeconds);
            MakeSound(Sound.HumanoidFall);
        }

        /// <summary>Raises <see cref="SoundMade"/>.</summary>
        public void MakeSound(Sound sound) => SoundMade?.Invoke(this, sound);

        public override void ApplyKnockback(Vector2 knockback)
        {
            if (_knockbackFactor > 0) base.ApplyKnockback(knockback * _knockbackFactor);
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

        /// <summary>The sprite of what it is doing, or null when it only walks or stands.</summary>
        private Animation GetActionAnimation() => Action switch
        {
            MobAction.RaisingSword => _animations["Raise"],
            MobAction.Swinging => _animations["Swing"],
            MobAction.Waking or MobAction.Bracing => _animations["Brace"],
            MobAction.Charging => _animations["Charge"],
            MobAction.Stunned => _animations["Stunned"],
            _ => null
        };

        private void UpdateAnimation(GameTime gameTime)
        {
            if (_damageTimer > 0) _damageTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;

            // Also right after a hit, or the player couldn't see the warnings
            if (GetActionAnimation() is Animation action)
            {
                _animationManager.Play(action);
            }
            else if (_damageTimer > 0)
            {
                if (_animations.ContainsKey("Damage"))
                {
                    _animationManager.Play(_animations["Damage"]);
                }
            }
            else if (IsThrowing)
            {
                _animationManager.Play(_animations["Throw"]);
            }
            else if (Movement is Ambush { IsHanging: true })
            {
                _animationManager.Play(_animations["Hang"]);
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
            DrawThread(spriteBatch, light);
            // Behind the body, so the hand covers the handle
            DrawHeldItem(spriteBatch, light);
            base.Draw(spriteBatch, light);
            if (_eyes == null || !IsEnraged) return;

            // They burn, also in the dark
            _animationManager.DrawOverlay(spriteBatch, _eyes, Color.White, CanFlip && IsFacingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None, DrawOffset,
                _eyeFrames.GetValueOrDefault(_animationManager.CurrentAnimation));
        }

        private void DrawThread(SpriteBatch spriteBatch, Color light)
        {
            if (Movement is not Ambush { IsHanging: true } ambush) return;

            if (_pixel == null)
            {
                _pixel = new Texture2D(spriteBatch.GraphicsDevice, 1, 1);
                _pixel.SetData(new[] { Color.White });
            }
            int top = (int)ambush.Anchor.Y;
            var thread = new Rectangle((int)ambush.Anchor.X, top, 1, Math.Max(0, GetRectangle().Top + 2 - top));
            spriteBatch.Draw(_pixel, thread, new Color(ThreadColor.ToVector4() * light.ToVector4()));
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

        /// <summary>For what hurts it on its own, like traps. The player learns nothing from it.</summary>
        public void TakeTrapDamage(int damage, Vector2 knockback) => LoseHealth(damage, knockback);

        private void LoseHealth(int damage, Vector2 knockback)
        {
            base.TakeDamage(damage, knockback);
            _damageTimer = DamageAnimationDuration;
            _timeUnhurt = 0f;
            if ((Health <= 0 ? _deathSound ?? _hurtSound : _hurtSound) is Sound sound) SoundMade?.Invoke(this, sound);
        }
    }
}
