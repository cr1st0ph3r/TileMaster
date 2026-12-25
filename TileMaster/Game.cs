using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Myra;
using Myra.Graphics2D.TextureAtlases;
using Myra.Graphics2D.UI;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Helper;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.Model;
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
        /// <summary>What the player chose in the settings menu.</summary>
        public GameSettings Settings { get; }
        private bool _settingsChanged;
        /// <summary>Size of the window when it is not in full screen.</summary>
        private readonly Point _windowedSize = new Point(Global.WindowWidth, Global.WindowHeight);
        /// <summary>Distance from the corner of the display to the window when it is not in full screen.</summary>
        private const int WindowedMargin = 50;
        private SpriteBatch spriteBatch;
        private Map.TileBatch tileBatch;
        private Map.Map map;
        public Player player;
        private SpriteFont _debugFont;
        private Desktop _desktop;
        private MouseState current_mouse;
        private MouseState previous_mouse;
        // The stack at the cursor ran out with the button still down
        private bool _waitForLeftRelease;
        /// <summary>Where the mouse is in the world, in pixels.</summary>
        private Vector2 _cursorPosition;
        private KeyboardState _lastKeyboardState;
        /// <summary>The steps in which the logic of the game runs, see <see cref="Simulate"/>.</summary>
        private readonly FixedStepClock _clock = new FixedStepClock();
        private readonly StepInput _stepInput = new StepInput();
        private int cursorOnChunk = 0;
        private int lastPlayerChunk = 0;
        public IReadOnlyList<Mob> Mobs => mobManager?.Mobs;
        private MobManager mobManager;
        /// <summary>The creation of a world, on another thread. Null if there is none going on.</summary>
        private Task _worldCreation;
        /// <summary>The last save while playing, on another thread. It never fails: see <see cref="_saveErrors"/>.</summary>
        private Task _saving = Task.CompletedTask;
        /// <summary>Why saves failed, from the threads they ran on, to tell the player.</summary>
        private readonly ConcurrentQueue<string> _saveErrors = new ConcurrentQueue<string>();
        /// <summary>Milliseconds of play between automatic saves, which is the most that a crash can undo.</summary>
        private const float AutosaveTime = 2 * 60 * 1000;
        private float _autosaveTimer = AutosaveTime;
        private Mob hoveredMob;
        /// <summary>The landscape behind the menu. Apart from the one of the world, which is replaced each time one is entered.</summary>
        private BackgroundManager _menuBackground;
        private float _menuCameraX;
        /// <summary>Pixels per second. The hills move slower, each layer at its own speed.</summary>
        private const float MenuCameraSpeed = 45f;
        private List<Projectile> projectiles;
        //TODO remover
        private int cursorGridX = 0;
        private int cursorGridY = 0;

        private TextureRegion _cachedHeldItemTexture;
        private string _cachedHeldItemIcon;

        //timers
        float timer2s = 1500;
        const float TIMER2S = 2500;
        float timer100ms = 0;
        const float TIMER_100MS = 100;
        /// <summary>Milliseconds between checks of the biome the player is in, which counts the blocks around.</summary>
        const float BiomeCheckTime = 500;
        float biomeCheckTimer = 0;
        private Biome? playerBiome;
        // Extra tiles drawn around the screen so multi-tile items whose master tile is just off-screen still show
        const int DrawMarginTiles = 4;

        public CraftingManager CraftingManager { get; private set; }

        /// <summary>
        /// messages
        /// </summary>
        private List<Misc.Message> Messages;

        /// <summary>What is being announced to the player, or null.</summary>
        private Misc.Banner _banner;
        private SpriteFont _bannerFont;

        #region Managers
        /// <summary>
        /// Background manager
        /// </summary>
        BackgroundManager backgroundManager;

        /// <summary>
        /// Milliseconds between the background blocks the hammer removes. Changing slopes is slower, to not skip the wanted one.
        /// </summary>
        private const int BackgroundHammerTime = 250;

        /// <summary>
        /// Damage number manager
        /// </summary>
        public DamageNumberManager DamageNumberManager;
        public PickupManager PickupManager;
        private SoundManager soundManager;
        private RainManager rainManager;
        #endregion

        #endregion

        public Game()
        {
            graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";
            _game = this;
            // Below 10 FPS the game slows down instead of catching up, which would make the next frame slow as well
            MaxElapsedTime = TimeSpan.FromMilliseconds(100);
            //show or hide title bar
            Window.IsBorderless = true;
            Settings = GameSettings.Load(GameSettings.FileLocation);
            ApplySettings();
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

        public void OnSettingsChanged()
        {
            SaveSettings();
            // Applied on the next update: the UI handles its input while drawing, when the device can't be reset
            _settingsChanged = true;
        }

        /// <summary>Apart from the other settings, because those reset the graphics device.</summary>
        public void OnVolumeChanged()
        {
            SaveSettings();
            ApplyVolume();
        }

        /// <summary>Takes effect right away in the world being played, if any.</summary>
        public void OnDifficultyChanged()
        {
            SaveSettings();
            if (mobManager != null) mobManager.Difficulty = Settings.Difficulty;
        }

        private void SaveSettings()
        {
            if (!Settings.Save(GameSettings.FileLocation)) LogMessage("The settings could not be saved", Color.Red);
        }

        private void ApplyVolume()
        {
            SoundEffect.MasterVolume = Settings.MasterVolume / 100f;
            soundManager.AmbienceVolume = Settings.AmbienceVolume / 100f;
        }

        /// <summary>Sets up the window, VSync and the framerate as the settings say. The graphics device follows with ApplyChanges.</summary>
        private void ApplySettings()
        {
            graphics.SynchronizeWithVerticalRetrace = Settings.VSync;

            // Without a cap there is no fixed step: the framerate is only limited by VSync, to the refresh rate of the display
            IsFixedTimeStep = Settings.FrameRateCap > 0;
            if (IsFixedTimeStep) TargetElapsedTime = TimeSpan.FromSeconds(1.0 / Settings.FrameRateCap);

            // Full screen is a borderless window that covers the display. It doesn't change the resolution, and switching
            // to other programs is instant
            var display = System.Windows.Forms.Screen.FromHandle(Window.Handle).Bounds;
            var size = Settings.FullScreen ? new Point(display.Width, display.Height) : _windowedSize;
            int margin = Settings.FullScreen ? 0 : WindowedMargin;
            Global.WindowWidth = graphics.PreferredBackBufferWidth = size.X;
            Global.WindowHeight = graphics.PreferredBackBufferHeight = size.Y;
            Window.Position = new Point(display.X + margin, display.Y + margin);
        }

        private void OnScreenSizeChanged()
        {
            camera.SetViewport(GraphicsDevice.Viewport);
            // The game can be paused, when the camera doesn't follow the player
            if (Global.IsMapLoaded) camera.Update(player.DrawPosition, map.Width, map.Height);
            _mainPanel.UpdateLayout();
        }

        public void Pause() => SetState(GameState.Paused);

        public void Resume() => SetState(GameState.Running);

        private void SetState(GameState state)
        {
            _state = state;
            // What was pressed before a pause must not count after it
            _stepInput.Clear();
            _mainPanel.UpdateState(state);
        }

        /// <summary>Creates a world in a new file, and enters it once it is ready.</summary>
        public void CreateWorld(WorldSize size)
        {
            SaveDataManager.CurrentWorld = SaveDataManager.GetNewWorldName();
            Global.SetMapSize(size.Width, size.Height);
            ResetWorld();
            SetState(GameState.Loading);
            var mapManager = map.mapManager;
            // On another thread, to not block the UI
            _worldCreation = Task.Run(() => mapManager.GenerateMap(_mainPanel.InitializeLoadProgress));
        }

        /// <summary>Enters a saved world, see <see cref="SavedWorld.FileName"/>.</summary>
        public void LoadWorld(string fileName)
        {
            _saving.Wait();
            SaveDataManager.CurrentWorld = fileName;
            ResetWorld();
            EnterWorld();
        }

        private void UpdateWorldCreation()
        {
            if (!_worldCreation.IsCompleted) return;

            var error = _worldCreation.Exception;
            _worldCreation = null;
            _mainPanel.HideLoadProgress();
            if (error == null) EnterWorld();
            else ReturnToMenu($"The world could not be created: {error.InnerException.Message}");
        }

        /// <summary>Loads the current world and starts playing in it.</summary>
        private void EnterWorld()
        {
            try
            {
                map.mapManager.LoadMap(player);
            }
            catch (Exception e)
            {
                ReturnToMenu($"The world could not be loaded: {e.Message}");
                return;
            }
            // Initial chunk update to load area around player
            map.mapManager.UpdateChunks(player.GetPosition());
            _mainPanel.BuildActionBar(player);
            _mainPanel.BuildPlayerInventory(player);
            SetState(GameState.Running);
        }

        /// <summary>Saves the world and goes back to the main menu.</summary>
        public void ExitToMenu()
        {
            if (Global.IsMapLoaded)
            {
                try
                {
                    SaveBeforeLeaving();
                }
                catch (Exception e)
                {
                    // Stay in the world, or everything since the last save would be lost
                    LogMessage($"The world could not be saved: {e.Message}", Color.Red);
                    return;
                }
            }
            ReturnToMenu();
        }

        /// <param name="message">Shown in the menu, if something went wrong.</param>
        private void ReturnToMenu(string message = null)
        {
            _mainPanel.CloseAll();
            ResetWorld();
            SetState(GameState.Menu);
            _mainPanel.ShowMenuMessage(message);
        }

        /// <summary>
        /// Replaces everything that belongs to a world, so that nothing of the last one is left in the next,
        /// not even the chunks that are still being loaded on other threads.
        /// </summary>
        private void ResetWorld()
        {
            Global.IsMapLoaded = false;
            Global.HeldItem = null;
            map = new Map.Map();
            player = new Player();
            player.Load(Content);
            player.Hurt += () => soundManager.Play(Sound.PlayerHurt);
            player.AgeReached += AnnounceAge;
            map.falling.IsAreaInUse = map.water.IsAreaInUse = area => area.Intersects(player.GetRectangle()) || mobManager.Mobs.Any(mob => area.Intersects(mob.GetRectangle()));

            backgroundManager?.Dispose();
            backgroundManager = new BackgroundManager();
            backgroundManager.Load(Content, GraphicsDevice, player, map.dayNight, map.weather);
            mobManager = new MobManager(map, player, Content) { Difficulty = Settings.Difficulty };
            mobManager.SoundMade += (mob, sound) => soundManager.PlayAt(sound, mob.GetRectangle().Center.ToVector2(), player.GetRectangle().Center.ToVector2());
            map.BlockHit += (tileId, position) =>
            {
                if (SoundManager.GetHitSound(tileId) is Sound sound)
                    soundManager.PlayAt(sound, (position.ToVector2() + new Vector2(0.5f)) * Global.TileSize, player.GetRectangle().Center.ToVector2());
            };
            rainManager = new RainManager(map);
            DamageNumberManager = new DamageNumberManager();
            PickupManager.SetItems(null, player);
            soundManager.StopBackground();

            projectiles.Clear();
            Messages.Clear();
            _banner = null;
            hoveredMob = null;
            playerBiome = null;
            lastPlayerChunk = 0;
            _autosaveTimer = AutosaveTime;
            _clock.Reset();
            _stepInput.Clear();
        }

        /// <summary>Saves the world as it is now, while the game goes on. The player is only told if it fails.</summary>
        private void Autosave()
        {
            _autosaveTimer = AutosaveTime;
            var mapManager = map.mapManager;
            WorldSnapshot snapshot;
            try
            {
                snapshot = mapManager.TakeSnapshot(player, onlyModified: true);
            }
            catch (Exception e)
            {
                _saveErrors.Enqueue(e.Message);
                return;
            }

            _saving = Task.Run(() =>
            {
                try
                {
                    mapManager.WriteSnapshot(snapshot);
                }
                catch (Exception e)
                {
                    _saveErrors.Enqueue(e.Message);
                }
            });
        }

        #region Game Overrides
        protected override void Initialize()
        {
            IsMouseVisible = true;
            this.Exiting += OnGameExiting;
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
            _bannerFont = Content.Load<SpriteFont>("Fonts/BannerFont");
            Messages = new List<Misc.Message>();

            _desktop = new Desktop
            {
                // HasExternalTextInput = true
            };
            _mainPanel = new MainPanel();

            _desktop.Root = _mainPanel;

            _mainPanel.ShowWindows();

            var menuTime = new DayNightCycle();
            _menuBackground = new BackgroundManager();
            _menuBackground.Load(Content, GraphicsDevice, new Player(), menuTime, new WeatherCycle(menuTime));

            //load tile data
            Global.ReferenceTiles = DataLoader.LoadTilesTypes(Content);
            //load item data
            Global.ReferenceItems = DataLoader.LoadItems(Content);
            Global.ItemSets = DataLoader.LoadItemSets(Global.ReferenceItems);
            //load recipes, which refer to the items
            CraftingManager = new CraftingManager();
            //load mob data, which refers to the items
            Global.ReferenceMobs = DataLoader.LoadMobs(Global.ReferenceItems);
            //load atlas map
            Global.AtlasMap = DataLoader.LoadTileMap();
            // the atlas plus every composed grass, tree and moss tile (see GrassAutotile, TreeAutotile and MossAutotile)
            Global.Atlas = Map.GrassAutotile.BuildAtlas(GraphicsDevice, Content.Load<Texture2D>("Atlas"));

            PickupManager = new PickupManager(this);
            soundManager = new SoundManager(Content);
            ApplyVolume();
            PickupManager.PickedUp += () => soundManager.Play(Sound.ItemPickup);
            ResetWorld();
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
            while (_saveErrors.TryDequeue(out string error)) LogMessage($"The world could not be saved: {error}", Color.Red);

            if (_settingsChanged)
            {
                _settingsChanged = false;
                ApplySettings();
                graphics.ApplyChanges();
                OnScreenSizeChanged();
            }

            if (_state == GameState.Menu)
            {
                updateMenuState(gameTime);
                HandleMenuInput();
            }

            else if (_state == GameState.Loading)
            {
                updateMenuState(gameTime);
                UpdateWorldCreation();
            }

            else if (_state == GameState.Paused)
            {
                HandleMenuInput();
            }

            else if (_state == GameState.Running && Global.IsMapLoaded)
            {
                updateRunningState(gameTime);
            }

            base.Update(gameTime);
        }
        void updateMenuState(GameTime gameTime)
        {
            _menuCameraX += MenuCameraSpeed * (float)gameTime.ElapsedGameTime.TotalSeconds;
            // From a screen away from the edge of the world, where the camera would stop
            camera.Update(new Vector2(Global.WindowWidth + _menuCameraX, _menuBackground.GetScenicCameraY()), int.MaxValue, int.MaxValue);
            _menuBackground.Update(gameTime, null);
        }
        /// <summary>
        /// Runs once per frame. What the framerate must not change belongs in <see cref="Simulate"/>; here is the input,
        /// the interface, and what is only seen or heard.
        /// </summary>
        void updateRunningState(GameTime gameTime)
        {
            // Process pending chunk loads/unloads
            map.mapManager.ProcessPendingChunks();
            
            // Input handling
            UpdateInputHandling(gameTime);
            // Paused, or left the world
            if (_state != GameState.Running) return;

            _clock.Add(gameTime.ElapsedGameTime);
            while (_clock.TryStep(out var step)) Simulate(step);

            player.SetDrawMoment(_clock.Alpha);
            foreach (var mob in mobManager.Mobs) mob.SetDrawMoment(_clock.Alpha);
            foreach (var projectile in projectiles) projectile.SetDrawMoment(_clock.Alpha);
            camera.Update(player.DrawPosition, map.Width, map.Height);

            _mainPanel.HealthBar.SetHealth(player.Health, player.MaxHealth);
            _mainPanel.DebuffBar.SetDebuffs(player.Debuffs);
            rainManager.Update(gameTime, camera.VisibleArea, map.weather.RainAmount);
            //update background
            backgroundManager.Update(gameTime, playerBiome);
            float elapsed = (float)gameTime.ElapsedGameTime.TotalMilliseconds;
            timer100ms -= elapsed;
            if (timer100ms < 0)
            {
                UpdateEvery100ms(gameTime);
                timer100ms = TIMER_100MS;
            }

            _mainPanel.UpdateItemWindows(current_mouse, previous_mouse, player);
            _mainPanel.UpdateItemInfo(current_mouse, CraftingManager.Recipes);

            // The item at the cursor or else the selected one is in the hand of the player, and lights the way if it is a torch or a lantern
            player.HeldItem = player.GetItemInSlot(Player.GetSlotInUse(_mainPanel.SelectedItem))?.Item;
            var carriedLights = mobManager.GetLights();
            carriedLights.AddRange(player.GetLights());
            foreach (var projectile in projectiles)
            {
                if (projectile.GetLight() is LightSource projectileLight) carriedLights.Add(projectileLight);
            }

            // Before the next pass starts, which would change the light while it is read
            var visibleTiles = camera.GetVisibleTileBounds();
            if (map.tileShadeMgr.TakeFinishedPass(visibleTiles)) map.explored.Reveal(map, visibleTiles);
            _mainPanel.UpdateWorldMap(map.explored, player);

            // Lighting runs on a worker thread, only when tiles or the sunlight changed, the view moved, or torches flicker or are carried around
            map.tileShadeMgr.Update(gameTime, player.Layer, visibleTiles, map.weather.Sunlight, carriedLights);
            soundManager.UpdateCaveDrops(gameTime, player.Layer);
            soundManager.UpdateBackground(gameTime, SoundManager.GetAmbience(player.Layer, playerBiome, map.weather.IsRaining), !map.dayNight.IsSunUp);
            DamageNumberManager.Update(gameTime);

            // Between two steps, when nothing is halfway from one place to another
            _autosaveTimer -= elapsed;
            if (_autosaveTimer <= 0 && _saving.IsCompleted) Autosave();
        }

        /// <summary>
        /// One step of the logic of the game. Always takes <see cref="FixedStepClock.Step"/>, so the world does the same at any framerate:
        /// a frame can have several steps, or none.
        /// </summary>
        private void Simulate(GameTime step)
        {
            player.RememberPosition();
            foreach (var mob in mobManager.Mobs) mob.RememberPosition();
            foreach (var projectile in projectiles) projectile.RememberPosition();

            if (_stepInput.TakeUse(out bool isClick) && !_waitForLeftRelease) UseHeldItem(isClick);
            //updates player           
            player.Update(step, map, _stepInput.TakeKeyboard());
            player.HitMobs(mobManager.Mobs, map);
                 
            // Check if player changed chunk to update loaded areas
            if (player.OnChunk != lastPlayerChunk)
            {
                map.mapManager.UpdateChunks(player.GetPosition());
                lastPlayerChunk = player.OnChunk;
                LogMessage($"Updated chunks around chunk {player.OnChunk}", Color.LightGreen);
            }

            // Where the player really is. For drawing, it is moved again after the steps
            camera.Update(player.GetPosition(), map.Width, map.Height);

            //update mobs
            foreach (var (item, quantity, position) in mobManager.Update(step, camera.VisibleArea, camera.GetPersistenceArea(Global.MobPersistenceMarginFraction)))
            {
                PickupManager.Spawn(position, item, quantity, player);
            }
            if (player.Health <= 0)
            {
                RespawnPlayer();
            }
            //update projectiles
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                var projectile = projectiles[i];
                projectile.Update(step, map);
                if (projectile.CanBeCollected(player, map))
                {
                    PickupManager.Spawn(projectile.GetRectangle().Center.ToVector2(), projectile.AmmunitionItem, 1, player);
                    projectile.IsActive = false;
                }
                if (!projectile.IsActive)
                {
                    projectiles.RemoveAt(i);
                }
            }

            float elapsed = (float)step.ElapsedGameTime.TotalMilliseconds;
            biomeCheckTimer -= elapsed;
            if (biomeCheckTimer <= 0)
            {
                biomeCheckTimer = BiomeCheckTime;
                playerBiome = BiomeFinder.GetSurfaceBiome(map, player.GridX, player.GridY); // for the landscape, the weather and the sounds
            }
            map.dayNight.Update(step);
            map.weather.Update(step, playerBiome);
            timer2s -= elapsed;
            if (timer2s < 0)
            {
                UpdateEvery2000ms(step);
                timer2s = TIMER2S;
            }

            if (StationManager.Update(step.ElapsedGameTime.TotalSeconds, CraftingManager.Recipes))
            {
                // A fire was lit or went out
                map.tileShadeMgr.MarkDirty();
            }
            map.water.Update(step);
            map.falling.Update(step);
            map.saplings.Update(step.ElapsedGameTime.TotalSeconds);
            foreach (var (item, quantity, tile) in map.UpdateModifiedTiles())
            {
                // Felled trees and torches whose block was removed drop as items, like mined blocks
                PickupManager.Spawn(new Vector2((tile.X + 0.5f) * Global.TileSize, (tile.Y + 0.5f) * Global.TileSize), item, quantity, player);
            }
            PickupManager.Update(step, map);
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
            if (_state != GameState.Running) return;

            HandleKeyboardEvents();
            _stepInput.SetKeyboard(_lastKeyboardState);
            Vector2 cursorPosition = _cursorPosition = Vector2.Transform(new Vector2(current_mouse.Position.X, current_mouse.Position.Y), Matrix.Invert(camera.Transform));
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
                Vector2 mobScreenPos = Vector2.Transform(mob.DrawPosition, camera.Transform);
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

            if (_state == GameState.Menu || _state == GameState.Loading)
            {
                _menuBackground.Draw(gameTime, spriteBatch, camera.Transform);
            }
            else
            {
                backgroundManager.Draw(gameTime, spriteBatch, camera.Transform);

                bool drawMap = Global.IsMapLoaded;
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
                rainManager.Draw(spriteBatch, map.weather.Sunlight);

                if (hoveredMob != null && _state == GameState.Running)
                {
                    hoveredMob.DrawHealthDisplay(spriteBatch, _debugFont, hoveredMob.DrawPosition);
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
                PickupManager.Draw(spriteBatch, map, _clock.Alpha);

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
                        if (_state != GameState.Paused) mess.SecondsLeft -= (float)gameTime.ElapsedGameTime.TotalSeconds;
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
            DrawBanner((float)gameTime.ElapsedGameTime.TotalSeconds);

            // Draw Held Item
            if (Global.HeldItem != null && _state != GameState.Paused)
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
            if (!IsActive) _stepInput.ClearUse();
            if (IsActive)
            {
                if (current_mouse.LeftButton == ButtonState.Released) _waitForLeftRelease = false;

                // The item is used in the next step of the game
                bool isUsing = !_waitForLeftRelease && current_mouse.LeftButton == ButtonState.Pressed && _desktop.IsMouseOverGUI == false;
                _stepInput.SetUse(isUsing, isUsing && previous_mouse.LeftButton == ButtonState.Released);
                if (!isUsing && current_mouse.RightButton == ButtonState.Pressed && _desktop.IsMouseOverGUI == false && previous_mouse.RightButton == ButtonState.Released)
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
                            if (player.CanReach(new Point(targetTile.X, targetTile.Y)))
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
                //leave game
                if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed)
                    ExitToMenu();
            }
        }

        /// <summary>Uses the item at the cursor or else the selected one, if it is ready.</summary>
        /// <param name="isClick">Whether the button was just pressed, instead of being held.</param>
        private void UseHeldItem(bool isClick)
        {
            int slotIndex = Player.GetSlotInUse(_mainPanel.SelectedItem);
            var inventoryItem = player.GetItemInSlot(slotIndex);
            if (inventoryItem is null)
            {
                //no item selected
                return;
            }
            var item = inventoryItem.Item;

            if (player.UseCooldown <= 0)
            {
                try
                {
                    // Only blocks and the hammer work on the background. Everything else is used as always
                    bool onBackground = _mainPanel.IsBackgroundMode;
                    if (onBackground && item.IsTile && Global.ReferenceTiles[item.TileId].IsSolid)
                    {
                        PlaceBackgroundTile(item, slotIndex);
                    }
                    else if (onBackground && item.IsTool && item.ToolAction == ToolAction.TransformBlock)
                    {
                        RemoveBackgroundTile(item);
                    }
                    else if (item.IsTile)
                    {
                        PlaceTile(item, slotIndex);
                    }
                    else if (item.IsPlaceable)
                    {
                        PlaceItem(item, slotIndex);
                    }
                    else if (item.IsTool)
                    {
                        if (item.ToolAction != ToolAction.Bucket) UseTool(item);
                        // Once per click, or holding the button would fill and empty it over and over
                        else if (isClick) UseBucket(item, slotIndex);
                    }
                }
                catch (Exception e)
                {
                    LogMessage($"Error using item:{e.Message}", Color.Red);
                }
                // Or the selected item would be used next, like a pickaxe on what was just placed
                if (slotIndex == Player.CursorSlot && Global.HeldItem == null) _waitForLeftRelease = true;
            }
        }

        private void PlaceBackgroundTile(Item item, int slotIndex)
        {
            if (map.PlaceBackgroundTile(mouseIsOverBlock, item.TileId))
            {
                player.RemoveItemFromSlot(slotIndex, 1);
                player.UseCooldown = item.UseTime;
            }
            else if (FallingBlockManager.Falls(item.TileId))
            {
                LogMessage($"{item.Name} does not hold in the background.", Color.Yellow, 1.7f);
            }
        }

        private void RemoveBackgroundTile(Item hammer)
        {
            var center = new Vector2((cursorGridX + 0.5f) * Global.TileSize, (cursorGridY + 0.5f) * Global.TileSize);
            player.Swing(hammer, center);
            foreach (var drop in map.RemoveBackgroundTile(mouseIsOverBlock).GroupBy(i => i))
            {
                PickupManager.Spawn(center, drop.Key, drop.Count(), player);
            }
            player.UseCooldown = BackgroundHammerTime;
        }

        private void PlaceTile(Item item, int slotIndex)
        {
            if (map.PlaceTile(cursorOnChunk, mouseIsOverBlock, item.TileId))
            {
                player.RemoveItemFromSlot(slotIndex, 1);
                map.tileShadeMgr.MarkDirty();
                player.UseCooldown = item.UseTime;
            }
            else if (TreeSpecies.FromSapling(item.TileId) is TreeSpecies species)
            {
                string soil = species == TreeSpecies.Fungal ? "fungal grass" : species.GrowsOn((int)TileType.Sand) ? "grass, sand or snow" : "grass";
                string seed = species == TreeSpecies.Fungal ? "Fungus" : species == TreeSpecies.Common ? "Tree seeds" : "Ipe seeds";
                LogMessage($"{seed} can only be planted on flat {soil} with nothing above it.", Color.Yellow, 1.7f);
            }
            else if (item.TileId == (int)TileType.Cactus)
            {
                LogMessage("Cacti can only be planted on flat sand, with nothing above it and no other cactus next to it.", Color.Yellow, 1.7f);
            }
        }

        private void PlaceItem(Item item, int slotIndex)
        {
            if (map.PlaceItem(cursorOnChunk, mouseIsOverBlock, item))
            {
                player.RemoveItemFromSlot(slotIndex, 1);
                map.tileShadeMgr.MarkDirty();
            }
            // Also after a failed attempt, so holding the button doesn't flood the log
            player.UseCooldown = item.UseTime;
        }

        /// <summary>Fills an empty bucket with the liquid under the cursor, or pours a full one there.</summary>
        private void UseBucket(Item bucket, int slotIndex)
        {
            var tile = map.GetTileAt(cursorGridX, cursorGridY);
            if (tile == null) return;
            if (!player.CanReach(new Point(tile.X, tile.Y)))
            {
                LogMessage("You are too far away!", Color.Yellow, 1.7f);
                return;
            }

            LiquidType content; // after using it
            if (bucket.BucketLiquid == LiquidType.None)
            {
                if (!map.water.TryFillBucket(tile, out content))
                {
                    if (tile.Water > 0) LogMessage("There is not enough here to fill the bucket.", Color.Yellow, 1.7f);
                    return;
                }
            }
            else
            {
                content = LiquidType.None;
                if (!map.water.TryEmptyBucket(tile, bucket.BucketLiquid))
                {
                    LogMessage("The bucket can't be emptied here.", Color.Yellow, 1.7f);
                    return;
                }
            }

            var newBucket = Global.ReferenceItems.First(i => i.ToolAction == ToolAction.Bucket && i.BucketLiquid == content);
            if (!player.ReplaceItemInSlot(slotIndex, newBucket)) PickupManager.Spawn(player.GetRectangle().Center.ToVector2(), newBucket, 1, player);
            player.UseCooldown = bucket.UseTime;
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
                player.Swing(item, _cursorPosition);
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
                foreach (var drop in dropped.GroupBy(i => i))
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

                    PickupManager.Spawn(startPos, drop.Key, drop.Count(), player);
                }
                player.UseCooldown = item.UseTime;
            }
        }
     
        /// <param name="tile">The tile that has the item, also when another tile it covers was clicked.</param>
        private void HandleInteraction(Item item, Entity.Tiles.Tile tile)
        {
            var position = new Point(tile.X, tile.Y);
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
                _mainPanel.BuildAndDisplayCraftingWindow(player, CraftingManager, item.Name, position);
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
                            _mainPanel.BuildAndDisplayContainerInventory(player, container, item.Name, position);
                        }
                    }
                }
            }
            else if (item.InteractionType == InteractionType.Processing)
            {
                var station = StationManager.Get(tile.ContainerId);
                if (station != null) _mainPanel.ShowStation(station, item.Name, position);
            }
            else if (item.InteractionType == InteractionType.Door)
            {
                if (!map.ToggleDoor(tile)) LogMessage("Something is in the way of the door.", Color.Yellow, 1.7f);
            }
            else
            {
                LogMessage($"Interaction {item.InteractionType} not implemented yet.", Color.Yellow, 1.7f);
            }
        }

        private void HandleKeyboardEvents()
        {
            KeyboardState currentKeyboardState = Keyboard.GetState();

            // Also while a command is being typed, which it cancels
            if (IsActive && _state == GameState.Running && currentKeyboardState.IsKeyDown(Keys.Escape) && _lastKeyboardState.IsKeyUp(Keys.Escape))
            {
                player.InterruptInput = false;
                if (!_mainPanel.CloseAll()) Pause();
            }
            // Only toggle if Enter was JUST pressed this frame
            else if (currentKeyboardState.IsKeyDown(Keys.Enter) && _lastKeyboardState.IsKeyUp(Keys.Enter))
            {
                _mainPanel.ToggleCommand();
                player.InterruptInput = true;
            }
            // Not while a command is being typed
            else if (IsActive && !player.InterruptInput && currentKeyboardState.IsKeyDown(Keys.C) && _lastKeyboardState.IsKeyUp(Keys.C))
            {
                _mainPanel.ToggleHandCrafting(player, CraftingManager);
            }
            else if (IsActive && _state == GameState.Running && !player.InterruptInput && currentKeyboardState.IsKeyDown(Keys.E) && _lastKeyboardState.IsKeyUp(Keys.E))
            {
                _mainPanel.ToggleInventory();
            }
            else if (IsActive && _state == GameState.Running && !player.InterruptInput && currentKeyboardState.IsKeyDown(Keys.B) && _lastKeyboardState.IsKeyUp(Keys.B))
            {
                _mainPanel.ToggleBackgroundMode();
            }
            else if (IsActive && _state == GameState.Running && !player.InterruptInput && currentKeyboardState.IsKeyDown(Keys.M) && _lastKeyboardState.IsKeyUp(Keys.M))
            {
                _mainPanel.ToggleWorldMap();
            }
            else if (IsActive && _state == GameState.Running && !player.InterruptInput && InputHelper.GetPressedActionBarSlot(currentKeyboardState, _lastKeyboardState) is int slot)
            {
                _mainPanel.SelectActionBarItem(slot);
            }

            _lastKeyboardState = currentKeyboardState;
        }
  
        /// <summary>In the main menu and while paused, Esc goes one step back: from the settings or the list of worlds to the menu, and from the pause menu to the game.</summary>
        private void HandleMenuInput()
        {
            KeyboardState currentKeyboardState = Keyboard.GetState();
            if (IsActive && currentKeyboardState.IsKeyDown(Keys.Escape) && _lastKeyboardState.IsKeyUp(Keys.Escape))
            {
                if (!_mainPanel.GoBack() && _state == GameState.Paused) Resume();
            }
            _lastKeyboardState = currentKeyboardState;
            // So that scrolling and clicking in the menus does nothing in the game afterwards
            current_mouse = Mouse.GetState();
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
            Vector2 direction = _cursorPosition - playerCenter;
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
                SaveBeforeLeaving();
            }
        }

        private void SaveBeforeLeaving()
        {
            _saving.Wait();
            ReturnHeldItem();
            map.mapManager.SaveMap(player);
        }
        #endregion

        /// <summary>Puts the item at the cursor back in the inventory, or on the ground if it is full. It would not be saved otherwise.</summary>
        private void ReturnHeldItem()
        {
            var held = Global.HeldItem;
            if (held == null) return;

            Global.HeldItem = null;
            int left = player.AddItem(held.Item, held.Quantity);
            if (left > 0) PickupManager.Spawn(player.GetRectangle().Center.ToVector2(), held.Item, left, player);
        }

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
            string playerBiome = BiomeFinder.GetBiome(map, player.GridX, player.GridY)?.ToString() ?? "None";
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
                isMoving, velocity, playerInside, playerOnLayer, playerBiome,
                playerSteppingOn, playerOnChunk, playerOnSolidGround, mouseOnChunk,
                mousePos, mouseBlockIn, block);
        }
        private void AnnounceAge(Age previous, Age age)
        {
            // Also those of the ages that were skipped
            var ores = Global.ReferenceItems.Where(item => item.IsTile && item.Age > previous && item.Age <= age).OrderBy(item => item.Age).Select(item => item.Name.ToLower());
            _banner = new Misc.Banner($"You have entered the {age} Age", $"Creatures may now drop {string.Join(" and ", ores)}");
            soundManager.Play(Sound.AgeReached);
        }

        /// <summary>Over the windows, because the player is at one of them when an age is reached.</summary>
        private void DrawBanner(float seconds)
        {
            if (_banner == null || _state != GameState.Running) return;

            _banner.Update(seconds);
            if (_banner.IsOver)
            {
                _banner = null;
                return;
            }

            Vector2 titleSize = _bannerFont.MeasureString(_banner.Title);
            Vector2 subtitleSize = _debugFont.MeasureString(_banner.Subtitle);
            float centerX = GraphicsDevice.Viewport.Width / 2f;
            float top = GraphicsDevice.Viewport.Height * 0.15f;

            spriteBatch.Begin();
            DrawText(_bannerFont, _banner.Title, new Vector2(centerX - titleSize.X / 2, top), Color.Gold);
            DrawText(_debugFont, _banner.Subtitle, new Vector2(centerX - subtitleSize.X / 2, top + titleSize.Y + 4), Color.White);
            spriteBatch.End();

            void DrawText(SpriteFont font, string text, Vector2 position, Color color)
            {
                // Whole pixels, or the text gets blurry
                position = Vector2.Floor(position);
                spriteBatch.DrawString(font, text, position + new Vector2(2), Color.Black * _banner.Opacity);
                spriteBatch.DrawString(font, text, position, color * _banner.Opacity);
            }
        }

        private void DrawWithShadow(string text, Vector2 position, Color color)
        {
            spriteBatch.DrawString(_debugFont, text, position, Color.White);
        }
        /// <summary>
        /// Runs a grass and moss tick (spread, die back, tall grass) on the loaded chunks.
        /// Texture and lighting updates follow through the map's modified-tile tracker.
        /// </summary>
        private void CheckChunkForUpdates()
        {
            if (map.Chunks == null) return;
            if (Global.updatePlayerChunkOnly)
            {
                map.grass.GrowGrass(player.OnChunk);
                map.moss.GrowMoss(player.OnChunk);
                return;
            }
            for (int i = 0; i < map.Chunks.Length; i++)
            {
                if (map.Chunks[i] != null)
                {
                    map.grass.GrowGrass(i + 1); // 1-based chunkId
                    map.moss.GrowMoss(i + 1);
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
                LogMessage("Usage: set <tile|time|weather> <value>", Color.Red);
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
            else if (commandParts[0] == "weather")
            {
                if (Enum.TryParse(commandParts[1], ignoreCase: true, out Weather weather) && Enum.IsDefined(weather))
                {
                    map.weather.Set(weather);
                    LogMessage($"Weather set to {weather}" + (map.weather.Local != weather ? ", but it only rains in the forest" : ""), Color.Green);
                }
                else
                {
                    LogMessage("Usage: set weather <sunny|overcast|rainy>", Color.Red);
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
            if (!CommandHelper.TryParseAddArguments(commandParts, new Point(cursorGridX, cursorGridY), out string name, out int? amount, out Point? target))
            {
                LogMessage("Usage: add item <name|id> [amount] or add item <name|id> <(x,y)|cur>", Color.Red);
                return;
            }

            var item = CommandHelper.FindItem(name, Global.ReferenceItems);
            if (item == null)
            {
                LogMessage($"There is no item named \"{name}\"", Color.Red);
                return;
            }
            // Only one fits in a tile. Several, and what can't be placed, like tools and materials, go to the player instead
            if (!item.IsPlaceable || amount != null || target is not Point position)
            {
                int wanted = amount ?? 1;
                int added = wanted - player.AddItem(item, wanted);
                if (added > 0) LogMessage($"Added {added} {item.Name} to the inventory", Color.Green);
                if (added < wanted) LogMessage($"There is no room for {wanted - added} {item.Name} in the inventory", Color.Red);
                return;
            }

            var tile = map.GetTileAt(position.X, position.Y);
            if (tile == null)
            {
                LogMessage($"({position.X},{position.Y}) is outside the loaded map", Color.Red);
                return;
            }

            bool placed = item.IsTile
                ? map.PlaceTile(tile.ChunkId, tile.GlobalId, item.TileId)
                : map.PlaceItem(tile.ChunkId, tile.GlobalId, item); // says why when it can't
            if (placed)
            {
                map.tileShadeMgr.MarkDirty();
                LogMessage($"Added {item.Name} at ({position.X},{position.Y})", Color.Green);
            }
            else if (item.IsTile)
            {
                LogMessage($"{item.Name} can't be placed at ({position.X},{position.Y})", Color.Red);
            }
        }

        /// <summary>The most mobs that one command adds, so that a typo doesn't freeze the game.</summary>
        private const int MaxAddedMobs = 50;

        private void AddMob(string[] commandParts)
        {
            // "add mob 2 cur item": always with the item it can carry
            bool? holdsItem = commandParts.Contains("item") ? true : null;
            var arguments = commandParts.Where(part => part != "item").ToArray();
            if (!CommandHelper.TryParseAddArguments(arguments, new Point(cursorGridX, cursorGridY), out string id, out int? amount, out Point? target)
                || target is not Point position || amount > MaxAddedMobs
                || !int.TryParse(id, out int mobId) || mobId < 0 || mobId >= Global.ReferenceMobs.Count)
            {
                LogMessage($"Usage: add mob <id> [amount, up to {MaxAddedMobs}] <(x,y)|cur> [item]", Color.Red);
                return;
            }

            // Side by side, or they would move as one
            int count = amount ?? 1;
            for (int i = 0; i < count; i++)
            {
                mobManager.Spawn(Global.ReferenceMobs[mobId], new Vector2(position.X - count / 2 + i, position.Y) * Global.TileSize, holdsItem);
            }
        }



        (int, int) GetCoordinatesFromString(string coordinates)
        {
            CommandHelper.TryParseCoordinates(coordinates, new Point(cursorGridX, cursorGridY), out Point position);
            return (position.X, position.Y);
        }
    }
    #endregion
}