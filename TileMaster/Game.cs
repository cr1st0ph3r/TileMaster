using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Myra;
using Myra.Graphics2D.TextureAtlases;
using Myra.Graphics2D.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.UI;
using ButtonState = Microsoft.Xna.Framework.Input.ButtonState;

namespace TileMaster
{
    public partial class Game : Microsoft.Xna.Framework.Game
    {
        #region Variables
        public MainPanel _mainPanel;
        public static GameState _state;
        public static Camera camera;
        public int mouseIsOverBlock;
        // Random.Shared is safe to use from any thread; a seeded Random breaks and only returns 0 when threads share it
        public static readonly Random rnd = Random.Shared;
        public event Action<int> ScrollWheelChanged;

        private static Game _game;
        private readonly GraphicsDeviceManager graphics;
        private bool _graphicsChanged;
        private SpriteBatch spriteBatch;
        private Map.TileBatch tileBatch;
        private Map.Map map;
        public Player player;
        private SpriteFont _debugFont;
        private Desktop _desktop;
        private MouseState current_mouse;
        private MouseState previous_mouse;
        private KeyboardState _lastKeyboardState;
        private int cursorOnChunk = 0;
        private int lastPlayerChunk = 0;
        public IReadOnlyList<Mob> Mobs => mobManager?.Mobs;
        private MobManager mobManager;
        private Mob hoveredMob;
        private Texture2D mainMenuBackground;
        private float _mainMenuScrollOffset = 0f;
        private const float MainMenuScrollSpeed = 20f; // Pixels per second
        private List<Projectile> projectiles;
        //TODO remover
        private int cursorGridX = 0;
        private int cursorGridY = 0;

        private TextureRegion _cachedHeldItemTexture;
        private string _cachedHeldItemIcon;

        //timers
        float timer5s = 1000;
        const float TIMER5S = 5000;
        float timer2s = 1500;
        const float TIMER2S = 2500;
        float timer100ms = 0;
        const float TIMER_100MS = 100;
        // Extra tiles drawn around the screen so multi-tile items whose master tile is just off-screen still show
        const int DrawMarginTiles = 4;

        public CraftingManager CraftingManager { get; private set; }

        /// <summary>
        /// messages
        /// </summary>
        private List<Misc.Message> Messages;

        #region Managers
        /// <summary>
        /// Background manager
        /// </summary>
        BackgroundManager backgroundManager;

        /// <summary>
        /// Damage number manager
        /// </summary>
        public DamageNumberManager DamageNumberManager;
        public PickupManager PickupManager;
        #endregion

        #endregion

        public Game()
        {
            graphics = new GraphicsDeviceManager(this);
            graphics.IsFullScreen = Global.FullScreen;
            Content.RootDirectory = "Content";
            graphics.PreferredBackBufferWidth = Global.WindowWidth;
            graphics.PreferredBackBufferHeight = Global.WindowHeight;
            _game = this;
            // No fixed step: the framerate is only limited by VSync, to the refresh rate of the display
            IsFixedTimeStep = false;
            // After a hitch (e.g. loading chunks) the game slows down instead of catching up in one long step,
            // in which things would fall through the ground
            MaxElapsedTime = TimeSpan.FromMilliseconds(40);
            //show or hide title bar
            Window.IsBorderless = true;
            Window.Position = new Point(50, 50);
            projectiles = new List<Projectile>();
        }
        public static void LogMessage(string message, Color? color, float seconds = 5f)
        {
            if (color == null)
            {
                color = Color.White;
            }
            // No Game instance exists when running headless (e.g. unit tests)
            GetInstance()?.LogMessage(message, color.Value, seconds);
        }
        public static Game GetInstance()
        {
            return _game;
        }

        /// <summary>
        /// Whether frames wait for the display, which limits the framerate to its refresh rate (about 30 Hz over Remote Desktop).
        /// </summary>
        public bool VSync
        {
            get => graphics.SynchronizeWithVerticalRetrace;
            set
            {
                if (value == graphics.SynchronizeWithVerticalRetrace) return;
                graphics.SynchronizeWithVerticalRetrace = value;
                // Applied on the next update: the UI handles its input while drawing, when the device can't be reset
                _graphicsChanged = true;
            }
        }

        public void LoadMap()
        {
            //do I have a map to load?
            if (map.CheckIfMapDataExists() == false)
            {
                map.mapManager.GenerateMap();
            }
            map.mapManager.LoadMap(player);
            // Initial chunk update to load area around player
            map.mapManager.UpdateChunks(player.GetPosition());
            _mainPanel.BuildActionBar(player);
            _mainPanel.BuildPlayerInventory(player);
        }

        public void SaveMap()
        {
            map.mapManager.SaveMap(player);
            LogMessage("Map saved successfully", Color.Green);
        }

        #region Game Overrides
        protected override void Initialize()
        {
            map = new Map.Map();
            player = new Player();
            IsMouseVisible = true;
            this.Exiting += OnGameExiting;
            CraftingManager = new CraftingManager();
            base.Initialize();
        }
        protected override void LoadContent()
        {
            MyraEnvironment.Game = this;
            // Create a new SpriteBatch, which can be used to draw textures.
            spriteBatch = new SpriteBatch(GraphicsDevice);
            tileBatch = new Map.TileBatch(GraphicsDevice);
            camera = new Camera(GraphicsDevice.Viewport);
            _debugFont = Content.Load<SpriteFont>("Fonts/FineFont");
            Messages = new List<Misc.Message>();

            backgroundManager = new BackgroundManager();

            backgroundManager.Load(Content, GraphicsDevice, player, map.dayNight);

            _desktop = new Desktop
            {
                // HasExternalTextInput = true
            };
            _mainPanel = new MainPanel();

            _desktop.Root = _mainPanel;

            _mainPanel.ShowWindows();

            player.Load(Content);

            mainMenuBackground = Content.Load<Texture2D>("UI/MainMenuBackground");

            //load tile data
            Global.ReferenceTiles = DataLoader.LoadTilesTypes(Content);
            //load item data
            Global.ReferenceItems = DataLoader.LoadItems(Content);
            //load mob data
            Global.ReferenceMobs = DataLoader.LoadMobs(Content);
            //load atlas map
            Global.AtlasMap = DataLoader.LoadTileMap();
            // the atlas plus every composed grass and tree tile (see GrassAutotile and TreeAutotile)
            Global.Atlas = Map.GrassAutotile.BuildAtlas(GraphicsDevice, Content.Load<Texture2D>("Atlas"));

            DamageNumberManager = new DamageNumberManager();
            PickupManager = new PickupManager(this);
            mobManager = new MobManager(map, player, Content);
        }

        protected override void UnloadContent()
        {
            // TODO: Unload any non ContentManager content here
        }

        #region Updates
        /// <summary>
        /// Allows the game to run logic such as updating the world,
        /// checking for collisions, gathering input, and playing audio.
        /// </summary>
        /// <param name="gameTime">Provides a snapshot of timing values.</param>
        protected override void Update(GameTime gameTime)
        {
            if (_graphicsChanged)
            {
                _graphicsChanged = false;
                graphics.ApplyChanges();
            }

            if (_state == GameState.Menu)
            {
                updateMenuState(gameTime);
            }

            else if (_state == GameState.Running && Global.IsMapLoaded)
            {
                updateRunningState(gameTime);
            }

            base.Update(gameTime);
        }
        void updateMenuState(GameTime gameTime)
        {
            _mainMenuScrollOffset += MainMenuScrollSpeed * (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (mainMenuBackground != null)
            {
                _mainMenuScrollOffset %= mainMenuBackground.Width;
            }
        }
        void updateRunningState(GameTime gameTime)
        {
            // Process pending chunk loads/unloads
            map.mapManager.ProcessPendingChunks();
            
            // Input handling
            UpdateInputHandling(gameTime);
            //updates player           
            player.Update(gameTime, map);
            player.HitMobs(mobManager.Mobs, map);
                 
            // Check if player changed chunk to update loaded areas
            if (player.OnChunk != lastPlayerChunk)
            {
                map.mapManager.UpdateChunks(player.GetPosition());
                lastPlayerChunk = player.OnChunk;
                LogMessage($"Updated chunks around chunk {player.OnChunk}", Color.LightGreen);
            }

            //update mobs
            mobManager.Update(gameTime, camera.VisibleArea, camera.GetPersistenceArea(Global.MobPersistenceMarginFraction));
            if (player.Health <= 0)
            {
                RespawnPlayer();
            }
            _mainPanel.HealthBar.SetHealth(player.Health, player.MaxHealth);
            //update projectiles
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                var projectile = projectiles[i];
                projectile.Update(gameTime, map);
                if (!projectile.IsActive)
                {
                    projectiles.RemoveAt(i);
                }
            }

            //update camera
            camera.Update(player.GetPosition(), map.Width, map.Height);
            
            map.dayNight.Update(gameTime);
            //update background
            backgroundManager.Update(gameTime);
            //timer
            float elapsed = (float)gameTime.ElapsedGameTime.TotalMilliseconds;
            timer5s -= elapsed;
            timer2s -= elapsed;
            timer100ms -= elapsed;
            if (timer5s < 0)
            {
                UpdateEvery5000ms(gameTime);
                timer5s = TIMER5S;
            }
            if (timer2s < 0)
            {
                UpdateEvery2000ms(gameTime);
                timer2s = TIMER2S;
            }

            if (timer100ms < 0)
            {
                UpdateEvery100ms(gameTime);
                timer100ms = TIMER_100MS;
            }

            if (StationManager.Update(gameTime.ElapsedGameTime.TotalSeconds, CraftingManager.Recipes))
            {
                // A fire was lit or went out
                map.tileShadeMgr.MarkDirty();
            }
            _mainPanel.UpdateItemWindows(current_mouse, previous_mouse);

            foreach (var (item, tile) in map.UpdateModifiedTiles())
            {
                // Torches whose block was removed fly to the player, like mined items
                PickupManager.Spawn(new Vector2((tile.X + 0.5f) * Global.TileSize, (tile.Y + 0.5f) * Global.TileSize), item, 1, player);
            }
            // Lighting runs on a worker thread, only when tiles or the sunlight changed, the view moved, or torches flicker or are carried around
            map.tileShadeMgr.Update(gameTime, player.Layer, camera.GetVisibleTileBounds(), map.dayNight.Sunlight, mobManager.GetLights());
            map.water.Update(gameTime);
            DamageNumberManager.Update(gameTime);
            PickupManager.Update(gameTime);
        }
        private void RespawnPlayer()
        {
            LogMessage("You were slain!", Color.Red, 10f);
            player.Respawn();
            mobManager.Clear();
            map.mapManager.UpdateChunks(player.GetPosition());
        }
        void UpdateEvery100ms(GameTime gameTime)
        {
            //Frame rate figure
            Global.FrameRate = (Math.Round(1 / gameTime.ElapsedGameTime.TotalSeconds)).ToString();
            _mainPanel.UpdateFPS((int)(Math.Round(1 / gameTime.ElapsedGameTime.TotalSeconds)));
            //reset timer

        }
        void UpdateEvery2000ms(GameTime gameTime)
        {
            //check chunks for updates
            CheckChunkForUpdates();
        }
        void UpdateEvery5000ms(GameTime gameTime)
        {
        }
        void UpdateInputHandling(GameTime gameTime)
        {
            // Capture mouse state at start of Update so input handling is consistent
            previous_mouse = current_mouse;
            current_mouse = Mouse.GetState();
            // detect scroll wheel changes
            int scrollDelta = current_mouse.ScrollWheelValue - previous_mouse.ScrollWheelValue;
            if (scrollDelta != 0)
            {
                // forward the event only when the game window is active and GUI doesn't own the input
                if (this.IsActive && (_desktop?.IsMouseOverGUI == false))
                {
                    OnScrollWheelChanged(-scrollDelta);
                }
            }
            //these actions should only be checked if the game windows is active
            HandleMouseEvents();

            HandleKeyboardEvents();
            Vector2 cursorPosition = Vector2.Transform(new Vector2(current_mouse.Position.X, current_mouse.Position.Y), Matrix.Invert(camera.Transform));
            var mouseY = (int)((cursorPosition.Y) / Global.TileSize) * Global.MapWidth;
            var mouseX = (int)((cursorPosition.X) / Global.TileSize);
            mouseIsOverBlock = (mouseX + mouseY);

            cursorGridX = (int)((cursorPosition.X) / Global.TileSize);
            cursorGridY = (int)((cursorPosition.Y) / Global.TileSize);
            int cursorChunkX = (cursorGridX / Global.ChunkSize);
            int cursorChunkY = (cursorGridY / Global.ChunkSize);
            cursorOnChunk = (1/*chunks are 1 based*/+ ((cursorChunkY * (Global.MapWidth / Global.ChunkSize)) + cursorChunkX));

            // Check for mob hover detection
            hoveredMob = null;
            foreach (var mob in mobManager.Mobs)
            {
                Rectangle mobBounds = mob.GetRectangle();
                Vector2 mobScreenPos = Vector2.Transform(mob.GetPosition(), camera.Transform);
                Rectangle mobScreenRect = new Rectangle((int)mobScreenPos.X, (int)mobScreenPos.Y, mobBounds.Width, mobBounds.Height);

                if (mobScreenRect.Contains(current_mouse.Position.X, current_mouse.Position.Y))
                {
                    hoveredMob = mob;
                    break;
                }
            }
        }
        #endregion
        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Color.Black);

            if (_state == GameState.Menu)
            {
                spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null);

                // Draw the background using a source rectangle that is offset by _mainMenuScrollOffset.
                // SamplerState.LinearWrap will handle the tiling.
                Rectangle destinationRectangle = new Rectangle(0, 0, graphics.PreferredBackBufferWidth, graphics.PreferredBackBufferHeight);
                Rectangle sourceRectangle = new Rectangle((int)_mainMenuScrollOffset, 0, mainMenuBackground.Width, mainMenuBackground.Height);
                spriteBatch.Draw(mainMenuBackground, destinationRectangle, sourceRectangle, Color.White);
                spriteBatch.End();
            }
            else
            {
                backgroundManager.Draw(gameTime, spriteBatch, camera.Transform);

                bool drawMap = _state == GameState.Running && Global.IsMapLoaded;
                Rectangle visibleTiles = camera.GetVisibleTileBounds(DrawMarginTiles);
                if (drawMap)
                {
                    tileBatch.Begin(camera.Transform);
                    map.Draw(tileBatch, visibleTiles);
                    tileBatch.End();
                }

                spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, camera.Transform);

                if (drawMap)
                {
                    player.Draw(spriteBatch, GetLight(player));
                }
                mobManager.Draw(spriteBatch, GetLight);

                if (hoveredMob != null && _state == GameState.Running)
                {
                    hoveredMob.DrawHealthDisplay(spriteBatch, _debugFont, hoveredMob.GetPosition());
                }

                foreach (var projectile in projectiles)
                {
                    projectile.Draw(spriteBatch, GetLight(projectile));
                }

                if (drawMap)
                {
                    // Over what was drawn so far, which only reaches the screen when its batch ends
                    spriteBatch.End();
                    tileBatch.Begin(camera.Transform);
                    map.DrawWater(tileBatch, visibleTiles);
                    tileBatch.End();
                    spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, camera.Transform);
                }

                DamageNumberManager.Draw(spriteBatch, _debugFont);
                PickupManager.Draw(spriteBatch, map);

                //Cursor info (mouse state is captured in Update)
                Global.CursorX = current_mouse.Position.X;
                Global.CursorY = current_mouse.Position.Y;

                if (Global.isDebugging)
                {
                    UpdateDebugInformation();
                }

                //messages
                for (int i = Messages.Count - 1; i >= 0; i--)
                {
                    var mess = Messages[i];
                    if (mess.SecondsLeft > 0f)
                    {
                        DrawWithShadow(mess.Text, new Vector2(camera.Center.X - (((Global.WindowWidth / 2) - 20)), camera.Center.Y + ((Global.WindowHeight / 2) - 40) - (mess.Id * 20)), mess.Color);
                        mess.SecondsLeft -= (float)gameTime.ElapsedGameTime.TotalSeconds;
                    }
                    else
                    {
                        Messages.RemoveAt(i);
                    }
                }
                spriteBatch.End();
            }
            base.Draw(gameTime);
            _desktop.Render();

            // Draw Held Item
            if (Global.HeldItem != null)
            {
                spriteBatch.Begin();
                var heldItem = Global.HeldItem;
                if (_cachedHeldItemIcon != heldItem.Item.UIIcon)
                {
                    _cachedHeldItemIcon = heldItem.Item.UIIcon;
                    _cachedHeldItemTexture = ItemIcons.Get(heldItem.Item);
                }

                // Draw icon
                if (_cachedHeldItemTexture != null)
                {
                    spriteBatch.Draw(_cachedHeldItemTexture.Texture, new Rectangle(current_mouse.X - 16, current_mouse.Y - 16, 32, 32), _cachedHeldItemTexture.Bounds, Color.White);
                }

                // Draw quantity
                string text = heldItem.Quantity.ToString();
                spriteBatch.DrawString(_debugFont, text, new Vector2(current_mouse.X, current_mouse.Y), Color.White);

                spriteBatch.End();
            }
        }
        #endregion

        #region Misc
        public void LogMessage(string message, Color color, float seconds = 5f)
        {
            //drawstring cannot be called at will, it must be called within the draw event
            //in this case a list of messages must be defined and then when the game is drawing, 
            //this list must be called and then the messages will be shown
            //seconds defines for how long the message will be displayed, at any framerate
            //DrawWithShadow(message, new Vector2(camera.Center.X + ((Global.WindowWidth/2)-20), camera.Center.Y + ((Global.WindowHeight / 2) - 20)),color);
            if (Messages.Any(x => x.Text == message))
            {
                var ms = Messages.FirstOrDefault(x => x.Text == message);
                ms.SecondsLeft = seconds;
            }
            else
            {
                var mess = new Misc.Message
                {
                    Text = message,
                    Color = color,
                    SecondsLeft = seconds,
                    Id = Messages.Count
                };
                Messages.Add(mess);
            }

        }
        #endregion

        #region Event Handlers
        private void HandleMouseEvents()
        {
            if (IsActive)
            {
                //temporary handlers for the buttons
                if (current_mouse.LeftButton == ButtonState.Pressed && _desktop.IsMouseOverGUI == false)
                {
                    int actionBarIndex = _mainPanel.SelectedItem;
                    var inventoryItem = player.ActionBar[actionBarIndex];
                    if (inventoryItem is null)
                    {
                        //no item selected
                        return;
                    }
                    var item = inventoryItem.Item;

                    if (player.UseCooldown <= 0)
                    {
                        if (Keyboard.GetState().IsKeyDown(Keys.B))
                        {
                            PlaceBackgroundTile(item);
                        }
                        else
                        {
                            try
                            {
                                if (item.IsTile)
                                {
                                    PlaceTile(item, actionBarIndex);
                                }
                                else if (item.IsPlaceable)
                                {
                                    PlaceItem(item, actionBarIndex);
                                }
                                else if (item.IsTool)
                                {
                                    UseTool(item);
                                }
                            }
                            catch (Exception e)
                            {
                                LogMessage($"Error using item:{e.Message}", Color.Red);
                            }
                        }
                    }
                }
                else if (current_mouse.RightButton == ButtonState.Pressed && _desktop.IsMouseOverGUI == false && previous_mouse.RightButton == ButtonState.Released)
                {
                    if (Keyboard.GetState().IsKeyDown(Keys.B))
                    {
                        //if (player.UseCooldown <= 0)
                        //{
                        //    try
                        //    {
                        //        map.SetBackgroundTile(cursorOnChunk, mouseIsOverBlock, 0);
                        //        player.UseCooldown = 200;
                        //    }
                        //    catch (Exception ex)
                        //    {
                        //        LogMessage("Failed to set background: " + ex.Message, Color.Red);
                        //    }
                        //}
                    }
                    else
                    {
                        // Check for interactive item first
                        var targetTile = map.GetTileByGlobalId(mouseIsOverBlock);
                        if (targetTile != null)
                        {
                            // If it's a multi-tile part, find the master tile
                            if (targetTile.MultiTileOffset != Point.Zero)
                            {
                                targetTile = map.GetTileAt(targetTile.X + targetTile.MultiTileOffset.X, targetTile.Y + targetTile.MultiTileOffset.Y);
                            }

                            if (targetTile != null && targetTile.PlacedItem != null && targetTile.PlacedItem.IsInteractive)
                            {
                                // Proximity Check: Player must be close to the item
                                float distance = Vector2.Distance(player.GetPosition(), new Vector2(targetTile.X * Global.TileSize, targetTile.Y * Global.TileSize));
                                if (distance <= 5 * Global.TileSize) // 5 tiles range
                                {
                                    HandleInteraction(targetTile.PlacedItem, targetTile);
                                    return;
                                }
                                else
                                {
                                    LogMessage("You are too far away!", Color.Yellow, 1.7f);
                                }
                            }
                        }

                        //if (player.UseCooldown <= 0)
                        //{
                        //    if (map.IsBlockOnChunk(cursorOnChunk, mouseIsOverBlock))
                        //    {
                        //        var dropped = map.PerformActionOnTile(cursorOnChunk, mouseIsOverBlock, ToolAction.MineBlock);
                        //        foreach (var drop in dropped)
                        //        {
                        //            player.AddItem(drop, 1);
                        //        }
                        //        lightingDirty = true;
                        //        player.UseCooldown = 200; // Standard block mining cooldown
                        //    }
                        //    else
                        //    {
                        //        LogMessage("Block ID " + mouseIsOverBlock + " was not present at chunk " + cursorOnChunk, Color.Red);
                        //    }
                        //}
                    }
                }
                //leave game
                if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || Keyboard.GetState().IsKeyDown(Keys.Escape))
                    Exit();
            }
        }

        private void PlaceBackgroundTile(Item item)
        {
            try
            {
                // Only Tiles can be placed as background (walls)
                if (item.IsTile)
                {
                    map.SetBackgroundTile(cursorOnChunk, mouseIsOverBlock, item.TileId);
                    player.UseCooldown = item.UseTime;
                }
            }
            catch (Exception ex)
            {
                LogMessage("Failed to set background: " + ex.Message, Color.Red);
            }
        }

        private void PlaceTile(Item item, int actionBarIndex)
        {
            if (map.PlaceTile(cursorOnChunk, mouseIsOverBlock, item.TileId))
            {
                player.RemoveItemFromSlot(actionBarIndex, 1);
                map.tileShadeMgr.MarkDirty();
                player.UseCooldown = item.UseTime;
            }
        }

        private void PlaceItem(Item item, int actionBarIndex)
        {
            if (map.PlaceItem(cursorOnChunk, mouseIsOverBlock, item))
            {
                player.RemoveItemFromSlot(actionBarIndex, 1);
                map.tileShadeMgr.MarkDirty();
            }
            // Also after a failed attempt, so holding the button doesn't flood the log
            player.UseCooldown = item.UseTime;
        }

        private void UseTool(Item item)
        {
            if (item.ToolAction == ToolAction.RangedWeapon)
            {
                if (item.RequiresAmmo)
                {
                    if (player.HasAmmo(item.RequiredAmmoType, out var ammoInvItem))
                    {
                        SpawnProjectile(player, item, ammoInvItem.Item);
                        player.ConsumeAmmo(item.RequiredAmmoType);
                        player.UseCooldown = item.UseTime;
                    }
                    else
                    {
                        LogMessage("No ammunition!", Color.Red, 1.7f);
                    }
                }
                else
                {
                    SpawnProjectile(player, item, item); // Self as ammo if none required? 
                    player.UseCooldown = item.UseTime;
                }
            }
            else if (item.ToolAction == ToolAction.MeleeWeapon)
            {
                // The damage is dealt during the swing, see Player.HitMobs
                player.Swing(item, Vector2.Transform(current_mouse.Position.ToVector2(), Matrix.Invert(camera.Transform)));
                player.UseCooldown = item.UseTime;
            }
            else
            {
                player.Swing(item, new Vector2((cursorGridX + 0.5f) * Global.TileSize, (cursorGridY + 0.5f) * Global.TileSize));

                var spilled = new List<Entity.Tiles.InventoryItem>();
                var dropped = map.PerformActionOnTile(cursorOnChunk, mouseIsOverBlock, item.ToolAction, item, spilled);
                foreach (var stack in spilled)
                {
                    PickupManager.Spawn(new Vector2((cursorGridX + 0.5f) * Global.TileSize, (cursorGridY + 0.5f) * Global.TileSize), stack.Item, stack.Quantity, player);
                }
                foreach (var drop in dropped)
                {
                    // Calculate start position for the pickup (center of the block)
                    // If multiple items drop, we might want to scatter them slightly, but for now exact center is fine.
                    // We need to re-fetch the tile coordinates because PerformActionOnTile might have removed the tile info from the map if it was destroyed?
                    // actually GetTileByGlobalId might fail if it's already gone/air? 
                    // PerformActionOnTile usually changes the tile ID to 0 (Air) but the object remains in the array.
                    
                    // We can use mouseIsOverBlock to get X/Y
                    // mouseIsOverBlock = (mouseX + mouseY) is wrong in the original code logic comment?
                    // Actually checking usage: map.GetTileByGlobalId(mouseIsOverBlock)
                    // Let's rely on the cursorGridX/Y which we saw in UpdateInputHandling:
                    // cursorGridX = (int)((cursorPosition.X) / Global.TileSize);
                    
                    Vector2 startPos = new Vector2(cursorGridX * Global.TileSize + Global.TileSize/2, cursorGridY * Global.TileSize + Global.TileSize/2);

                    PickupManager.Spawn(startPos, drop, 1, player);
                }
                player.UseCooldown = item.UseTime;
            }
        }
     
        /// <param name="tile">The tile that has the item, also when another tile it covers was clicked.</param>
        private void HandleInteraction(Item item, Entity.Tiles.Tile tile)
        {
            if (item.InteractionType == InteractionType.Crafting)
            {
                // Open Crafting UI
                //if (_craftingWindow == null)
                //{
                //    _craftingWindow = new CraftingWindow();
                //}

                //if (!_desktop.Widgets.Contains(_craftingWindow))
                //{
                //    _craftingWindow.Build(player, CraftingManager, "Crafting");
                //    _desktop.Widgets.Add(_craftingWindow);
                //}
                //_craftingWindow.Show(_desktop);
                _mainPanel.BuildAndDisplayCraftingWindow(player, CraftingManager, "Crafting");
            }
            else if (item.InteractionType == InteractionType.Container)
            {
                // Find tile at mouse position to get ContainerId
                var targetTile = map.GetTileByGlobalId(mouseIsOverBlock);
                if (targetTile != null)
                {
                    // If it's a multi-tile part, find the master tile
                    if (targetTile.MultiTileOffset != Point.Zero)
                    {
                        targetTile = map.GetTileAt(targetTile.X + targetTile.MultiTileOffset.X, targetTile.Y + targetTile.MultiTileOffset.Y);
                    }

                    if (targetTile != null && targetTile.ContainerId.HasValue)
                    {
                        var container = ContainerManager.GetContainer(targetTile.ContainerId.Value);
                        if (container != null)
                        {
                            //if (_containerInventoryWindow == null)
                            //{
                            //    _containerInventoryWindow = new ContainerInventoryWindow();
                            //}

                            //if (!_desktop.Widgets.Contains(_containerInventoryWindow))
                            //{
                            //    _containerInventoryWindow.BuildInventory(container.Items, item.Name);
                            //    _desktop.Widgets.Add(_containerInventoryWindow);
                            //}
                            //_containerInventoryWindow.Show(_desktop);
                            _mainPanel.BuildAndDisplayContainerInventory(container, item.Name);
                        }
                    }
                }
            }
            else if (item.InteractionType == InteractionType.Processing)
            {
                var station = StationManager.Get(tile.ContainerId);
                if (station != null) _mainPanel.ShowStation(station, item.Name);
            }
            else
            {
                LogMessage($"Interaction {item.InteractionType} not implemented yet.", Color.Yellow, 1.7f);
            }
        }

        private void HandleKeyboardEvents()
        {
            KeyboardState currentKeyboardState = Keyboard.GetState();

            // Only toggle if Enter was JUST pressed this frame
            if (currentKeyboardState.IsKeyDown(Keys.Enter) && _lastKeyboardState.IsKeyUp(Keys.Enter))
            {
                _mainPanel.ToggleCommand();
                player.InterruptInput = true;
            }

            _lastKeyboardState = currentKeyboardState;
        }
  
        public void GenericAction()
        {
            //map.GrowGrass(player.onChunk);
            if (!FeatureGenerator.GrowTree(map, player.OnChunk, player.OnBlock))
            {
                LogMessage("No room or soil for a tree here", Color.Orange);
            }
            //map.SetTile(cursorOnChunk, mouseIsOverBlock, 9);
        }
        private void OnScrollWheelChanged(int delta)
        {
            // raise event for external subscribers
            ScrollWheelChanged?.Invoke(delta);
            _mainPanel.ChangeActionBarSelectedItem(delta > 0 ? 1 : -1);
        }

        private void SpawnProjectile(Player player, Item weapon, Item ammo)
        {
            Vector2 playerCenter = player.GetPosition() + new Vector2(player.GetRectangle().Width / 2f, player.GetRectangle().Height / 2f);
            Vector2 cursorWorldPos = Vector2.Transform(new Vector2(current_mouse.Position.X, current_mouse.Position.Y), Matrix.Invert(camera.Transform));

            Vector2 direction = cursorWorldPos - playerCenter;
            if (direction != Vector2.Zero)
            {
                direction.Normalize();
            }
            else
            {
                direction = new Vector2(1, 0); // Default if cursor on player
            }

            // weapon.RangedVelocity is scaled to match game's pixel-per-second expectations
            Vector2 initialVelocity = direction * weapon.RangedVelocity * 100f;

            float maxDistance = weapon.RangedDistance * Global.TileSize;
            if (maxDistance <= 0) maxDistance = 2000f; // Default long distance if not set

            int totalDamage = weapon.WeaponDamage + ammo.WeaponDamage;
            float totalKnockback = weapon.WeaponKnockback + ammo.WeaponKnockback;

            Projectile projectile = new Projectile(ammo, playerCenter, initialVelocity, maxDistance, totalDamage, totalKnockback);
            projectiles.Add(projectile);
        }
        private void OnGameExiting(object sender, EventArgs e)
        {
            // Without a loaded map (leaving from the main menu) this would overwrite the save with an empty player
            if (Global.IsMapLoaded && map?.mapManager != null)
            {
                System.Diagnostics.Debug.WriteLine("Saving map before exit...");
                map.mapManager.SaveMap(player);
            }
        }
        #endregion

        /// <summary>The light at the centre of an entity.</summary>
        private Color GetLight(Entity.Entity entity)
        {
            Rectangle bounds = entity.GetRectangle();
            return map.GetLightAt(entity.GetPosition() + new Vector2(bounds.Width / 2f, bounds.Height / 2f));
        }

        #region Debug
        private void UpdateDebugInformation()
        {
            Vector2 worldPosition = Vector2.Transform(new Vector2(current_mouse.Position.X, current_mouse.Position.Y), Matrix.Invert(camera.Transform));

            string cameraPosition = string.Format("({0:0.0}, {1:0.0})", GraphicsDevice.Viewport.X, GraphicsDevice.Viewport.Y);
            string mapSize = map.Width + " x " + map.Height;
            string playerGrid = player.GridX + " x " + player.GridY;
            string cursorGrid = cursorGridX + " x " + cursorGridY;
            string isMoving = player.isMoving.ToString();
            string velocity = "x:" + player.velocity.X + " y:" + player.velocity.Y;
            string playerInside = player.OnBlock.ToString();
            string playerOnLayer = player.Layer.ToString();
            string playerSteppingOn = player.SteppingOn.ToString();
            string playerOnChunk = player.OnChunk.ToString();
            string playerOnSolidGround = player.IsOnSolidBlock.ToString();
            string mouseOnChunk = cursorOnChunk.ToString();
            string mousePos = worldPosition.X + " x " + worldPosition.Y;
            string mouseBlockIn = mouseIsOverBlock.ToString();

            TileMaster.Entity.Tiles.Tile block = null;
            if (IsActive)
            {
                block = map.GetTileAt(cursorGridX, cursorGridY);
            }

            _mainPanel.UpdateDebugInfo(
                cameraPosition, mapSize, playerGrid, cursorGrid,
                isMoving, velocity, playerInside, playerOnLayer,
                playerSteppingOn, playerOnChunk, playerOnSolidGround, mouseOnChunk,
                mousePos, mouseBlockIn, block);
        }
        private void DrawWithShadow(string text, Vector2 position, Color color)
        {
            spriteBatch.DrawString(_debugFont, text, position, Color.White);
        }
        /// <summary>
        /// Runs a grass tick (spread, die back, tall grass) on the loaded chunks.
        /// Texture and lighting updates follow through the map's modified-tile tracker.
        /// </summary>
        private void CheckChunkForUpdates()
        {
            if (map.Chunks == null) return;
            if (Global.updatePlayerChunkOnly)
            {
                map.grass.GrowGrass(player.OnChunk);
                return;
            }
            for (int i = 0; i < map.Chunks.Length; i++)
            {
                if (map.Chunks[i] != null)
                {
                    map.grass.GrowGrass(i + 1); // 1-based chunkId
                }
            }
        }
        #endregion

        #region Commands
        public void ProccessCommand(string command)
        {
            player.InterruptInput = false;
            var commandParts = (command.ToLower()).Split(' ');
            if (commandParts[0] == "add")
            {
                ProcessAdd(commandParts.Skip(1).ToArray());
            }
            if (commandParts[0] == "set")
            {
                ProcessSet(commandParts.Skip(1).ToArray());
            }
        }
        private void ProcessAdd(string[] commandParts)
        {
            if (commandParts.Length < 2)
            {
                LogMessage("Usage: add <entity>", Color.Red);
                return;
            }

            if (commandParts[0] == "tile")
            {
                AddTile(commandParts.Skip(1).ToArray());
            }
            else if (commandParts[0] == "item")
            {
                AddItem(commandParts.Skip(1).ToArray());
            }
            else if (commandParts[0] == "mob")
            {
                AddMob(commandParts.Skip(1).ToArray());
            }
        }
        private void ProcessSet(string[] commandParts)
        {
            if (commandParts.Length < 2)
            {
                LogMessage("Usage: set <tile|time> <value>", Color.Red);
                return;
            }

            if (commandParts[0] == "tile")
            {
                AddTile(commandParts.Skip(1).ToArray());
            }
            else if (commandParts[0] == "time")
            {
                if (DayNightCycle.TryParseTime(commandParts[1], out float timeOfDay))
                {
                    map.dayNight.TimeOfDay = timeOfDay;
                    LogMessage($"Time set to {map.dayNight}", Color.Green);
                }
                else
                {
                    LogMessage("Usage: set time <dawn|day|noon|dusk|night|midnight|hh:mm>", Color.Red);
                }
            }
        }
        private void AddTile(string[] commandParts)
        {
            if (commandParts.Length < 2)
            {
                LogMessage("Usage: add tile <tileId> (<x>,<y>)", Color.Red);
                return;
            }
            try
            {
                int tileId = int.Parse(commandParts[0]);
                var coordinates = GetCoordinatesFromString(commandParts[1]);
                var testTile = map.GetTileAt(coordinates.Item1, coordinates.Item2);
                map.SetTile(testTile.ChunkId, testTile.GlobalId, tileId);
                LogMessage($"Added tile {tileId} at block {testTile.GlobalId} on chunk {testTile.ChunkId}", Color.Green);
            }
            catch (Exception ex)
            {
                LogMessage("Error adding tile: " + ex.Message, Color.Red);
            }
        }

        private void AddItem(string[] commandParts)
        {
            if (commandParts.Length < 2)
            {
                LogMessage("Usage: add item <name> (<x>,<y>)", Color.Red);
                return;
            }
            try
            {
                var item = commandParts[0];
                var coordinates = GetCoordinatesFromString(commandParts[1]);

                var testTile = map.GetTileAt(coordinates.Item1, coordinates.Item2);
                if (testTile != null)
                {
                    var torch = Global.ReferenceItems[(int)Items.Torch];
                    map.PlaceItem(cursorOnChunk, mouseIsOverBlock, torch);
                }



            }
            catch (Exception ex)
            {
                Game.LogMessage("TEST FAILED: " + ex.Message, Color.Red, 8f);
            }
        }

        private void AddMob(string[] commandParts)
        {
            var coordinates = GetCoordinatesFromString(commandParts[1]);
            Vector2 position = new Vector2(coordinates.Item1 * Global.TileSize, coordinates.Item2 * Global.TileSize);
            int mobId = Convert.ToInt32(commandParts[0]);
            // "add mob 2 cur item": always with the item it can carry
            bool? holdsItem = commandParts.Length > 2 && commandParts[2] == "item" ? true : null;
            mobManager.Spawn(Global.ReferenceMobs[mobId], position, holdsItem);
        }



        (int, int) GetCoordinatesFromString(string coordinates)
        {
            if (coordinates == "cursor" || coordinates == "cur" || coordinates == "c")
            {
                return (cursorGridX, cursorGridY);
            }
            //extract x, y from string (format: x,y)
            Match match = Regex.Match(coordinates, @"\((\d+),(\d+)\)");

            if (match.Success)
            {
                int x = int.Parse(match.Groups[1].Value);
                int y = int.Parse(match.Groups[2].Value);
                return (x, y);
            }
            return (0, 0);

        }
    }
    #endregion
}