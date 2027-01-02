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
        private GameState _state;
        public GameState State => _state;
        private Camera camera;
        public event Action<int> ScrollWheelChanged;

        private readonly GraphicsDeviceManager graphics;
        /// <summary>What the player chose in the settings menu.</summary>
        public GameSettings Settings { get; }
        private bool _settingsChanged;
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
        /// <summary>Where the mouse is in the world.</summary>
        private MapCursor _cursor;
        private KeyboardState _lastKeyboardState;
        /// <summary>The steps in which the logic of the game runs, see <see cref="Simulate"/>.</summary>
        private readonly FixedStepClock _clock = new FixedStepClock();
        private readonly StepInput _stepInput = new StepInput();
        private int lastPlayerChunk = 0;
        private MobManager mobManager;
        private CompanionManager companions;
        /// <summary>The creation of a world, on another thread. Null if there is none going on.</summary>
        private Task _worldCreation;
        /// <summary>The last save while playing, on another thread. It never fails: see <see cref="_saveErrors"/>.</summary>
        private Task _saving = Task.CompletedTask;
        /// <summary>Why saves failed, from the threads they ran on, to tell the player.</summary>
        private readonly ConcurrentQueue<string> _saveErrors = new ConcurrentQueue<string>();
        /// <summary>Milliseconds of play between automatic saves, which is the most that a crash can undo.</summary>
        private const float AutosaveTime = 2 * 60 * 1000;
        private float _autosaveTimer = AutosaveTime;
        private readonly MobHealthBar _mobHealthBar = new MobHealthBar();
        private readonly BlockHighlight _blockHighlight = new BlockHighlight();
        private readonly Misc.WireRenderer _wireRenderer = new Misc.WireRenderer();
        private readonly AltTap _altTap = new AltTap();
        private bool _wasSearchingItems;
        /// <summary>The landscape behind the menu. Apart from the one of the world, which is replaced each time one is entered.</summary>
        private BackgroundManager _menuBackground;
        private float _menuCameraX;
        /// <summary>Pixels per second. The hills move slower, each layer at its own speed.</summary>
        private const float MenuCameraSpeed = 45f;
        private ProjectileManager projectiles;
        private BombManager bombs;
        private FishingManager fishing;
        private Misc.FishingLineRenderer _fishingLine;
        private ExplosionManager explosions;
        private FlameManager flames;
        private TrailManager trails;
        private SmokeManager smoke;
        private readonly ArrivalFade _arrivalFade = new ArrivalFade();
        /// <summary>While it is active the player is dead, and no step of the game runs.</summary>
        private readonly DeathPause _deathPause = new DeathPause();
        private PlayerActions actions;
        private CommandManager commands;
        private AchievementManager achievements;

        private TextureRegion _cachedHeldItemTexture;
        private string _cachedHeldItemIcon;

        /// <summary>For the debug window.</summary>
        private readonly FrameTimings _timings = new FrameTimings();

        //timers
        float timer100ms = 0;
        const float TIMER_100MS = 100;
        /// <summary>Milliseconds between checks of the biome the player is in, which counts the blocks around.</summary>
        const float BiomeCheckTime = 500;
        float biomeCheckTimer = 0;
        private Biome? playerBiome;
        /// <summary>The same, but also known in the caves. For the sounds.</summary>
        private Biome? soundBiome;
        // Extra tiles drawn around the screen so multi-tile items whose master tile is just off-screen still show
        const int DrawMarginTiles = 5;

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
        /// Damage number manager
        /// </summary>
        private DamageNumberManager DamageNumberManager;
        private SoundManager soundManager;
        private RainManager rainManager;
        private SnowManager snowManager;
        private readonly FogManager fogManager = new FogManager();
        private LeafManager leafManager;
        #endregion

        #endregion

        public Game()
        {
            graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";
            // Below 10 FPS the game slows down instead of catching up, which would make the next frame slow as well
            MaxElapsedTime = TimeSpan.FromMilliseconds(100);
            //show or hide title bar
            Window.IsBorderless = true;
            Settings = GameSettings.Load(GameSettings.FileLocation);
            ApplySettings();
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
            if (projectiles != null) projectiles.Difficulty = Settings.Difficulty;
            if (bombs != null) bombs.Difficulty = Settings.Difficulty;
        }

        /// <summary>Set in the debug window, see <see cref="MobManager.ForcedEnemyCount"/>. Kept when another world is opened, but not saved.</summary>
        public int? ForcedEnemyCount
        {
            get => _forcedEnemyCount;
            set
            {
                _forcedEnemyCount = value;
                if (mobManager != null) mobManager.ForcedEnemyCount = value;
            }
        }
        private int? _forcedEnemyCount;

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
            var display = SdlWindow.GetDisplayBounds(Window);
            int margin = Settings.FullScreen ? 0 : WindowedMargin;
            Global.WindowWidth = graphics.PreferredBackBufferWidth = display.Width - 2 * margin;
            Global.WindowHeight = graphics.PreferredBackBufferHeight = display.Height - 2 * margin;
        }

        /// <summary>Puts the window where the settings say. After the size is applied, because MonoGame centers the window when it does that.</summary>
        private void PlaceWindow()
        {
            var display = SdlWindow.GetDisplayBounds(Window);
            int margin = Settings.FullScreen ? 0 : WindowedMargin;
            Window.Position = new Point(display.X + margin, display.Y + margin);
        }

        private void OnScreenSizeChanged()
        {
            camera.SetViewport(GraphicsDevice.Viewport);
            // The game can be paused, when the camera doesn't follow the player
            if (map.IsLoaded) camera.Update(player.DrawPosition, map.Width, map.Height);
            _mainPanel.UpdateLayout();
        }

        public void Pause() => SetState(GameState.Paused);

        public void Resume() => SetState(GameState.Running);

        private void SetState(GameState state)
        {
            _state = state;
            if (state != GameState.Running) soundManager?.PauseWalks();
            // What was pressed before a pause must not count after it
            _stepInput.Clear();
            _mainPanel.UpdateState(state);
        }

        /// <summary>Creates a world in a new file, and enters it once it is ready.</summary>
        public void CreateWorld(WorldSize size)
        {
            SaveDataManager.CurrentWorld = SaveDataManager.GetNewWorldName();
            ResetWorld();
            map.SetSize(size.Width, size.Height);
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
            // Creating a huge world takes gigabytes, which would otherwise stay with the game while playing
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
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
            // The player may not remember that they left in the middle of it
            if (WorldEventRules.All.TryGetValue(map.events.Current, out var rules)) LogMessage($"{rules.Title} again", Color.OrangeRed);
        }

        /// <summary>Saves the world and goes back to the main menu.</summary>
        public void ExitToMenu()
        {
            if (map.IsLoaded)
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

        private void PlayAtTile(Sound sound, Point tile) =>
            soundManager.PlayAt(sound, (tile.ToVector2() + new Vector2(0.5f)) * Global.TileSize, player.GetRectangle().Center.ToVector2());

        /// <summary>
        /// Replaces everything that belongs to a world, so that nothing of the last one is left in the next,
        /// not even the chunks that are still being loaded on other threads.
        /// </summary>
        private void ResetWorld()
        {
            map = new Map.Map();
            player = new Player();
            player.Load(Content);
            player.Hurt += () => soundManager.Play(Sound.PlayerHurt);
            player.Fell += () => soundManager.Play(Sound.HumanoidFall);
            player.Drank += () => soundManager.Play(Sound.Drink);
            player.JumpedInAir += () =>
            {
                // A small cloud under the feet
                var body = player.GetRectangle();
                smoke.Add(new Rectangle(body.X, body.Bottom - 4, body.Width, 8));
            };
            player.Swung += item =>
            {
                if (SoundManager.GetSwingSound(item) is Sound sound) soundManager.Play(sound);
            };
            player.Hook.Shot += () => soundManager.Play(Sound.SwordSwing);
            player.Hook.Attached += () => soundManager.PlayAt(Sound.ArrowHit, player.Hook.Position, player.GetRectangle().Center.ToVector2());
            player.AgeReached += AnnounceAge;
            player.ExperienceGained += amount => DamageNumberManager.Add(GetPlaceOverPlayer(), $"+{amount} experience", Color.Gold);
            player.LevelReached += () =>
            {
                LogMessage($"You are now level {player.Level}! Your health is {player.MaxHealth}", Color.Gold);
                if (player.HasSkillTrees && player.SkillPoints > 0) LogMessage($"You have {SkillWindow.DescribePoints(player.SkillPoints)} to spend. Press K", Color.Gold);
                soundManager.Play(Sound.LevelUp);
            };
            player.Practised += (tree, amount) => DamageNumberManager.Add(GetPlaceOverPlayer() + new Vector2(0f, -16f), $"+{amount} {tree.ToString().ToLowerInvariant()}", Color.LightSkyBlue);
            player.PracticeLevelReached += tree =>
            {
                LogMessage($"{tree} is now level {player.GetPracticeLevel(tree)}! You have {SkillWindow.DescribePoints(player.GetSkillPoints(tree))} for it. Press K", Color.LightSkyBlue);
                soundManager.Play(Sound.LevelUp);
            };
            player.Damaged += ShowDamage;
            map.Notified += LogMessage;
            map.events.Started += worldEvent =>
            {
                var rules = WorldEventRules.All[worldEvent];
                _banner = new Misc.Banner(rules.Title, rules.Subtitle);
                LogMessage(rules.Title, Color.OrangeRed);
                soundManager.Play(Sound.ZombieGrowl);
            };
            map.events.Ended += worldEvent => LogMessage(WorldEventRules.All[worldEvent].EndMessage, Color.LightGreen);
            map.pickups.PickedUp += ShowPickup;
            map.pickups.OrbUsed += ShowOrb;
            map.pickups.InventoryFull += item => LogMessage($"Inventory full! No room for {item.Name}", Color.Yellow);
            map.falling.IsAreaInUse = map.water.IsAreaInUse = area => area.Intersects(player.GetRectangle()) || mobManager.Mobs.Any(mob => area.Intersects(mob.GetRectangle()));

            backgroundManager?.Dispose();
            backgroundManager = new BackgroundManager();
            backgroundManager.Load(Content, GraphicsDevice, player, map.dayNight, map.weather, map.events);
            mobManager = new MobManager(map, player, Content) { Difficulty = Settings.Difficulty, ForcedEnemyCount = ForcedEnemyCount };
            mobManager.SoundMade += (mob, sound) => soundManager.PlayAt(sound, mob.GetRectangle().Center.ToVector2(), player.GetRectangle().Center.ToVector2());
            mobManager.MobDamaged += ShowDamage;
            mobManager.AddedToAlmanac += mob =>
            {
                _mainPanel.AchievementToast.Add($"New in the almanac: {mob.Name}", "Press L to read all about it");
                soundManager.Play(Sound.LevelUp);
            };
            companions = new CompanionManager(map, player, Content);
            projectiles = new ProjectileManager(map, player, mobManager.Mobs) { Difficulty = Settings.Difficulty };
            projectiles.Shot += weapon =>
            {
                if (SoundManager.GetShotSound(weapon) is Sound sound) soundManager.Play(sound);
            };
            projectiles.Hit += projectile =>
            {
                if (SoundManager.GetImpactSound(projectile.AmmunitionItem) is Sound sound)
                    soundManager.PlayAt(sound, projectile.GetRectangle().Center.ToVector2(), player.GetRectangle().Center.ToVector2());
            };
            projectiles.Moved += (projectile, from, to) =>
            {
                if (projectile.AmmunitionItem.Trail is Trail trail) trails.Add(trail, from, to);
            };
            mobManager.Thrown += projectiles.Add;
            map.wiring.PlatePressed += plate => PlayAtTile(Sound.MenuClick, plate);
            map.wiring.LeverPulled += lever => PlayAtTile(Sound.MenuClick, lever);
            map.wiring.DartShot += (trap, direction) =>
            {
                projectiles.ShootDart(trap, direction);
                PlayAtTile(Sound.BowShot, trap);
            };
            bombs = new BombManager(map, player, mobManager.Mobs) { Difficulty = Settings.Difficulty };
            map.wiring.BoulderReleased += bombs.DropBoulder;
            map.wiring.FuseLit += trap => PlayAtTile(Sound.FireCast, trap);
            map.wiring.TrapExploded += bombs.ExplodeTrap;
            bombs.Crumbled += center => soundManager.PlayAt(Sound.MineRock, center, player.GetRectangle().Center.ToVector2());
            explosions = new ExplosionManager(Content);
            flames = new FlameManager(Content);
            trails = new TrailManager();
            smoke = new SmokeManager();
            mobManager.Defeated += mob => smoke.Add(mob.GetRectangle());
            bombs.Exploded += (center, explosive) =>
            {
                explosions.Add(center, explosive);
                soundManager.PlayAt(Sound.Explosion, center, player.GetRectangle().Center.ToVector2());
            };
            fishing = new FishingManager(map, player);
            fishing.Splashed += place => soundManager.PlayAt(Sound.CaveDrop, place, player.GetRectangle().Center.ToVector2());
            fishing.Bitten += place =>
            {
                soundManager.PlayAt(Sound.CaveDrop, place, player.GetRectangle().Center.ToVector2());
                DamageNumberManager.Add(place + new Vector2(0f, -24f), "!", Color.Gold);
            };
            actions = new PlayerActions(map, player, projectiles, bombs, fishing: fishing, mobs: mobManager);
            actions.Teleported += (from, to) =>
            {
                smoke.Add(from);
                smoke.Add(to);
                ShowArrival();
            };
            actions.BookOpened += _mainPanel.ShowBook;
            actions.ThroneTouched += mobManager.Wake;
            commands = new CommandManager(map, player, mobManager);
            achievements = new AchievementManager(map, player);
            achievements.Unlocked += achievement =>
            {
                _mainPanel.AchievementToast.Add(achievement);
                soundManager.Play(Sound.LevelUp);
            };
            _mainPanel.AchievementToast.Clear();
            map.BlockHit += (tileId, position) =>
            {
                if (SoundManager.GetHitSound(tileId) is Sound sound) PlayAtTile(sound, position);
            };
            map.BlockBroken += (tileId, position) =>
            {
                if (SoundManager.GetBreakSound(tileId) is Sound sound) PlayAtTile(sound, position);
            };
            rainManager = new RainManager(map);
            snowManager = new SnowManager(map);
            leafManager = new LeafManager(map);
            DamageNumberManager = new DamageNumberManager();
            soundManager.StopBackground();
            soundManager.StopWalks();

            Messages.Clear();
            _banner = null;
            playerBiome = null;
            soundBiome = null;
            lastPlayerChunk = 0;
            _autosaveTimer = AutosaveTime;
            _deathPause.End();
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
            PlaceWindow();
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
            _mainPanel = new MainPanel(this);
            _mainPanel.SlotUsed += (slots, index) =>
            {
                if (!_deathPause.IsActive) actions.UseFromSlot(slots, index);
            };
            _mainPanel.EnchantingClosed += () => actions.ReturnEnchantingItems();
            _mainPanel.ContainerClosed += chest => PlayAtTile(Sound.ChestClose, chest);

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
            Global.LootTiers = DataLoader.LoadLootTiers(Global.ReferenceItems);
            Global.FishingCatches = DataLoader.LoadFishingCatches(Global.ReferenceItems);
            //load recipes, which refer to the items
            CraftingManager = new CraftingManager();
            CraftingManager.Saved += (tree, saved) => LogMessage($"Your {tree.ToString().ToLowerInvariant()} saved {saved} {(tree == SkillTree.Jewelcrafting ? "quartz" : tree == SkillTree.Cooking ? "fish" : saved == 1 ? "ingot" : "ingots")}!", Color.LightSkyBlue);
            CraftingManager.MadeMasterwork += (item, enchantment) => LogMessage($"A masterwork! Your {item.Name} has {EnchantmentRules.For(enchantment).Name}", CommonComponents.EnchantedColor);
            CraftingManager.MadeMore += (tree, item, more) => LogMessage($"Your {tree.ToString().ToLowerInvariant()} gave {more} more {item.Name}!", Color.LightSkyBlue);
            // It falls at the feet of the player
            CraftingManager.NoRoom += (player, item, left, enchantment) => map.pickups.Spawn(player.GetRectangle().Center.ToVector2(), item, left, player, enchantment);
            //load mob data, which refers to the items
            Global.ReferenceMobs = DataLoader.LoadMobs(Global.ReferenceItems);
            //load atlas map
            Global.AtlasMap = DataLoader.LoadTileMap();
            // the atlas plus every composed grass, tree and moss tile (see GrassAutotile, TreeAutotile and MossAutotile)
            Global.Atlas = Map.GrassAutotile.BuildAtlas(GraphicsDevice, Content.Load<Texture2D>("atlas"));

            _fishingLine = new Misc.FishingLineRenderer(Content);
            soundManager = new SoundManager(Content);
            CommonComponents.MenuClicked += () => soundManager.Play(Sound.MenuClick);
            ApplyVolume();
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
                PlaceWindow();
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

            else if (_state == GameState.Running && map.IsLoaded)
            {
                updateRunningState(gameTime);
            }

            if (_state != GameState.Running) _timings.Stop();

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
            _timings.NextFrame();
            _timings.Add(TimedPart.Light, map.tileShadeMgr.TakePassTime());
            using var updateTime = _timings.Measure(TimedPart.Update);

            // Process pending chunk loads/unloads
            using (_timings.Measure(TimedPart.LoadChunks)) map.mapManager.ProcessPendingChunks(camera.GetVisibleTileBounds());
            
            // Input handling
            UpdateInputHandling(gameTime);
            // Paused, or left the world
            if (_state != GameState.Running) return;

            // Before the steps, which leave new particles that wait for their moment
            trails.Update(gameTime);
            if (_deathPause.Update((float)gameTime.ElapsedGameTime.TotalSeconds)) RespawnPlayer();
            if (!_deathPause.IsActive)
            {
                _clock.Add(gameTime.ElapsedGameTime);
                while (!_deathPause.IsActive && _clock.TryStep(out var step)) Simulate(step);
            }

            player.SetDrawMoment(_clock.Alpha);
            foreach (var mob in mobManager.Mobs) mob.SetDrawMoment(_clock.Alpha);
            foreach (var companion in companions.Companions) companion.SetDrawMoment(_clock.Alpha);
            foreach (var projectile in projectiles.Projectiles) projectile.SetDrawMoment(_clock.Alpha);
            foreach (var thrown in bombs.Thrown) thrown.SetDrawMoment(_clock.Alpha);
            camera.Update(player.DrawPosition, map.Width, map.Height);

            _mainPanel.HealthBar.SetHealth(player.Health, player.MaxHealth);
            _mainPanel.HealthBar.SetLevel(player.Level, player.Experience);
            _mainPanel.ManaBar.SetMana(player.Mana, player.MaxMana);
            _mainPanel.UpdateSkills(player);
            _mainPanel.UpdateAlmanac(player, Settings.Difficulty, gameTime);
            _mainPanel.EffectBar.SetEffects(player.Effects);
            _mainPanel.UpdateWirePicker(player);
            actions.WireColor = _mainPanel.WireColor;
            _mainPanel.AchievementToast.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
            rainManager.Update(gameTime, camera.VisibleArea, map.weather.RainAmount);
            snowManager.Update(gameTime, camera.VisibleArea, map.weather.SnowAmount);
            fogManager.Update(gameTime);
            leafManager.Update(gameTime, camera.VisibleArea);
            explosions.Update(gameTime);
            smoke.Update(gameTime);
            flames.Update(gameTime);
            if (!_deathPause.IsActive) soundManager.UpdateWalks(gameTime, mobManager.Mobs, player.GetRectangle().Center.ToVector2());
            player.UpdateLook(gameTime);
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
            var inUse = player.GetItemInSlot(player.GetSlotInUse(_mainPanel.SelectedItem));
            player.HeldItem = inUse?.Item;
            player.HeldEnchantment = inUse?.Enchantment;
            var carriedLights = mobManager.GetLights();
            carriedLights.AddRange(player.GetLights());
            carriedLights.AddRange(projectiles.GetLights());
            carriedLights.AddRange(bombs.GetLights());
            carriedLights.AddRange(explosions.GetLights());

            // Before the next pass starts, which would change the light while it is read
            var visibleTiles = camera.GetVisibleTileBounds();
            _arrivalFade.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
            if (map.tileShadeMgr.TakeFinishedPass(visibleTiles))
            {
                map.explored.Reveal(map, visibleTiles);
                _arrivalFade.Reveal();
            }
            _mainPanel.UpdateWorldMap(map.explored, player);

            // Lighting runs on a worker thread, only when tiles or the sunlight changed, the view moved, or torches flicker or are carried around
            map.tileShadeMgr.Update(gameTime, player.Layer, visibleTiles, map.weather.Sunlight, carriedLights, player.GetOreGlow());
            soundManager.UpdateCaveDrops(gameTime, player.Layer);
            soundManager.UpdateBackground(gameTime, SoundManager.GetAmbience(player.Layer, soundBiome, map.weather.IsRaining), !map.dayNight.IsSunUp);
            DamageNumberManager.Update(gameTime);

            // Between two steps, when nothing is halfway from one place to another
            _autosaveTimer -= elapsed;
            // Not where the player died, or they would be there again after loading the world
            if (_autosaveTimer <= 0 && _saving.IsCompleted && !_deathPause.IsActive) Autosave();
        }

        /// <summary>
        /// One step of the logic of the game. Always takes <see cref="FixedStepClock.Step"/>, so the world does the same at any framerate:
        /// a frame can have several steps, or none.
        /// </summary>
        private void Simulate(GameTime step)
        {
            player.RememberPosition();
            foreach (var mob in mobManager.Mobs) mob.RememberPosition();
            foreach (var companion in companions.Companions) companion.RememberPosition();
            foreach (var projectile in projectiles.Projectiles) projectile.RememberPosition();
            foreach (var thrown in bombs.Thrown) thrown.RememberPosition();

            if (_stepInput.TakeUse(out bool isClick) && !_waitForLeftRelease)
            {
                _waitForLeftRelease = actions.UseItem(_cursor, _mainPanel.SelectedItem, _mainPanel.IsBackgroundMode, isClick);
            }
            //updates player           
            player.Update(step, map, _stepInput.TakeKeyboard());
            player.HitMobs(mobManager.Mobs, map);
            foreach (var (item, quantity, position) in mobManager.CatchCritters()) map.pickups.Spawn(position, item, quantity, player);
                 
            // Check if player changed chunk to update loaded areas
            if (player.OnChunk != lastPlayerChunk)
            {
                using (_timings.Measure(TimedPart.UnloadChunks)) map.mapManager.UpdateChunks(player.GetPosition());
                lastPlayerChunk = player.OnChunk;
                //LogMessage($"Updated chunks around chunk {player.OnChunk}", Color.LightGreen);
            }

            // Where the player really is. For drawing, it is moved again after the steps
            camera.Update(player.GetPosition(), map.Width, map.Height);

            //update mobs
            foreach (var (item, quantity, position) in mobManager.Update(step, camera.VisibleArea, camera.GetPersistenceArea(Global.MobPersistenceMarginFraction)))
            {
                map.pickups.Spawn(position, item, quantity, player);
            }
            if (player.Health <= 0)
            {
                StartDeath();
                return;
            }
            companions.Update(step, mobManager.Mobs);
            map.wiring.Update(step, mobManager.Mobs.Prepend<Entity.Entity>(player));
            //update projectiles
            projectiles.Update(step);
            bombs.Update(step);
            fishing.Update(step);

            float elapsed = (float)step.ElapsedGameTime.TotalMilliseconds;
            biomeCheckTimer -= elapsed;
            if (biomeCheckTimer <= 0)
            {
                biomeCheckTimer = BiomeCheckTime;
                playerBiome = BiomeFinder.GetSurfaceBiome(map, player.GridX, player.GridY); // for the landscape and the weather
                soundBiome = playerBiome ?? BiomeFinder.GetBiome(map, player.GridX, player.GridY);
            }
            map.dayNight.Update(step);
            map.events.Update(player.Level);
            map.weather.Update(step, playerBiome);
            using (_timings.Measure(TimedPart.Plants)) map.UpdatePlants(step.ElapsedGameTime.TotalSeconds, Global.updatePlayerChunkOnly ? player.OnChunk : null);

            if (map.stations.Update(step.ElapsedGameTime.TotalSeconds, CraftingManager.StationRecipes))
            {
                // A fire was lit or went out
                map.tileShadeMgr.MarkDirty();
            }
            map.water.Update(step);
            map.falling.Update(step);
            map.saplings.Update(step.ElapsedGameTime.TotalSeconds);
            foreach (var (item, quantity, tile, enchantment) in map.UpdateModifiedTiles())
            {
                // Felled trees and torches whose block was removed drop as items, like mined blocks
                map.pickups.Spawn(new Vector2((tile.X + 0.5f) * Global.TileSize, (tile.Y + 0.5f) * Global.TileSize), item, quantity, player, enchantment);
            }
            map.pickups.Update(step, map);
            achievements.Update((float)step.ElapsedGameTime.TotalSeconds);
        }

        /// <summary>Stops the world for a moment. <see cref="RespawnPlayer"/> follows.</summary>
        private void StartDeath()
        {
            // At once, so that leaving the world now doesn't avoid it
            _deathPause.Start(player.LoseExperience());
            // Nothing moves until the player appears again, so it must not be drawn between two steps either
            _clock.Reset();
            soundManager.PauseWalks();
            // Like the mobs
            smoke.Add(player.GetRectangle());
            fishing.End();
            _mainPanel.CloseAll();
            player.InterruptInput = false;
        }

        private void RespawnPlayer()
        {
            _deathPause.End();
            // What was pressed while dead does nothing
            _stepInput.Clear();
            map.pickups.DropFlying(map);
            player.Respawn(map.SpawnPoint);
            mobManager.Clear();
            ShowArrival();
        }

        /// <summary>Call when the player was put somewhere else, so that the blocks are there from the first moment.</summary>
        private void ShowArrival()
        {
            camera.Update(player.GetPosition(), map.Width, map.Height);
            map.mapManager.LoadAround(player.GetPosition(), camera.GetVisibleTileBounds());
            _arrivalFade.Start();
        }
        void UpdateEvery100ms(GameTime gameTime)
        {
            //Frame rate figure
            _mainPanel.UpdateFPS((int)(Math.Round(1 / gameTime.ElapsedGameTime.TotalSeconds)));
            _mainPanel.UpdateTimings(_timings);
            _mainPanel.UpdateEnemyCount(mobManager?.EnemyCount ?? 0);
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
            _cursor = new MapCursor(map, Vector2.Transform(new Vector2(current_mouse.Position.X, current_mouse.Position.Y), Matrix.Invert(camera.Transform)));
        }
        #endregion
        protected override void Draw(GameTime gameTime)
        {
            using var drawTime = _timings.Measure(TimedPart.Draw);
            GraphicsDevice.Clear(Color.Black);

            if (_state == GameState.Menu || _state == GameState.Loading)
            {
                _menuBackground.Draw(gameTime, spriteBatch, camera);
            }
            else
            {
                backgroundManager.Draw(gameTime, spriteBatch, camera);
                // Behind the blocks there is only sky and landscape on these layers. Deeper, there are caves
                if (player.Layer is Layer.Surface or Layer.Sky)
                {
                    fogManager.DrawBack(spriteBatch, camera.Transform, camera.VisibleArea, map.weather.FogAmount, map.weather.SkyHorizon);
                }

                bool drawMap = map.IsLoaded;
                Rectangle visibleTiles = camera.GetVisibleTileBounds(DrawMarginTiles);
                if (drawMap)
                {
                    tileBatch.Begin(camera.Transform);
                    map.Draw(tileBatch, visibleTiles);
                    tileBatch.End();
                }

                spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, camera.Transform);

                leafManager.Draw(spriteBatch);
                mobManager.Draw(spriteBatch, GetLight);
                foreach (var mob in mobManager.Mobs) flames.Draw(spriteBatch, mob);
                smoke.Draw(spriteBatch, map.GetLightAt);
                companions.Draw(spriteBatch, GetLight);
                trails.Draw(spriteBatch, map.GetLightAt);
                projectiles.Draw(spriteBatch, GetLight);
                bombs.Draw(spriteBatch, GetLight);
                map.pickups.Draw(spriteBatch, map, _clock.Alpha);

                // Last of the entities, so the player is never hidden behind one
                if (drawMap)
                {
                    // A dead one is gone in a puff of smoke
                    if (!_deathPause.IsActive)
                    {
                        Misc.GrapplingHookRenderer.Draw(spriteBatch, player, _clock.Alpha, map.GetLightAt);
                        player.Draw(spriteBatch, GetLight(player));
                        flames.Draw(spriteBatch, player);
                    }
                    // Below the water, which covers the lower half of the float
                    _fishingLine.Draw(spriteBatch, fishing, player, _clock.Alpha, map.GetLightAt);
                }
                explosions.Draw(spriteBatch, map.GetLightAt);
                rainManager.Draw(spriteBatch, map.weather.Sunlight);
                snowManager.Draw(spriteBatch, map.weather.Sunlight);

                if (drawMap)
                {
                    // Over what was drawn so far, which only reaches the screen when its batch ends
                    spriteBatch.End();
                    tileBatch.Begin(camera.Transform);
                    map.DrawWater(tileBatch, visibleTiles);
                    tileBatch.End();
                    fogManager.DrawFront(spriteBatch, camera.Transform, map, visibleTiles, map.weather.FogAmount, map.weather.SkyHorizon);
                    spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, camera.Transform);
                }

                if (drawMap && player.HasPliers) _wireRenderer.Draw(spriteBatch, map, visibleTiles);
                if (drawMap && _state == GameState.Running && !_desktop.IsMouseOverGUI
                    && actions.GetAutoSelected(_cursor, _mainPanel.SelectedItem) is MapCursor selected)
                {
                    _blockHighlight.Draw(spriteBatch, selected.Grid);
                }
                _mobHealthBar.Draw(spriteBatch, mobManager.Mobs);
                DamageNumberManager.Draw(spriteBatch, _debugFont);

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
                _arrivalFade.Draw(spriteBatch);
            }
            base.Draw(gameTime);
            _desktop.Render();
            DrawBanner((float)gameTime.ElapsedGameTime.TotalSeconds);
            DrawDeathMessage();

            // Draw Held Item
            if (player.CursorItem != null && _state != GameState.Paused)
            {
                spriteBatch.Begin();
                var heldItem = player.CursorItem;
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
                bool isUsing = !_deathPause.IsActive && !_waitForLeftRelease && current_mouse.LeftButton == ButtonState.Pressed && _desktop.IsMouseOverGUI == false;
                _stepInput.SetUse(isUsing, isUsing && previous_mouse.LeftButton == ButtonState.Released);
                bool isRightDown = !_deathPause.IsActive && !isUsing && current_mouse.RightButton == ButtonState.Pressed && _desktop.IsMouseOverGUI == false;
                if (isRightDown && !(_state == GameState.Running && actions.CutWire(_cursor, _mainPanel.SelectedItem)) && previous_mouse.RightButton == ButtonState.Released)
                {
                    if (actions.Interact(_cursor) is Entity.Tiles.Tile tile) OpenWindow(tile);
                }
                //leave game
                if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed)
                    ExitToMenu();
            }
        }

        /// <summary>Opens the window of an item that is placed in the world.</summary>
        private void OpenWindow(Entity.Tiles.Tile tile)
        {
            var item = tile.PlacedItem;
            var position = new Point(tile.X, tile.Y);
            if (item.InteractionType == InteractionType.Crafting)
            {
                _mainPanel.BuildAndDisplayCraftingWindow(player, CraftingManager, item.Name, position);
            }
            else if (item.InteractionType == InteractionType.Container)
            {
                var container = tile.ContainerId.HasValue ? map.containers.GetContainer(tile.ContainerId.Value) : null;
                if (container != null && _mainPanel.BuildAndDisplayContainerInventory(player, map.containers, container, item.Name, position))
                {
                    PlayAtTile(Sound.ChestOpen, position);
                    map.wiring.OpenChest(tile);
                }
            }
            else if (item.InteractionType == InteractionType.Enchanting)
            {
                // The scrolls are also made there
                _mainPanel.BuildAndDisplayCraftingWindow(player, CraftingManager, item.Name, position);
                _mainPanel.ShowEnchanting(player, position);
            }
            else if (item.InteractionType == InteractionType.Processing)
            {
                var station = map.stations.Get(tile.ContainerId);
                if (station != null) _mainPanel.ShowStation(player, map.stations, station, item.Name, position);
            }
        }

        private void HandleKeyboardEvents()
        {
            KeyboardState currentKeyboardState = Keyboard.GetState();

            // The player stays where they are while the name of an item is typed
            if (_mainPanel.IsSearchingItems != _wasSearchingItems)
            {
                _wasSearchingItems = !_wasSearchingItems;
                player.InterruptInput = _wasSearchingItems || _mainPanel.CommandBox.Visible;
            }

            if (_altTap.Update(currentKeyboardState, IsActive && !player.InterruptInput)) actions.ToggleAutoSelect();

            // Also while a command is being typed, which it cancels
            if (IsActive && _state == GameState.Running && currentKeyboardState.IsKeyDown(Keys.Escape) && _lastKeyboardState.IsKeyUp(Keys.Escape))
            {
                player.InterruptInput = false;
                if (!_mainPanel.CloseAll()) Pause();
            }
            else if (_deathPause.IsActive)
            {
                // Only the pause menu opens while the player is dead
            }
            else if (_wasSearchingItems)
            {
                if (currentKeyboardState.IsKeyDown(Keys.Enter) && _lastKeyboardState.IsKeyUp(Keys.Enter)) _mainPanel.EndItemSearch();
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
            else if (IsActive && _state == GameState.Running && !player.InterruptInput && currentKeyboardState.IsKeyDown(Keys.K) && _lastKeyboardState.IsKeyUp(Keys.K))
            {
                if (player.CanOpenSkills) _mainPanel.ToggleSkills();
                else LogMessage($"Skills can be learned from level {SkillRules.UnlockLevel} on", Color.Yellow);
            }
            else if (IsActive && _state == GameState.Running && !player.InterruptInput && currentKeyboardState.IsKeyDown(Keys.L) && _lastKeyboardState.IsKeyUp(Keys.L))
            {
                _mainPanel.ToggleAlmanac();
            }
            else if (IsActive && _state == GameState.Running && !player.InterruptInput && currentKeyboardState.IsKeyDown(Keys.I) && _lastKeyboardState.IsKeyUp(Keys.I))
            {
                _mainPanel.ToggleItemBrowser();
            }
            else if (IsActive && _state == GameState.Running && !player.InterruptInput && currentKeyboardState.IsKeyDown(Keys.Q) && _lastKeyboardState.IsKeyUp(Keys.Q))
            {
                actions.UseHookKey(_cursor);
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

        private void OnGameExiting(object sender, EventArgs e)
        {
            // Without a loaded map (leaving from the main menu) this would overwrite the save with an empty player
            if (map?.IsLoaded == true)
            {
                System.Diagnostics.Debug.WriteLine("Saving map before exit...");
                SaveBeforeLeaving();
            }
        }

        private void SaveBeforeLeaving()
        {
            // The place where the player died is not where they go on
            if (_deathPause.IsActive) RespawnPlayer();
            // What is on its way to the player is saved too
            fishing.End();
            _saving.Wait();
            // It would not be saved otherwise
            actions.ReturnCursorItem();
            actions.ReturnEnchantingItems();
            map.mapManager.SaveMap(player);
        }
        #endregion

        /// <summary>Shows the health something lost, over its head.</summary>
        private void ShowDamage(Entity.Entity entity, int damage) =>
            DamageNumberManager.Add(entity.GetPosition() + new Vector2(entity.GetRectangle().Width / 2, -10), damage);

        /// <summary>Shows what was picked up over the player, e.g. "Dirt (1)".</summary>
        private void ShowPickup(Player player, Item item, int quantity)
        {
            soundManager.Play(Sound.ItemPickup);
            DamageNumberManager.AddItem(GetPlaceOverPlayer(), item.Name, quantity, CommonComponents.GetNameColor(item.Quality));
        }

        private void ShowOrb(Orb orb, int amount)
        {
            soundManager.Play(Sound.ItemPickup);
            if (amount <= 0) return;

            var (name, color) = orb == Orb.Heart ? ("health", Color.LightGreen) : ("mana", Color.DeepSkyBlue);
            DamageNumberManager.Add(GetPlaceOverPlayer(), $"+{amount} {name}", color);
        }

        /// <summary>Where the texts about what the player gets appear.</summary>
        private Vector2 GetPlaceOverPlayer() => player.GetPosition() + new Vector2(player.GetRectangle().Width / 2f, -20f);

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
            string cursorGrid = _cursor.GridX + " x " + _cursor.GridY;
            string isMoving = player.isMoving.ToString();
            string velocity = "x:" + player.velocity.X + " y:" + player.velocity.Y;
            string playerInside = player.OnBlock.ToString();
            string playerOnLayer = player.Layer.ToString();
            string playerBiome = BiomeFinder.GetBiome(map, player.GridX, player.GridY)?.ToString() ?? "None";
            string playerSteppingOn = player.SteppingOn.ToString();
            string playerOnChunk = player.OnChunk.ToString();
            string playerOnSolidGround = player.IsOnSolidBlock.ToString();
            string mouseOnChunk = _cursor.ChunkId.ToString();
            string mousePos = worldPosition.X + " x " + worldPosition.Y;
            string mouseBlockIn = _cursor.TileId.ToString();

            TileMaster.Entity.Tiles.Tile block = null;
            if (IsActive)
            {
                block = map.GetTileAt(_cursor.GridX, _cursor.GridY);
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

            DrawTitle(_banner.Title, _banner.Subtitle, 0.15f, Color.Gold, _banner.Opacity);
        }

        private void DrawDeathMessage()
        {
            if (!_deathPause.IsActive || _state != GameState.Running) return;

            string lost = _deathPause.LostExperience > 0 ? $"You lost {_deathPause.LostExperience} experience" : string.Empty;
            DrawTitle("You died", lost, 0.35f, Color.Red, 1f);
        }

        /// <summary>Draws large text in the middle of the screen, with a smaller line below.</summary>
        /// <param name="height">How far down the screen, from 0 to 1.</param>
        private void DrawTitle(string title, string subtitle, float height, Color titleColor, float opacity)
        {
            Vector2 titleSize = _bannerFont.MeasureString(title);
            Vector2 subtitleSize = _debugFont.MeasureString(subtitle);
            float centerX = GraphicsDevice.Viewport.Width / 2f;
            float top = GraphicsDevice.Viewport.Height * height;

            spriteBatch.Begin();
            DrawText(_bannerFont, title, new Vector2(centerX - titleSize.X / 2, top), titleColor);
            DrawText(_debugFont, subtitle, new Vector2(centerX - subtitleSize.X / 2, top + titleSize.Y + 4), Color.White);
            spriteBatch.End();

            void DrawText(SpriteFont font, string text, Vector2 position, Color color)
            {
                // Whole pixels, or the text gets blurry
                position = Vector2.Floor(position);
                spriteBatch.DrawString(font, text, position + new Vector2(2), Color.Black * opacity);
                spriteBatch.DrawString(font, text, position, color * opacity);
            }
        }

        private void DrawWithShadow(string text, Vector2 position, Color color)
        {
            spriteBatch.DrawString(_debugFont, text, position, Color.White);
        }
        #endregion

        #region Commands
        public void ProccessCommand(string command)
        {
            player.InterruptInput = false;
            commands.Run(command, _cursor.Grid);
        }
        #endregion
    }
}