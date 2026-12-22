using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Helper;
using TileMaster.Manager;
using TileMaster.Model;

namespace TileMaster.Entity
{
    public class Player : Entity
    {
        public Layer Layer { get; set; } = Layer.Surface;
        public bool InterruptInput { get; set; }
        public float UseCooldown { get; set; }
        public int InventoryTier { get; set; }

        private Dictionary<string, Animation> _animations;

        // Remembered so the player keeps facing the same way after stopping
        private bool _facingLeft;

        // Vertical speed (px/s) needed to show the jump/fall pose. Slopes also add small vertical speeds, so keep it above those.
        private const float AirPoseSpeed = 100f;

        protected override bool IsFacingLeft => _facingLeft;

        // Shoulder in the sprite frame, when facing right
        private static readonly Vector2 Shoulder = new Vector2(12f, 21f);
        private readonly ToolSwing _swing = new ToolSwing();
        private Texture2D _armTexture;

        /// <summary>Seconds after a hit in which nothing else can hurt the player, so touching a mob doesn't drain all the health at once.</summary>
        public const float HurtImmunityDuration = 0.7f;
        private const float BlinkInterval = 0.1f;
        private float _immunityTimer;

        public bool IsImmune => _immunityTimer > 0;

        /// <summary>Seconds without being hit before health starts to come back.</summary>
        public const float RegenerationDelay = 5f;
        /// <summary>Health recovered each second.</summary>
        public const float RegenerationRate = 2f;
        private float _regenerationDelayTimer;
        // Health is a whole number: the fraction recovered so far waits here
        private float _recoveredHealth;

        // The character is narrower than its 32x48 sprite frame. The hitbox spans the feet of the idle pose (pixels 7-24)
        // and is centered in the frame, so it also fits when the sprite is flipped. Position is the hitbox's top-left corner.
        private const int SpriteFrameWidth = 32;
        private const int PlayerHitboxWidth = 18;
        private const float SpriteOffsetX = (SpriteFrameWidth - PlayerHitboxWidth) / 2f;
        protected override int HitboxWidth => PlayerHitboxWidth;

        public Dictionary<int, InventoryItem> Inventory { get; set; } = new Dictionary<int, InventoryItem>(40);
        public Dictionary<int, InventoryItem> ActionBar { get; set; } = new Dictionary<int, InventoryItem>(10);
        public event Action<int, bool> OnInventoryChanged;


        public Player()
        {   //the height of the player in blocks
            this.Height = 3;
            this.MaxHealth = 100;
            this.Health = MaxHealth;
        }

        public override void TakeDamage(int damage, Vector2 knockback)
        {
            if (IsImmune || Health <= 0) return;

            _immunityTimer = HurtImmunityDuration;
            _regenerationDelayTimer = RegenerationDelay;
            _recoveredHealth = 0f;
            base.TakeDamage(damage, knockback);
        }

        public override void ApplyKnockback(Vector2 knockback)
        {
            // Replaces the speed: running into a mob would cancel most of the push
            velocity = knockback;
        }

        private void Regenerate(float dt)
        {
            if (Health <= 0 || Health >= MaxHealth) return;

            if (_regenerationDelayTimer > 0)
            {
                _regenerationDelayTimer -= dt;
                return;
            }

            _recoveredHealth += RegenerationRate * dt;
            int whole = (int)_recoveredHealth;
            _recoveredHealth -= whole;
            Health = Math.Min(MaxHealth, Health + whole);
        }

        /// <summary>Puts the player back at the start of the world with full health.</summary>
        public void Respawn()
        {
            Health = MaxHealth;
            velocity = Vector2.Zero;
            hasJumped = false;
            _immunityTimer = 0f;
            _swing.Cancel();
            SetPosition(SpawnPoint);
        }

        public override void Draw(SpriteBatch spriteBatch, Color light)
        {
            // Blinks after a hit, for as long as nothing else can hurt the player
            bool faded = IsImmune && (int)(_immunityTimer / BlinkInterval) % 2 == 0;
            if (faded) light *= 0.35f;
            base.Draw(spriteBatch, light);

            if (_swing.IsActive)
            {
                _swing.Draw(spriteBatch, _armTexture, GetShoulderPosition(), light);
            }
        }

        /// <summary>The shoulder of the swinging arm, in world pixels.</summary>
        private Vector2 GetShoulderPosition()
        {
            var shoulder = Shoulder;
            if (_swing.FacingLeft) shoulder.X = SpriteFrameWidth - shoulder.X;
            return position - new Vector2(SpriteOffsetX, 0) + shoulder;
        }

        /// <summary>Plays the swing animation of the item, if it has one, towards a point in world pixels.</summary>
        public void Swing(Item item, Vector2 target)
        {
            _swing.Use(item, target.X < position.X + HitboxWidth / 2f);
        }

        /// <summary>While a melee weapon is swung, hurts the mobs it touches. Each swing hits a mob only once.</summary>
        public void HitMobs(IEnumerable<Mob> mobs, Map.Map map)
        {
            if (!_swing.IsActive || _swing.Item.ToolAction != ToolAction.MeleeWeapon) return;

            var weapon = _swing.Item;
            foreach (var mob in mobs)
            {
                if (mob.Health <= 0 || !_swing.TryHit(mob, GetShoulderPosition(), map)) continue;

                // Away from the player with a slight upward pop, like projectiles
                var knockback = Vector2.Normalize(new Vector2(_swing.FacingLeft ? -1f : 1f, -0.4f));
                mob.TakeDamage(weapon.WeaponDamage, knockback * weapon.WeaponKnockback * 150f);
            }
        }

        public bool HasAmmo(AmmoType type, out InventoryItem ammoItem)
        {
            ammoItem = null;
            // First check ActionBar
            foreach (var item in ActionBar.Values)
            {
                if (item != null && item.Item != null && item.Item.IsAmmo && item.Item.AmmoType == type && item.Quantity > 0)
                {
                    ammoItem = item;
                    return true;
                }
            }
            // Then check main Inventory
            foreach (var item in Inventory.Values)
            {
                if (item != null && item.Item != null && item.Item.IsAmmo && item.Item.AmmoType == type && item.Quantity > 0)
                {
                    ammoItem = item;
                    return true;
                }
            }
            return false;
        }

        public void ConsumeAmmo(AmmoType type)
        {
            // Check ActionBar first
            foreach (var kvp in ActionBar)
            {
                var item = kvp.Value;
                if (item != null && item.Item != null && item.Item.IsAmmo && item.Item.AmmoType == type && item.Quantity > 0)
                {
                    item.Quantity--;
                    if (item.Quantity <= 0)
                    {
                        ActionBar[kvp.Key] = null;
                    }
                    return;
                }
            }
            // Check Inventory
            foreach (var kvp in Inventory)
            {
                var item = kvp.Value;
                if (item != null && item.Item != null && item.Item.IsAmmo && item.Item.AmmoType == type && item.Quantity > 0)
                {
                    item.Quantity--;
                    if (item.Quantity <= 0)
                    {
                        Inventory[kvp.Key] = null;
                    }
                    return;
                }
            }
        }

        public void AddItem(Item itemRef, int quantity)
        {
            if (itemRef == null) return;

            // Try to add to existing stack in ActionBar

            foreach (var slot in ActionBar.Values)
            {
                if (slot != null && slot.Item != null && slot.Item.Id == itemRef.Id && slot.Quantity < slot.Item.StackSize)
                {
                    int canAdd = slot.Item.StackSize - slot.Quantity;
                    int toAdd = Math.Min(canAdd, quantity);
                    slot.Quantity += toAdd;
                    quantity -= toAdd;
                    if (quantity <= 0)
                    {
                        OnInventoryChanged?.Invoke(ActionBar.Keys.First(k => ActionBar[k] == slot), true);
                        return;
                    }
                }
            }

            // Try to find empty slot in ActionBar
            for (int i = 0; i < 10; i++)
            {
                if (!ActionBar.ContainsKey(i) || ActionBar[i] == null || ActionBar[i].Item == null)
                {
                    ActionBar[i] = new InventoryItem(itemRef, quantity);
                    OnInventoryChanged?.Invoke(i, true);
                    return;
                }
            }

            // Try to add to existing stack in Inventory
            foreach (var slot in Inventory.Values)
            {
                if (slot != null && slot.Item != null && slot.Item.Id == itemRef.Id && slot.Quantity < slot.Item.StackSize)
                {
                    int canAdd = slot.Item.StackSize - slot.Quantity;
                    int toAdd = Math.Min(canAdd, quantity);
                    slot.Quantity += toAdd;
                    quantity -= toAdd;
                    if (quantity <= 0)
                    {
                        OnInventoryChanged?.Invoke(Inventory.Keys.First(k => Inventory[k] == slot), false);
                        return;
                    }
                }
            }

            // Try to find empty slot in Inventory
            for (int i = 0; i < 40; i++)
            {
                if (!Inventory.ContainsKey(i) || Inventory[i] == null || Inventory[i].Item == null)
                {
                    Inventory[i] = new InventoryItem(itemRef, quantity);
                    OnInventoryChanged?.Invoke(i, false);
                    return;
                }
            }

            // Fallback: Drop on ground or log failure
            Game.LogMessage($"Inventory full! Could not add {itemRef.Name}", Color.Yellow);
        }

        public void ConsumeItem(int itemId, int quantity)
        {
            int remaining = quantity;
            // ActionBar first
            foreach (var kvp in ActionBar)
            {
                var item = kvp.Value;
                if (item != null && item.Item != null && item.Item.Id == itemId)
                {
                    int toConsume = Math.Min(remaining, item.Quantity);
                    item.Quantity -= toConsume;
                    remaining -= toConsume;
                    if (item.Quantity <= 0) ActionBar[kvp.Key] = null;
                    OnInventoryChanged?.Invoke(kvp.Key, true);
                    if (remaining <= 0) return;
                }
            }
            // Inventory
            foreach (var kvp in Inventory)
            {
                var item = kvp.Value;
                if (item != null && item.Item != null && item.Item.Id == itemId)
                {
                    int toConsume = Math.Min(remaining, item.Quantity);
                    item.Quantity -= toConsume;
                    remaining -= toConsume;
                    if (item.Quantity <= 0) Inventory[kvp.Key] = null;
                    OnInventoryChanged?.Invoke(kvp.Key, false);
                    if (remaining <= 0) return;
                }
            }
        }

        public int RemoveItemFromSlot(int slotIndex, int quantity, bool fromActionBar = true)
        {
            var targetDict = fromActionBar ? ActionBar : Inventory;
            if (targetDict.TryGetValue(slotIndex, out var item) && item != null)
            {
                item.Quantity -= quantity;
                OnInventoryChanged?.Invoke(slotIndex, fromActionBar);
                if (item.Quantity <= 0)
                {    
                    targetDict[slotIndex] = null;
                    return 0;
                }                 
                return item.Quantity;
            }
            return 0;
        }

        public void Load(ContentManager content)
        {
            // Load textures (Ideally these are SpriteSheets with multiple frames)
            var idleTexture = content.Load<Texture2D>("Entities/Player/Player");

            _animations = new Dictionary<string, Animation>();
            _animations.Add("Idle", new Animation(idleTexture, 1)); // Assuming 1 frame for now
            _animations.Add("Walk", new Animation(content.Load<Texture2D>("Entities/Player/Walk"), 8, 0.07f));
            _animations.Add("Jump", new Animation(content.Load<Texture2D>("Entities/Player/Jump"), 1));
            _animations.Add("Fall", new Animation(content.Load<Texture2D>("Entities/Player/Fall"), 1));

            _animationManager = new AnimationManager(_animations["Idle"]);

            _armTexture = content.Load<Texture2D>("Entities/Player/Arm");

            // Keep reference for base entity logic if needed, though AnimationManager handles drawing now
            Texture = idleTexture;
        }

        public bool IsInWater { get; private set; }

        /// <summary>At the surface the player leaps out of the water with a full jump instead of a swim stroke.</summary>
        public bool IsHeadUnderwater { get; private set; }

        private bool CheckIfInWater(Map.Map map)
        {
            return map.IsUnderwater(position + new Vector2(HitboxWidth / 2f, HitboxHeight / 2f));
        }

        public override void Update(GameTime gameTime, Map.Map map)
        {
            var keyboardState = Keyboard.GetState();
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

            _immunityTimer = Math.Max(0f, _immunityTimer - dt);
            Regenerate(dt);
            IsInWater = CheckIfInWater(map);
            IsHeadUnderwater = map.IsUnderwater(position + new Vector2(HitboxWidth / 2f, 0));

            if (UseCooldown > 0)
            {
                UseCooldown -= (float)gameTime.ElapsedGameTime.TotalMilliseconds;
            }

            // set if the player is in motion or not
            // We use a slightly more generous threshold for "stationary" to account for floating point jitter
            isMoving = Math.Abs(velocity.X) > 0.1f || Math.Abs(velocity.Y) > 0.5f;

            // Check if we can skip physics (Stationary check)
            // Skip physics if: Not moving, No movement keys pressed, and already on solid block
            bool moveKeyPressed = keyboardState.IsKeyDown(Keys.A) || keyboardState.IsKeyDown(Keys.D) || keyboardState.IsKeyDown(Keys.Space);

            if (!isMoving && !moveKeyPressed && IsOnSolidBlock && !InterruptInput && !IsInWater)
            {
                // We are stationary. We still need a minimal check to see if the block under us was removed.
                if (InputHelper.HandleMovingDown(this, map))
                {
                    IsOnSolidBlock = false;
                    isMoving = true;
                    // Fall through to gravity/physics logic
                }
                else
                {
                    // Truly stationary and supported. Skip physics and just update animation/layers.
                    // Friction can leave a tiny speed below the isMoving threshold. Nothing would clear it
                    // while physics is skipped, and the walk animation would keep playing.
                    velocity = Vector2.Zero;
                    UpdateStationaryState(gameTime);
                    return;
                }
            }

            // compute current grid indices from current position (needed by InputHelper)
            UpdateGridPosition();

            // process input first (decides velocity / intent)
            if (!InterruptInput)
            {
                Input(gameTime, this, map, keyboardState);
            }
            else
            {
                // Input() normally applies friction; without it the player would keep sliding while typing a command
                ApplyFriction(dt);
            }


            // Ground detection: use the same helper used elsewhere but keep it
            // out of Input() to avoid duplicate snapping logic. HandleMovingDown
            // returns true if the player should fall (no support under feet).
            bool shouldFall = InputHelper.HandleMovingDown(this, map);
            IsOnSolidBlock = !shouldFall;

            // gravity (time-based) - applied to velocity before integration
            // Water Physics: Buoyancy and Drag
            if (IsInWater)
            {
                if (IsOnSolidBlock && velocity.Y == 0f)
                {
                    // Resting on the bottom. Gravity would sink the player by less than a pixel each frame until
                    // the ground pushes back, which makes the sprite shake
                }
                // Falling slower in water (Drag/Buoyancy)
                else if (velocity.Y < 300f) // Max fall speed in water
                {
                    velocity.Y += (Gravity * 0.3f) * dt; // Reduced gravity
                }
                else
                {
                    velocity.Y -= (Gravity * 0.5f) * dt; // Slow down if falling too fast entering water
                }

                // Drag: 10% every 1/60 s, whatever the frame rate
                float drag = MathF.Pow(0.9f, dt * 60f);
                velocity.X *= drag;
                // not while leaping out, or the player could not get onto the shore
                if (IsHeadUnderwater || velocity.Y > 0) velocity.Y *= drag;
            }
            else
            {
                // Normal Gravity
                if (velocity.Y < MaxFallSpeed && !IsOnSolidBlock)
                {
                    velocity.Y += Gravity * dt;
                }
            }


            // per-axis integration with collision resolution to avoid tunneling
            // Horizontal movement
            float newX = position.X + velocity.X * dt;
            Rectangle testRectX = new Rectangle((int)newX, (int)position.Y, HitboxWidth, HitboxHeight);

            bool ignoreCollisionX = false;
            if (IsRectCollidingWithMap(testRectX, map, out int hitTileX, out int hitTileY, findRightmost: velocity.X < 0))
            {
                // Check if we hit a slope that we can climb
                var hitTile = map.GetTileAt(hitTileX, hitTileY);
                if (hitTile != null && hitTile.IsSlope)
                {
                    int feetTileY = (int)((position.Y + HitboxHeight - 1) / Global.TileSize);
                    if (hitTileY == feetTileY)
                    {
                        // Allow movement through all slopes at feet level (climbing and descending)
                        ignoreCollisionX = true;
                    }
                }

                if (!ignoreCollisionX)
                {
                    if (velocity.X > 0)
                        position.X = hitTileX * Global.TileSize - HitboxWidth;
                    else if (velocity.X < 0)
                        position.X = (hitTileX + 1) * Global.TileSize;

                    velocity.X = 0f;
                }
                else
                {
                    position.X = newX;
                    // Ensure the player climbs OR descends the slope as they move horizontally.
                    // Use the same whole-pixel edges as the vertical step below, or the two steps disagree and the player shakes
                    float slopeRestY = SlopeCollisionHelper.GetSlopeRestPosition(hitTile, testRectX.Bottom, testRectX.Left, testRectX.Right);

                    // Always push the player UP to prevent penetration
                    if (slopeRestY < position.Y + HitboxHeight)
                    {
                        position.Y = slopeRestY - HitboxHeight;
                    }
                    // Snap the player DOWN if they were already grounded to keep them stuck to the slope
                    else if (IsOnSolidBlock)
                    {
                        position.Y = slopeRestY - HitboxHeight;
                    }
                }
            }
            else
            {
                position.X = newX;
            }

            // Vertical movement
            float newY = position.Y + velocity.Y * dt;
            Rectangle testRectY = new Rectangle((int)position.X, (int)newY, HitboxWidth, HitboxHeight);

            if (IsRectCollidingWithMap(testRectY, map, out hitTileX, out hitTileY, findBottommost: velocity.Y < 0))
            {
                // Get the tile we collided with
                var hitTile = map.GetTileAt(hitTileX, hitTileY);

                // collided on Y axis: clamp and stop vertical velocity
                if (velocity.Y > 0)
                {
                    // falling: check if we hit a slope
                    if (hitTile != null && hitTile.IsSlope)
                    {
                        // For slopes, adjust position to rest on the slope surface
                        float slopeRestY = SlopeCollisionHelper.GetSlopeRestPosition(hitTile, testRectY.Bottom, testRectY.Left, testRectY.Right);
                        position.Y = slopeRestY - HitboxHeight;

                        // Adjust velocity for slope influence
                        var adjustedVelocity = SlopeCollisionHelper.AdjustVelocityForSlope(hitTile, velocity.X, true);
                        velocity.Y = adjustedVelocity.Y;
                    }
                    else
                    {
                        // Regular tile: place player's bottom on top of the tile
                        position.Y = hitTileY * Global.TileSize - HitboxHeight;
                        velocity.Y = 0f;
                    }

                    IsOnSolidBlock = true;
                    hasJumped = false;
                }
                else if (velocity.Y < 0)
                {
                    // rising: check if we hit a slope at feet level (climbing) or head level (ceiling)
                    if (hitTile != null && hitTile.IsSlope)
                    {
                        int feetTileY = (int)((position.Y + HitboxHeight - 1) / Global.TileSize);
                        if (hitTileY == feetTileY)
                        {
                            // If it's a slope at feet level, ignore it when moving up (we are climbing)
                            position.Y = newY;
                        }
                        else
                        {
                            // Actual ceiling collision
                            position.Y = (hitTileY + 1) * Global.TileSize;
                            velocity.Y = 0f;
                        }
                    }
                    else
                    {
                        // Regular ceiling tile
                        position.Y = (hitTileY + 1) * Global.TileSize;
                        velocity.Y = 0f;
                    }
                }
                else
                {
                    velocity.Y = 0f;
                }
            }
            else
            {
                position.Y = newY;
                // if we are moving down and didn't hit anything, we are not on solid ground
                if (velocity.Y > 0) IsOnSolidBlock = false;
            }

            // update rectangle after applying resolved position
            // Use the hitbox size for collision, not the sprite frame
            rectangle = new Rectangle((int)position.X, (int)position.Y, HitboxWidth, HitboxHeight);

            // small conditional snap to ground to avoid tiny floating above tiles (keeps previous behavior)
            // Not while thrown upwards by a hit, which starts slower than the snap reaches at high frame rates
            if (IsOnSolidBlock && velocity.Y > -AirPoseSpeed)
            {
                // check if we are on a slope
                int feetX = (int)(position.X + rectangle.Width / 2) / Global.TileSize;
                int feetY = (int)(position.Y + rectangle.Height - 1) / Global.TileSize;
                var tileBelow = map.GetTileAt(feetX, feetY);
                bool onSlope = tileBelow != null && tileBelow.IsSlope;

                if (!onSlope)
                {
                    // Snap only when the player's bottom is very near the tile top.
                    var bottom = position.Y + rectangle.Height;
                    int tileBelowIdx = (int)(bottom / Global.TileSize);
                    float tileTop = tileBelowIdx * Global.TileSize;
                    float delta = tileTop - bottom;

                    const float snapTolerance = 3f;
                    if (Math.Abs(delta) <= snapTolerance)
                    {
                        position.Y = tileTop - rectangle.Height;
                        velocity.Y = 0f;
                        hasJumped = false;
                        rectangle = new Rectangle((int)position.X, (int)position.Y, HitboxWidth, HitboxHeight);
                    }
                }
            }

            // update grid indices to reflect new position
            UpdateGridPosition();

            // set layers
            UpdateLayer();

            UpdateAnimation(gameTime);

        }

        private void UpdateStationaryState(GameTime gameTime)
        {
            UpdateLayer();
            UpdateAnimation(gameTime);
            _animationManager.Position = position - new Vector2(SpriteOffsetX, 0);
        }

        private void UpdateLayer()
        {
            Layer = GetLayer(GridY);
        }

        /// <summary>The layer of the world a tile row belongs to.</summary>
        public static Layer GetLayer(int gridY)
        {
            int heightDelta = gridY - Global.GroundLevel;

            if (heightDelta <= -50)
            {
                return Layer.Sky;
            }
            else if (heightDelta >= 300)
            {
                return Layer.Underworld;
            }
            else if (heightDelta >= 150)
            {
                return Layer.Underground;
            }
            else if (heightDelta >= 50)
            {
                return Layer.Caverns;
            }
            else
            {
                return Layer.Surface;
            }
        }



        private void UpdateAnimation(GameTime gameTime)
        {
            if (velocity.X != 0)
                _facingLeft = velocity.X < 0;

            // While swinging, the player faces the target even when walking away from it
            _swing.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
            if (_swing.IsActive)
                _facingLeft = _swing.FacingLeft;

            if (!IsOnSolidBlock && velocity.Y < -AirPoseSpeed)
                _animationManager.Play(_animations["Jump"]);
            else if (!IsOnSolidBlock && velocity.Y > AirPoseSpeed)
                _animationManager.Play(_animations["Fall"]);
            else if (!IsOnSolidBlock && _animationManager.CurrentAnimation == _animations["Jump"])
            {
                // Top of the jump: hold the pose until the player starts falling or lands
            }
            else if (velocity.X != 0)
                _animationManager.Play(_animations["Walk"]);
            else
                _animationManager.Play(_animations["Idle"]);

            _animationManager.Update(gameTime);
            _animationManager.Position = position - new Vector2(SpriteOffsetX, 0);
        }

        // linear momentum left/right (friction)
        private void ApplyFriction(float dt)
        {
            if (velocity.X > 0.4F)
            {
                velocity.X -= Friction * dt;
                if (velocity.X < 0f) velocity.X = 0f;
            }
            else if (velocity.X < -0.4F)
            {
                velocity.X += Friction * dt;
                if (velocity.X > 0f) velocity.X = 0f;
            }
            else { velocity.X = 0; }
        }

        public void Input(GameTime gameTime, Player player, Map.Map map, KeyboardState keyboardState)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

            // move right
            if (InputHelper.HandleMovingRight(player, map, keyboardState))
            {
                velocity.X = MoveSpeed;
            }

            // move left
            else if (InputHelper.HandleMovingLeft(player, map, keyboardState))
            {
                velocity.X = -MoveSpeed;
            }

            ApplyFriction(dt);

            // handle player jump (jump impulse is in px/s)
            // only allow a jump when we believe we are on solid ground OR IN WATER (Swimming)
            if (keyboardState.IsKeyDown(Keys.Space) && hasJumped == false && (IsOnSolidBlock || IsInWater))
            {
                // small positional tweak to avoid immediate collision
                position.Y -= 5F;

                if (IsInWater && IsHeadUnderwater)
                {
                    velocity.Y = -JumpVelocity * 0.7f; // Reduced jump strength in water (swimming up)
                }
                else
                {
                    velocity.Y = -JumpVelocity;
                }

                hasJumped = true;
                IsOnSolidBlock = false;
            }
            // Reset jump flag if space is released while in water to allow repeated swim strokes
            if (IsInWater && keyboardState.IsKeyUp(Keys.Space))
            {
                hasJumped = false;
            }

            if (hasJumped)
            {
                if (!InputHelper.HandleJump(player, map))
                {
                    // collision while jumping: cancel upward motion and nudge down
                    velocity.Y = 0f;
                    position.Y += 5F;
                    hasJumped = false;
                }
            }
        }
    }
}