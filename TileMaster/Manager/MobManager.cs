using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.MobMovement;
using TileMaster.Entity.Tiles;
using TileMaster.Map;
using TileMaster.Model;

namespace TileMaster.Manager
{
    /// <summary>
    /// Owns the living mobs: spawns enemies and critters around the screen, updates them, lets the enemies hurt the player (and nothing else)
    /// and removes the ones that died or were left behind.
    /// </summary>
    /// <remarks>
    /// Mobs with a <see cref="ReferenceMob.Spawn"/> rule in Mobs.json appear on their own. They always do so off-screen,
    /// inside the area where the lighting is up to date and mobs are kept alive.
    /// </remarks>
    public class MobManager
    {
        /// <summary>No more enemies appear on their own while this many are alive, on normal difficulty.</summary>
        public const int MaxEnemies = 5;

        /// <summary>No more critters appear on their own while this many are alive, on any difficulty. They take no room from the enemies.</summary>
        public const int MaxCritters = 3;

        /// <summary>
        /// No more mobs appear hanging from the ceilings while this many do, on normal difficulty. They take no room from those that
        /// already chase the player, and wait until the player comes near or goes away.
        /// </summary>
        public const int MaxRoosting = 3;

        /// <summary>How far from the screen mobs can appear. Has to stay below <see cref="TileShadeManager.LightMarginTiles"/>.</summary>
        private const int SpawnRangeTiles = 40;

        /// <summary>Tiles around the screen where nothing appears, so mobs don't pop up at its edge.</summary>
        private const int ScreenMarginTiles = 3;

        /// <summary>Places tried each time a mob is due. Most of them are inside the ground or lit.</summary>
        private const int PositionAttempts = 20;

        private const float SpawnInterval = 1f;

        /// <summary>
        /// Seconds an enemy can be off-screen before it is removed. Enough to walk in from where it appeared; those stuck
        /// in some cave would otherwise fill <see cref="MaxEnemies"/> and nothing would reach the player anymore.
        /// </summary>
        public const float MaxOffScreenTime = 15f;

        /// <summary>Time without spawns after loading or respawning, for the chunks and the lighting to be ready.</summary>
        private const float InitialSpawnDelay = 5f;

        private static readonly Vector2 ContactKnockback = new Vector2(250f, -200f);

        /// <summary>Seconds between the blows of a mob to a door.</summary>
        public const float DoorHitInterval = 1f;

        private readonly Map.Map map;
        private readonly Player player;
        private readonly ContentManager content;
        private readonly Random random;
        private readonly List<Mob> mobs = new List<Mob>();
        private float spawnTimer = InitialSpawnDelay;
        private bool wasDaylight;

        public IReadOnlyList<Mob> Mobs => mobs;

        /// <summary>Changes how often enemies appear, how hard they hit and what they leave. Can change at any time.</summary>
        public Difficulty Difficulty { get; set; } = Difficulty.Normal;

        private DifficultyRules Rules => DifficultyRules.Of(Difficulty);

        /// <summary>Whether the sun drives away the mobs that fear the day. Clouds keep it off them, also without rain.</summary>
        private bool IsDaylight => map.dayNight.IsSunUp && !map.weather.IsCloudy;

        /// <summary>Raised when one of the mobs makes a sound.</summary>
        public event Action<Mob, Sound> SoundMade;

        /// <summary>Raised when one of the mobs throws something, which is already flying to the player. See <see cref="ReferenceMob.Throw"/>.</summary>
        public event Action<Projectile> Thrown;

        /// <summary>Raised when one of the mobs loses health, see <see cref="Entity.Entity.Damaged"/>.</summary>
        public event Action<Entity.Entity, int> MobDamaged;

        /// <param name="content">Where the sprites are loaded from, or null to run without graphics.</param>
        public MobManager(Map.Map map, Player player, ContentManager content, Random random = null)
        {
            this.map = map;
            this.player = player;
            this.content = content;
            this.random = random ?? new Random();
            wasDaylight = IsDaylight;
        }

        /// <summary>Adds a mob with its top-left corner at a position in world pixels.</summary>
        /// <param name="holdsItem">Whether it carries its <see cref="ReferenceMob.HeldItem"/>, or null to leave it to chance.</param>
        /// <param name="level">See <see cref="PickLevel"/>.</param>
        /// <param name="roosts">Whether it hangs from the block or branch above, see <see cref="Fly.Roost"/>. Only for mobs that fly.</param>
        public Mob Spawn(ReferenceMob reference, Vector2 position, bool? holdsItem = null, int level = 1, bool roosts = false)
        {
            // Up to the wood, which is thinner than its tile
            if (roosts && TreeAutotile.IsHorizontalBranch(map, (int)position.X / Global.TileSize, (int)position.Y / Global.TileSize - 1)) position.Y -= TreeAutotile.BranchMargin;

            var mob = new Mob();
            mob.Load(content, position, reference, level);
            if (roosts && mob.Movement is Fly fly) fly.Roost();
            mob.SoundMade += (source, sound) => SoundMade?.Invoke(source, sound);
            mob.Damaged += (source, damage) => MobDamaged?.Invoke(source, damage);
            if (reference.HeldItem != null && (holdsItem ?? random.NextDouble() < reference.HeldItem.Chance))
            {
                mob.HeldItem = Global.ReferenceItems[reference.HeldItem.ItemId];
            }
            mobs.Add(mob);
            return mob;
        }

        /// <summary>A level for a new mob at a position in world pixels, by the depth, the level of the player and the difficulty.</summary>
        public int PickLevel(ReferenceMob reference, Vector2 position) => reference.MobType == MobType.Critter ? 1
            : LevelRules.PickMobLevel(player?.Level ?? 1, map.GetLayer((int)position.Y / Global.TileSize), Rules, random);

        /// <summary>Removes every mob, and holds back new ones for a moment.</summary>
        public void Clear()
        {
            mobs.Clear();
            spawnTimer = InitialSpawnDelay;
        }

        /// <param name="visibleArea">The area on screen, in world pixels.</param>
        /// <param name="persistenceArea">The area outside of which mobs are removed, in world pixels.</param>
        /// <returns>The items left by the mobs that were defeated, and where, in world pixels.</returns>
        public List<(Item Item, int Quantity, Vector2 Position)> Update(GameTime gameTime, Rectangle visibleArea, Rectangle persistenceArea)
        {
            var drops = new List<(Item Item, int Quantity, Vector2 Position)>();
            bool isDaylight = IsDaylight;
            if (isDaylight != wasDaylight)
            {
                wasDaylight = isDaylight;
                UpdateRetreats(isDaylight, visibleArea);
            }

            // A bit larger than the screen, because sprites are wider than their hitboxes
            Rectangle screen = visibleArea;
            screen.Inflate(Global.TileSize, Global.TileSize);

            for (int i = mobs.Count - 1; i >= 0; i--)
            {
                var mob = mobs[i];
                if (mob.Health < 1)
                {
                    mobs.RemoveAt(i);
                    AddDrops(mob, drops);
                    if (mob.WasAttacked && player != null)
                    {
                        player.AddExperience(LevelRules.GetExperience(mob, player.Level));
                        player.Records.AddDefeat(mob.ReferenceId);
                    }
                    map.Notify($"{mob.Name} defeated", Color.OrangeRed, 1.7f);
                    continue;
                }
                // Despawn any mob that wandered too far from the screen (also catches mobs that left the map)
                if (IsOutsidePersistenceArea(mob, persistenceArea))
                {
                    mobs.RemoveAt(i);
                    // Critters and those that roost stay where they are when the player leaves, so this would be on the screen all the time
                    if (mob.MobType == MobType.Enemy && !mob.IsRoosting) map.Notify($"{mob.Name} despawned", Color.Yellow, 1.7f);
                    continue;
                }

                // Those that roost wait for the player, however long it takes
                mob.OffScreenTime = mob.IsRoosting || mob.GetRectangle().Intersects(screen) ? 0f : mob.OffScreenTime + (float)gameTime.ElapsedGameTime.TotalSeconds;
                if (mob.MobType == MobType.Enemy)
                {
                    if (mob.OffScreenTime > (mob.IsRetreating ? 0f : MaxOffScreenTime))
                    {
                        mobs.RemoveAt(i);
                        continue;
                    }
                    if (!mob.IsRetreating) mob.Target = player;
                }
                mob.Update(gameTime, map);
                HitDoor(mob, (float)gameTime.ElapsedGameTime.TotalSeconds);
                HurtPlayerOnContact(mob);
                ThrowAtPlayer(mob, (float)gameTime.ElapsedGameTime.TotalSeconds);
            }

            spawnTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (spawnTimer <= 0)
            {
                spawnTimer = SpawnInterval;
                SpawnMobs(visibleArea, persistenceArea);
            }
            return drops;
        }

        /// <summary>Adds the item the mob carries, and those of its <see cref="Mob.Drops"/> that chance and the age of the player allow.</summary>
        private void AddDrops(Mob mob, List<(Item Item, int Quantity, Vector2 Position)> drops)
        {
            Vector2 position = mob.GetRectangle().Center.ToVector2();
            if (mob.HeldItem != null) drops.Add((mob.HeldItem, 1, position));

            foreach (var drop in mob.Drops)
            {
                var item = Global.ReferenceItems[drop.ItemId];
                if (item.Age > player?.Age) continue;

                // Above 1, the rest is the chance to leave it again
                for (double chance = Rules.GetLootChance(drop.Chance); random.NextDouble() < chance; chance--)
                {
                    drops.Add((item, random.Next(drop.Min, drop.Max + 1), position));
                }
            }
        }

        /// <summary>The lights carried and worn by mobs, for <see cref="TileShadeManager.Update"/>. A new list each time.</summary>
        public List<LightSource> GetLights()
        {
            var lights = new List<LightSource>();
            foreach (var mob in mobs)
            {
                lights.AddRange(mob.GetLights());
            }
            return lights;
        }

        public void Draw(SpriteBatch spriteBatch, Func<Entity.Entity, Color> getLight)
        {
            foreach (var mob in mobs)
            {
                mob.Draw(spriteBatch, getLight(mob));
            }
        }

        /// <summary>
        /// Returns true when the mob's position is outside <paramref name="persistenceArea"/> (world pixels),
        /// meaning it should be despawned. See <see cref="Camera.GetPersistenceArea(float)"/>.
        /// </summary>
        public static bool IsOutsidePersistenceArea(Mob mob, Rectangle persistenceArea)
        {
            Vector2 position = mob.GetPosition();
            return position.X < persistenceArea.Left
                || position.X >= persistenceArea.Right
                || position.Y < persistenceArea.Top
                || position.Y >= persistenceArea.Bottom;
        }

        /// <summary>
        /// At sunrise, or when the sky clears during the day, sends the mobs of the surface layer that fear the day towards the closest side of the screen.
        /// Those still around at sunset, or when clouds come, go back to chasing the player. Those that hang from a ceiling stay in its shade,
        /// but a branch gives none, so those that hang from one also leave.
        /// </summary>
        private void UpdateRetreats(bool isDaylight, Rectangle visibleArea)
        {
            foreach (var mob in mobs)
            {
                Rectangle bounds = mob.GetRectangle();
                bool isInShade = mob.IsRoosting && Fly.GetPerch(mob, map)?.IsOccupied != false;
                mob.IsRetreating = isDaylight && mob.RetreatsAtDawn && !isInShade
                    && map.GetLayer((bounds.Bottom - 1) / Global.TileSize) == Layer.Surface;
                if (!mob.IsRetreating) continue;
                (mob.Movement as Fly)?.Wake();

                bool goLeft = bounds.Center.X < visibleArea.Center.X;
                // At the end of the world there is nothing off-screen to walk to
                if (visibleArea.Left <= 0) goLeft = false;
                else if (visibleArea.Right >= map.TilesWide * Global.TileSize) goLeft = true;

                // Far enough to never be reached
                mob.Target = new Entity.Entity();
                mob.Target.SetPosition(new Vector2(goLeft ? -1e6f : 1e6f, bounds.Y));
            }
        }

        /// <summary>Lets a mob that can break doors hit the closed one between it and its target.</summary>
        private void HitDoor(Mob mob, float dt)
        {
            if (mob.DoorCooldown > 0) mob.DoorCooldown -= dt;
            if (mob.DoorDamage <= 0 || !Rules.BreaksDoors || mob.DoorCooldown > 0 || mob.Target == null) return;

            var door = FindDoorInTheWay(mob);
            if (door == null) return;

            mob.DoorCooldown = DoorHitInterval;
            var item = door.PlacedItem;
            if (map.DamageDoor(door, mob.DoorDamage)) map.Notify($"{mob.Name} destroyed the {item.Name.ToLower()}!", Color.OrangeRed);
            else map.Notify($"{mob.Name} hits the {item.Name.ToLower()}: {door.MiningProgress}/{item.Hardness}", Color.Orange, 0.8f);
        }

        /// <summary>The closed door the mob is touching on the side of its target, or null.</summary>
        private Tile FindDoorInTheWay(Mob mob)
        {
            const int Reach = 2; // pixels
            Rectangle bounds = mob.GetRectangle();
            bool goesLeft = mob.Target.GetPosition().X < mob.GetPosition().X;
            int x = (goesLeft ? bounds.Left - Reach : bounds.Right - 1 + Reach) / Global.TileSize;
            for (int y = bounds.Top / Global.TileSize; y <= (bounds.Bottom - 1) / Global.TileSize; y++)
            {
                if (map.FindDoor(map.GetTileAt(x, y)) is Tile door && door.IsOccupied) return door;
            }
            return null;
        }

        private void HurtPlayerOnContact(Mob mob)
        {
            int damage = Rules.GetDamage(mob.AttackPower);
            if (mob.MobType != MobType.Enemy || damage <= 0 || mob.Health < 1) return;

            Rectangle mobBounds = mob.GetRectangle();
            Rectangle playerBounds = player.GetRectangle();
            // While nothing can hurt the player, mobs give no debuffs either
            if (!mobBounds.Intersects(playerBounds) || player.IsImmune) return;

            int direction = playerBounds.Center.X < mobBounds.Center.X ? -1 : 1;
            player.TakeDamage(damage, new Vector2(ContactKnockback.X * direction, ContactKnockback.Y));
            if (mob.HitDebuff != null) player.AddEffect(mob.HitDebuff.Type, mob.HitDebuff.Seconds);
            // A hit always does at least 1, so not without the bonus
            int returned = player.ActiveBonuses.AttackerDamage;
            if (returned > 0) mob.TakeDamage(returned, Vector2.Zero);
        }

        /// <summary>Lets a mob that throws do it, while it is on screen and sees the player neither too close nor too far away.</summary>
        private void ThrowAtPlayer(Mob mob, float dt)
        {
            if (mob.Throw == null || mob.Health < 1) return;

            int damage = Rules.GetDamage(mob.ThrowPower);
            if (mob.UpdateThrow(dt))
            {
                if (damage > 0) Thrown?.Invoke(CreateThrown(mob, damage));
                return;
            }
            if (!mob.CanThrow || damage <= 0 || mob.IsRetreating || !mob.IsOnSolidBlock || mob.OffScreenTime > 0 || player.Health <= 0) return;

            float distance = Vector2.Distance(GetThrowStart(mob), player.GetRectangle().Center.ToVector2()) / Global.TileSize;
            if (distance < mob.Throw.MinDistance || distance > mob.Throw.MaxDistance || !CanSeePlayer(mob)) return;

            mob.StartThrow(player);
        }

        /// <summary>The height of a raised arm, in world pixels.</summary>
        private static Vector2 GetThrowStart(Mob mob)
        {
            Rectangle bounds = mob.GetRectangle();
            return new Vector2(bounds.Center.X, bounds.Top + bounds.Height / 4);
        }

        /// <summary>Something thrown in an arc that ends where the player is now, so a moving player can dodge it.</summary>
        private Projectile CreateThrown(Mob mob, int damage)
        {
            Vector2 start = GetThrowStart(mob);
            Vector2 way = player.GetRectangle().Center.ToVector2() - start;
            float time = Math.Max(way.Length() / mob.Throw.Speed, 0.1f);
            var velocity = new Vector2(way.X / time, way.Y / time - Entity.Entity.Gravity * time / 2f);
            // The arc is longer than the straight way, and it goes on if it misses
            float maxDistance = mob.Throw.MaxDistance * Global.TileSize * 4f;
            return new Projectile(mob.ThrownItem, start, velocity, maxDistance, damage, mob.Throw.Knockback) { TargetPlayer = player };
        }

        /// <summary>Whether no block is on the straight line from the mob to the player.</summary>
        private bool CanSeePlayer(Mob mob)
        {
            Vector2 start = GetThrowStart(mob);
            Vector2 way = player.GetRectangle().Center.ToVector2() - start;
            int steps = (int)MathF.Ceiling(way.Length() / (Global.TileSize / 2f));
            for (int i = 0; i <= steps; i++)
            {
                Vector2 point = start + way * i / Math.Max(1, steps);
                if (map.GetTileAt((int)point.X / Global.TileSize, (int)point.Y / Global.TileSize)?.IsOccupied != false) return false;
            }
            return true;
        }

        private void SpawnMobs(Rectangle visibleArea, Rectangle persistenceArea)
        {
            float enemyChance = Rules.SpawnChance * (player?.ActiveBonuses.SpawnRateFactor ?? 1f);
            foreach (var reference in Global.ReferenceMobs)
            {
                if (reference.Spawn == null) continue;

                // The difficulty and the bonuses of the player are only about the enemies
                bool isCritter = reference.MobType == MobType.Critter;
                bool roosts = reference.Spawn.RoostChance > 0 && random.NextDouble() < reference.Spawn.RoostChance;
                int limit = roosts ? Rules.GetEnemyLimit(MaxRoosting)
                    : isCritter ? MaxCritters
                    : Rules.GetEnemyLimit(Math.Min(MaxEnemies, reference.Spawn.MaxEnemies));
                float chance = isCritter ? reference.Spawn.Chance : reference.Spawn.Chance * enemyChance;
                if (reference.Spawn.MaxOfKind > 0 && mobs.FindAll(mob => mob.ReferenceId == reference.Id).Count >= reference.Spawn.MaxOfKind) continue;
                if (Count(reference.MobType, roosts) >= limit || random.NextDouble() >= chance) continue;

                if (TryFindSpawnPosition(reference, visibleArea, persistenceArea, out Vector2 position, roosts))
                {
                    Spawn(reference, position, level: PickLevel(reference, position), roosts: roosts);
                }
            }
        }

        /// <param name="roosting">Whether to count those that hang from a ceiling, or the rest.</param>
        private int Count(MobType type, bool roosting)
        {
            int count = 0;
            foreach (var mob in mobs)
            {
                if (mob.MobType == type && mob.IsRoosting == roosting) count++;
            }
            return count;
        }

        /// <summary>
        /// Picks random spots around the screen, drops each one to the ground, and returns the first where the mob can appear.
        /// Mobs that fly stay in the air, or go up to the first ceiling or branch to roost.
        /// </summary>
        public bool TryFindSpawnPosition(ReferenceMob reference, Rectangle visibleArea, Rectangle persistenceArea, out Vector2 position, bool roosts = false)
        {
            position = Vector2.Zero;
            if (reference.Spawn.NeedsRain && !map.weather.IsRaining) return false;

            int tileSize = Global.TileSize;

            Rectangle spawnArea = visibleArea;
            spawnArea.Inflate(SpawnRangeTiles * tileSize, SpawnRangeTiles * tileSize);
            spawnArea = Rectangle.Intersect(spawnArea, persistenceArea);
            spawnArea = Rectangle.Intersect(spawnArea, new Rectangle(0, 0, map.TilesWide * tileSize, map.TilesHigh * tileSize));
            if (spawnArea.Width < tileSize || spawnArea.Height < tileSize) return false;

            Rectangle screen = visibleArea;
            screen.Inflate(ScreenMarginTiles * tileSize, ScreenMarginTiles * tileSize);

            for (int attempt = 0; attempt < PositionAttempts; attempt++)
            {
                int x = random.Next(spawnArea.Left, spawnArea.Right) / tileSize;
                int y = random.Next(spawnArea.Top, spawnArea.Bottom) / tileSize;
                if (roosts)
                {
                    while (y * tileSize > spawnArea.Top && map.GetTileAt(x, y - 1)?.IsOccupied == false && !TreeAutotile.IsHorizontalBranch(map, x, y - 1)) y--;
                }
                else if (!reference.Flies)
                {
                    while ((y + 1) * tileSize < spawnArea.Bottom && map.GetTileAt(x, y + 1)?.IsOccupied == false) y++;
                }

                int top = roosts ? y * tileSize : (y + 1) * tileSize - reference.HitboxHeight;
                var bounds = new Rectangle(x * tileSize, top, reference.HitboxWidth, reference.HitboxHeight);
                if (!spawnArea.Contains(bounds) || bounds.Intersects(screen)) continue;
                if (reference.Spawn.Layer is Layer layer && map.GetLayer(y) != layer) continue;
                if (reference.Spawn.TopLayer is Layer topLayer && map.GetLayer(y) < topLayer) continue;

                bool fits = roosts ? CanRoostAt(bounds, reference.Spawn.MaxLight)
                    : reference.Flies ? IsFreeAndDark(bounds, reference.Spawn.MaxLight)
                    : CanSpawnAt(bounds, reference.Spawn.MaxLight);
                if (fits && IsAtHome(reference, x, y))
                {
                    position = new Vector2(bounds.X, bounds.Y);
                    return true;
                }
            }
            return false;
        }

        /// <summary>Whether a mob belongs to the biome of a tile, or to that of the player if its rule says so. Those without a biome belong everywhere but in the void, which only has its own.</summary>
        private bool IsAtHome(ReferenceMob reference, int x, int y)
        {
            if (reference.Spawn.UsesPlayerBiome && player != null)
            {
                Vector2 place = player.GetPosition();
                (x, y) = ((int)place.X / Global.TileSize, (int)place.Y / Global.TileSize);
            }
            var biome = Map.BiomeFinder.GetBiome(map, x, y);
            return reference.Spawn.Biome is Biome home ? biome == home : biome != Biome.Void;
        }

        /// <summary>Whether a mob fits in <paramref name="bounds"/> (world pixels), standing on a block, out of the water and of cacti, and in the dark.</summary>
        public bool CanSpawnAt(Rectangle bounds, float maxLight)
        {
            var ground = map.GetTileAt(bounds.Left / Global.TileSize, (bounds.Bottom - 1) / Global.TileSize + 1);
            return ground != null && ground.IsOccupied && !ground.IsSlope && IsFreeAndDark(bounds, maxLight);
        }

        /// <summary>Whether a mob fits in <paramref name="bounds"/> (world pixels), hanging from a flat block with nothing else on it, like a stalactite, or from a horizontal branch, and in the dark.</summary>
        public bool CanRoostAt(Rectangle bounds, float maxLight)
        {
            int row = bounds.Top / Global.TileSize;
            for (int x = bounds.Left / Global.TileSize; x <= (bounds.Right - 1) / Global.TileSize; x++)
            {
                var ceiling = map.GetTileAt(x, row - 1);
                bool canHold = ceiling != null && (ceiling.IsOccupied && !ceiling.IsSlope || TreeAutotile.IsHorizontalBranch(map, x, row - 1));
                if (!canHold || map.GetTileAt(x, row)?.TileId != (int)TileType.Air) return false;
            }
            return IsFreeAndDark(bounds, maxLight);
        }

        private bool IsFreeAndDark(Rectangle bounds, float maxLight)
        {
            if (map.GetContactDamage(bounds) > 0) return false;

            int left = bounds.Left / Global.TileSize;
            int right = (bounds.Right - 1) / Global.TileSize;
            int top = bounds.Top / Global.TileSize;
            int bottom = (bounds.Bottom - 1) / Global.TileSize;

            for (int y = top; y <= bottom; y++)
            {
                for (int x = left; x <= right; x++)
                {
                    // Null while the chunk is not loaded
                    var tile = map.GetTileAt(x, y);
                    if (tile == null || tile.IsOccupied || tile.Water > 0) return false;

                    Color light = tile.GetLight();
                    if (Math.Max(light.R, Math.Max(light.G, light.B)) > maxLight * 255f) return false;
                }
            }
            return true;
        }
    }
}
