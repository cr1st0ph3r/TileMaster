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

        /// <summary>The chance that a defeated enemy leaves a heart while the player has little health, and a star while there is little mana. The same on every difficulty.</summary>
        public const double OrbChance = 0.2;

        /// <summary>Below this part of the health or mana of the player, enemies can leave an <see cref="Orb"/>.</summary>
        public const float OrbThreshold = 0.5f;

        /// <summary>No more critters appear on their own while this many are alive, on any difficulty. They take no room from the enemies.</summary>
        public const int MaxCritters = 5;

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

        /// <summary>How many of each kind appear at most every <see cref="SpawnInterval"/> to reach <see cref="ForcedEnemyCount"/>.</summary>
        private const int MaxForcedPerKind = 10;

        /// <summary>
        /// Seconds an enemy can be off-screen before it is removed. Enough to walk in from where it appeared; those stuck
        /// in some cave would otherwise fill <see cref="MaxEnemies"/> and nothing would reach the player anymore.
        /// </summary>
        public const float MaxOffScreenTime = 15f;

        /// <summary>Seconds a boss can be off-screen before it comes back to the player. Longer than its jumps, which can go above the screen.</summary>
        public const float BossReturnTime = 5f;

        /// <summary>Seconds after which a boss that neither gets anywhere nor touches the player is stuck, like under a roof or in a pit. Only if blocks stop it, see <see cref="BossStuckHops"/>.</summary>
        public const float BossStuckTime = 5f;

        /// <summary>How many hops of a boss have to be in vain for it to be stuck, see <see cref="Hop.HopsInVain"/>.</summary>
        private const int BossStuckHops = 2;

        /// <summary>How far (tiles) a boss has to get to not be stuck. More than mobs go back and forth when they can't reach the player.</summary>
        private const int BossProgressTiles = Movement.MaxDetourTiles + 2;

        /// <summary>How far (tiles) above the place where it was stuck a boss reappears.</summary>
        public const int BossEscapeTiles = 10;

        /// <summary>How fast the mobs that another one calls jump out of it to the sides, in pixels per second.</summary>
        private const float SummonedSpeed = 150f;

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
        // Of the bosses that were defeated while their part of the map was not loaded
        private readonly List<Point> crumblingThrones = new List<Point>();
        private float spawnTimer = InitialSpawnDelay;
        private bool wasDaylight;
        // That of the last update, for what the player does between two
        private Rectangle lastVisibleArea;

        public IReadOnlyList<Mob> Mobs => mobs;

        /// <summary>Whether there is a boss. Until it is defeated, or the player is, no other mob appears on its own: only those it calls.</summary>
        public bool IsBossAlive => mobs.Exists(mob => mob.IsBoss);

        /// <summary>Changes how often enemies appear, how hard they hit and what they leave. Can change at any time.</summary>
        public Difficulty Difficulty { get; set; } = Difficulty.Normal;

        /// <summary>
        /// For stress tests: how many enemies to keep alive, whatever the difficulty, the chances and the limits of each kind say.
        /// They still need a place where they could appear. Null for the normal rules.
        /// </summary>
        public int? ForcedEnemyCount { get; set; }

        /// <summary>The enemies alive, without those that still hang from a ceiling.</summary>
        public int EnemyCount => Count(MobType.Enemy, roosting: false);

        private DifficultyRules Rules => DifficultyRules.Of(Difficulty);

        /// <summary>Whether the sun drives away the mobs that fear the day. Clouds keep it off them, also without rain.</summary>
        private bool IsDaylight => map.dayNight.IsSunUp && !map.weather.IsCloudy;

        /// <summary>Raised when one of the mobs makes a sound.</summary>
        public event Action<Mob, Sound> SoundMade;

        /// <summary>Raised when one of the mobs throws something, which is already flying to the player. See <see cref="ReferenceMob.Throw"/>.</summary>
        public event Action<Projectile> Thrown;

        /// <summary>Raised when one of the mobs loses health, see <see cref="Entity.Entity.Damaged"/>.</summary>
        public event Action<Entity.Entity, int> MobDamaged;

        /// <summary>Raised when one of the mobs is removed because it has no health left. Those that despawn, leave or are caught don't count.</summary>
        public event Action<Mob> Defeated;

        /// <summary>Raised with the enemy whose defeat was the last one the player needed to know all about its kind, see <see cref="MobAlmanac"/>.</summary>
        public event Action<Mob> AddedToAlmanac;

        /// <param name="content">Where the sprites are loaded from, or null to run without graphics.</param>
        public MobManager(Map.Map map, Player player, ContentManager content, Random random = null)
        {
            this.map = map;
            this.player = player;
            this.content = content;
            this.random = random ?? new Random();
            wasDaylight = IsDaylight;
            map.IsThroneEmpty = tile => crumblingThrones.Contains(new Point(tile.X, tile.Y)) || mobs.Exists(mob => mob.Throne == new Point(tile.X, tile.Y));
        }

        /// <summary>Seconds a boss takes to get up from its throne.</summary>
        public const float WakeTime = 1.5f;

        /// <summary>Makes the boss that sits on a throne get up and fight. Nothing happens while there is another boss.</summary>
        /// <param name="throne">The tile that has the item.</param>
        public void Wake(Tile throne)
        {
            var place = new Point(throne.X, throne.Y);
            if (map.IsThroneEmpty(throne)) return;
            if (IsBossAlive)
            {
                map.Notify("Finish the other fight first!", Color.Yellow, 1.7f);
                return;
            }

            var item = throne.PlacedItem;
            var reference = Global.ReferenceMobs.Find(mob => mob.Name == item.Boss);
            var position = new Vector2((throne.X + item.Width / 2f) * Global.TileSize - reference.HitboxWidth / 2f, (throne.Y + item.Height) * Global.TileSize - reference.HitboxHeight);
            var boss = Spawn(reference, position, level: PickLevel(reference, position));
            boss.Throne = place;
            boss.StartAction(MobAction.Waking, WakeTime, player);
            map.Notify($"The {boss.Name} has awoken!", Color.OrangeRed);
        }

        /// <summary>Lets the boss of a lure drop from above the player, see <see cref="Item.SummonsBoss"/>.</summary>
        /// <returns>False if it doesn't come, because there is another boss or no room for it. The player is told why.</returns>
        public bool CallBoss(Item lure)
        {
            if (IsBossAlive)
            {
                map.Notify("Finish the other fight first!", Color.Yellow, 1.7f);
                return false;
            }

            var reference = Global.ReferenceMobs.Find(mob => mob.Name == lure.SummonsBoss);
            if (!TryFindPlaceAbovePlayer(new Point(reference.HitboxWidth, reference.HitboxHeight), lastVisibleArea, out Vector2 position))
            {
                map.Notify($"There is no room for the {reference.Name} here. Try it in the open.", Color.Yellow, 1.7f);
                return false;
            }
            Spawn(reference, position, level: PickLevel(reference, position));
            map.Notify($"The {reference.Name} has come!", Color.OrangeRed);
            return true;
        }

        /// <summary>Takes away the thrones of the defeated bosses, as soon as they are loaded.</summary>
        private void RemoveThrones() => crumblingThrones.RemoveAll(throne =>
        {
            if (!map.RemovePlacedItem(throne.X, throne.Y)) return false;
            map.Notify("The throne crumbles to dust.", Color.LightGray);
            return true;
        });

        /// <summary>Adds a mob with its top-left corner at a position in world pixels.</summary>
        /// <param name="holdsItem">Whether it carries its <see cref="ReferenceMob.HeldItem"/>, or null to leave it to chance.</param>
        /// <param name="level">See <see cref="PickLevel"/>.</param>
        /// <param name="roosts">Whether it hangs from the block or branch above, see <see cref="Fly.Roost"/>, or on a thread, see <see cref="Ambush.Hang"/>. Only for mobs that do so.</param>
        public Mob Spawn(ReferenceMob reference, Vector2 position, bool? holdsItem = null, int level = 1, bool roosts = false)
        {
            // Up to the wood, which is thinner than its tile
            if (roosts && TreeAutotile.IsHorizontalBranch(map, (int)position.X / Global.TileSize, (int)position.Y / Global.TileSize - 1)) position.Y -= TreeAutotile.BranchMargin;

            var mob = new Mob();
            mob.Load(content, position, reference, level);
            mob.PickThrow(random);
            if (roosts && mob.Movement is Fly fly) fly.Roost();
            if (roosts && mob.Movement is Ambush ambush) ambush.Hang(mob);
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
            lastVisibleArea = visibleArea;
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
                    LeaveOrbs(mob);
                    if (mob.Throne is Point throne) crumblingThrones.Add(throne);
                    if (mob.WasAttacked && player != null)
                    {
                        player.AddExperience(LevelRules.GetExperience(mob, player.Level));
                        player.Records.AddDefeat(mob.ReferenceId);
                        if (mob.MobType == MobType.Enemy && player.Records.Defeated[mob.ReferenceId] == MobAlmanac.GetDefeatsNeeded(mob.IsBoss)) AddedToAlmanac?.Invoke(mob);
                    }
                    Defeated?.Invoke(mob);
                    map.Notify($"{mob.Name} defeated", Color.OrangeRed, 1.7f);
                    continue;
                }
                if (mob.IsBoss && IsOutsidePersistenceArea(mob, persistenceArea))
                {
                    // It waits there, where the map may not be loaded, until there is a place for it near the player
                    mob.OffScreenTime = BossReturnTime;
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
                    if (!mob.IsBoss && mob.OffScreenTime > (mob.IsRetreating ? 0f : MaxOffScreenTime))
                    {
                        mobs.RemoveAt(i);
                        continue;
                    }
                    if (!mob.IsRetreating) mob.Target = player;
                }
                else if (mob.OffScreenTime > 0 && !IsTimeFor(Global.ReferenceMobs.Find(reference => reference.Id == mob.ReferenceId)?.Spawn))
                {
                    // Makes room for those of the other part of the day
                    mobs.RemoveAt(i);
                    continue;
                }
                if (mob.Throw?.KeepDistance > 0) mob.HasTargetInSight = player.Health > 0 && GetThrowDistance(mob) <= mob.Throw.MaxDistance && CanSeePlayer(GetThrowStart(mob));
                mob.Update(gameTime, map);
                if (mob.IsBoss) FreeStuckBoss(mob, (float)gameTime.ElapsedGameTime.TotalSeconds, visibleArea);
                HitDoor(mob, (float)gameTime.ElapsedGameTime.TotalSeconds);
                UpdateAttacks(mob, (float)gameTime.ElapsedGameTime.TotalSeconds);
                HurtPlayerOnContact(mob);
                ThrowAtPlayer(mob, (float)gameTime.ElapsedGameTime.TotalSeconds);
                CallForHelp(mob, (float)gameTime.ElapsedGameTime.TotalSeconds);
            }

            RemoveThrones();
            spawnTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (spawnTimer <= 0)
            {
                spawnTimer = SpawnInterval;
                if (IsBossAlive) BringBackBosses(visibleArea);
                else
                {
                    SpawnMobs(visibleArea, persistenceArea);
                    if (ForcedEnemyCount != null) SpawnForcedEnemies(visibleArea, persistenceArea);
                }
            }
            return drops;
        }

        /// <summary>Whether it is the part of the day in which mobs with this rule appear.</summary>
        private bool IsTimeFor(MobSpawnRule rule) => rule?.Time switch
        {
            SpawnTime.Day => IsDaylight,
            SpawnTime.Night => !map.dayNight.IsSunUp,
            _ => true
        };

        /// <summary>Removes the critters that the bug net of the player touches. They count neither as defeated nor leave their drops.</summary>
        /// <returns>What they turned into, and where, in world pixels.</returns>
        public List<(Item Item, int Quantity, Vector2 Position)> CatchCritters()
        {
            var caught = new List<(Item Item, int Quantity, Vector2 Position)>();
            for (int i = mobs.Count - 1; i >= 0; i--)
            {
                var mob = mobs[i];
                if (mob.CaughtItem == null || mob.Health < 1 || !player.TryCatch(mob, map)) continue;

                mobs.RemoveAt(i);
                caught.Add((mob.CaughtItem, 1, mob.GetRectangle().Center.ToVector2()));
            }
            return caught;
        }

        /// <summary>Puts the bosses that the player left behind above them again, so running away doesn't end the fight.</summary>
        private void BringBackBosses(Rectangle visibleArea)
        {
            foreach (var mob in mobs)
            {
                if (!mob.IsBoss || mob.OffScreenTime < BossReturnTime) continue;
                // It may not fit anywhere, like around a narrow cave. Then it tries again later
                if (TryFindPlaceAbovePlayer(mob.GetRectangle().Size, visibleArea, out Vector2 position)) Reappear(mob, position);
            }
        }

        /// <summary>
        /// Looks for the closest place to the player, on the screen and up to <see cref="BossEscapeTiles"/> above them, where a boss fits.
        /// Those with nothing between them and the player come first.
        /// </summary>
        private bool TryFindPlaceAbovePlayer(Point size, Rectangle visibleArea, out Vector2 position)
        {
            const int MinTilesAbove = 4;
            Rectangle target = player.GetRectangle();
            foreach (bool needsSight in new[] { true, false })
            {
                for (int column = 0; column * Global.TileSize <= visibleArea.Width; column++)
                {
                    foreach (int side in column == 0 ? new[] { 1 } : new[] { 1, -1 })
                    {
                        for (int row = BossEscapeTiles; row >= MinTilesAbove; row--)
                        {
                            var bounds = new Rectangle(target.Center.X - size.X / 2 + side * column * Global.TileSize,
                                target.Top - row * Global.TileSize - size.Y, size.X, size.Y);
                            // Its top can be above the screen, because it falls into view
                            if (bounds.Left < Math.Max(0, visibleArea.Left) || bounds.Right > visibleArea.Right || bounds.Top < 0 || bounds.Bottom <= visibleArea.Top) continue;
                            if (!IsFreeAndDark(bounds, 1f) || needsSight && !CanSeePlayer(bounds.Center.ToVector2())) continue;

                            position = new Vector2(bounds.X, bounds.Y);
                            return true;
                        }
                    }
                }
            }
            position = Vector2.Zero;
            return false;
        }

        private static void Reappear(Mob boss, Vector2 position)
        {
            boss.Teleport(position);
            boss.velocity = Vector2.Zero;
            boss.OffScreenTime = 0f;
            boss.ProgressPosition = null;
            boss.TimeWithoutProgress = 0f;
            if (boss.Movement is Hop hop) hop.HopsInVain = 0;
        }

        /// <summary>
        /// Lets a boss that is stuck reappear above where it was, so it can't be trapped and shot from a distance. If it doesn't fit there,
        /// or it fell back to where it was stuck before, it reappears above the player instead.
        /// </summary>
        private void FreeStuckBoss(Mob boss, float dt, Rectangle visibleArea)
        {
            if (boss.Movement is not Hop hop) return;

            float progressDistance = BossProgressTiles * Global.TileSize;
            Vector2 position = boss.GetPosition();
            boss.TimeWithoutProgress += dt;

            // Only where it stands counts: jumping in place is no progress
            bool gotSomewhere = boss.IsOnSolidBlock && (boss.ProgressPosition is not Vector2 last || Vector2.Distance(last, position) >= progressDistance);
            bool touchesPlayer = boss.GetRectangle().Intersects(player.GetRectangle());
            if (gotSomewhere) boss.ProgressPosition = position;
            if (gotSomewhere || touchesPlayer)
            {
                boss.TimeWithoutProgress = 0f;
                hop.HopsInVain = 0;
                // It got away from there, so the next time is a new one
                if (touchesPlayer || boss.StuckPosition is Vector2 old && Vector2.Distance(old, position) >= progressDistance) boss.StuckPosition = null;
            }
            // Around a player who dodges it, it doesn't get far either, but nothing is in its way
            if (boss.TimeWithoutProgress < BossStuckTime || hop.HopsInVain < BossStuckHops) return;

            // Where it stood, because it may be high in a jump now
            Vector2 stuckAt = boss.ProgressPosition ?? position;
            bool isStuckAgain = boss.StuckPosition is Vector2 before && Vector2.Distance(before, stuckAt) < progressDistance;
            boss.StuckPosition = stuckAt;

            Rectangle above = boss.GetRectangle();
            above.Y -= BossEscapeTiles * Global.TileSize;
            if (!isStuckAgain && above.Top >= 0 && IsFreeAndDark(above, 1f)) Reappear(boss, new Vector2(position.X, above.Y));
            else if (TryFindPlaceAbovePlayer(boss.GetRectangle().Size, visibleArea, out Vector2 place)) Reappear(boss, place);
            // Without a place for it, it tries again after a while
            else boss.TimeWithoutProgress = 0f;
        }

        /// <summary>Lets a mob with a <see cref="ReferenceMob.Summon"/> rule call others now and then, while it stands on the screen. They jump out of it to both sides.</summary>
        private void CallForHelp(Mob mob, float dt)
        {
            if (mob.Summon == null || mob.Health < 1 || mob.Summon.OnlyEnraged && !mob.IsEnraged) return;

            if (mob.SummonCooldown > 0) mob.SummonCooldown -= dt;
            if (mob.SummonCooldown > 0 || !mob.IsOnSolidBlock || mob.OffScreenTime > 0 || mob.Action != MobAction.None) return;

            mob.SummonCooldown = mob.Summon.Interval;
            // Also counts those of other bosses, and those left by a defeated one
            int limit = Math.Min(mob.Summon.MaxAlive, Rules.GetEnemyLimit(mob.Summon.MaxAlive));
            int room = limit - mobs.FindAll(other => other.SummonedBy != null).Count;
            int count = Math.Min(room, random.Next(mob.Summon.Min, mob.Summon.Max + 1));
            if (count <= 0) return;

            Rectangle bounds = mob.GetRectangle();
            for (int i = 0; i < count; i++)
            {
                var reference = mob.Summon.References[random.Next(mob.Summon.References.Count)];
                // Inside of it, where there are no blocks
                float side = (i + 0.5f) / count; // from 0 to 1
                var position = new Vector2(bounds.Left + (bounds.Width - reference.HitboxWidth) * side, bounds.Center.Y - reference.HitboxHeight / 2);
                var helper = Spawn(reference, position, level: PickLevel(reference, position));
                helper.SummonedBy = mob;
                helper.Jump();
                helper.velocity.X = (side * 2f - 1f) * SummonedSpeed;
            }
            map.Notify($"{mob.Name} calls for help!", Color.OrangeRed, 1.7f);
        }

        /// <summary>Adds the item the mob carries, and those of its <see cref="Mob.Drops"/> and of the event of the world and the biome that chance and the age of the player allow.</summary>
        private void AddDrops(Mob mob, List<(Item Item, int Quantity, Vector2 Position)> drops)
        {
            Vector2 position = mob.GetRectangle().Center.ToVector2();
            if (mob.HeldItem != null) drops.Add((mob.HeldItem, 1, position));

            var all = new List<MobDrop>(mob.Drops);
            if (mob.MobType == MobType.Enemy && WorldEventRules.All.GetValueOrDefault(map.events.Current)?.EnemyDrop is MobDrop extra
                && !all.Exists(own => own.ItemId == extra.ItemId)) all.Add(extra);
            if (mob.MobType == MobType.Enemy && GetGroundBiome(mob) is Biome biome && BiomeDropRules.All.TryGetValue(biome, out var ofBiome)) all.Add(ofBiome);
            foreach (var drop in all)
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

        /// <summary>The biome of the ground below a mob, which may be flying high above it, or null.</summary>
        private Biome? GetGroundBiome(Mob mob)
        {
            var center = mob.GetRectangle().Center;
            int x = center.X / Global.TileSize, y = center.Y / Global.TileSize;
            while (map.GetLayer(y + 1) is Layer.Sky or Layer.Surface && map.GetTileAt(x, y + 1) is { IsOccupied: false }) y++;
            return Map.BiomeFinder.GetBiome(map, x, y);
        }

        /// <summary>Leaves a heart or a mana star, or both, if the player is running low and is lucky. Critters leave none.</summary>
        private void LeaveOrbs(Mob mob)
        {
            if (player == null || player.Health <= 0 || mob.MobType == MobType.Critter) return;

            Vector2 position = mob.GetRectangle().Center.ToVector2();
            if (player.Health < player.MaxHealth * OrbThreshold && random.NextDouble() < OrbChance) map.pickups.Spawn(position, Orb.Heart, player);
            if (player.Mana < player.MaxMana * OrbThreshold && random.NextDouble() < OrbChance) map.pickups.Spawn(position, Orb.ManaStar, player);
        }

        /// <summary>The lights carried and worn by mobs, and the glow of the enemies while the player has <see cref="Bonuses.RevealsEnemies"/>, for <see cref="TileShadeManager.Update"/>. A new list each time.</summary>
        public List<LightSource> GetLights()
        {
            var lights = new List<LightSource>();
            bool revealsEnemies = player?.ActiveBonuses.RevealsEnemies ?? false;
            foreach (var mob in mobs)
            {
                lights.AddRange(mob.GetLights(revealsEnemies));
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
        /// Those still around at sunset, or when clouds come, go back to chasing the player, and those of the day leave instead. Those that hang from a ceiling stay in its shade,
        /// but a branch gives none, so those that hang from one also leave.
        /// </summary>
        private void UpdateRetreats(bool isDaylight, Rectangle visibleArea)
        {
            foreach (var mob in mobs)
            {
                Rectangle bounds = mob.GetRectangle();
                bool isInShade = mob.IsRoosting && Fly.GetPerch(mob, map)?.IsOccupied != false;
                mob.IsRetreating = (isDaylight ? mob.RetreatsAtDawn : mob.RetreatsAtDusk) && !isInShade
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

        /// <summary>The closed door the mob is touching on the side of its target, or null. They take secret ones for a wall.</summary>
        private Tile FindDoorInTheWay(Mob mob)
        {
            const int Reach = 2; // pixels
            Rectangle bounds = mob.GetRectangle();
            bool goesLeft = mob.Target.GetPosition().X < mob.GetPosition().X;
            int x = (goesLeft ? bounds.Left - Reach : bounds.Right - 1 + Reach) / Global.TileSize;
            for (int y = bounds.Top / Global.TileSize; y <= (bounds.Bottom - 1) / Global.TileSize; y++)
            {
                if (map.FindDoor(map.GetTileAt(x, y)) is Tile door && door.IsOccupied && !door.PlacedItem.IsSecret) return door;
            }
            return null;
        }

        /// <summary>What an attack of a mob does to the player, before the armor. 0 where mobs do no damage.</summary>
        private int GetDamage(Mob mob, int power)
        {
            int damage = Rules.GetDamage(power);
            return damage <= 0 ? 0 : Math.Max(1, damage - player.ActiveBonuses.GetDefense(mob));
        }

        private void HurtPlayerOnContact(Mob mob)
        {
            if (mob.MobType != MobType.Enemy || mob.Health < 1 || mob.Action is MobAction.Waking or MobAction.Stunned) return;
            if (mob.GetRectangle().Intersects(player.GetRectangle())) HurtPlayer(mob, mob.Action == MobAction.Charging ? mob.ChargePower : mob.AttackPower);
        }

        private void HurtPlayer(Mob mob, int power)
        {
            int damage = GetDamage(mob, power);
            // While nothing can hurt the player, mobs give no debuffs either
            if (damage <= 0 || player.IsImmune) return;

            int direction = player.GetRectangle().Center.X < mob.GetRectangle().Center.X ? -1 : 1;
            player.TakeDamage(damage, new Vector2(ContactKnockback.X * direction, ContactKnockback.Y));
            mob.HitDebuff?.Apply(player, map, random);
            // A hit always does at least 1, so not without the bonus
            int returned = player.ActiveBonuses.AttackerDamage;
            if (returned > 0) mob.TakeDamage(returned, Vector2.Zero);
        }

        /// <summary>Lets a mob with a <see cref="ReferenceMob.Swing"/> or a <see cref="ReferenceMob.Charge"/> use them, each after its warning.</summary>
        private void UpdateAttacks(Mob mob, float dt)
        {
            if (mob.Swing == null && mob.Charge == null || mob.Health < 1) return;

            if (mob.IsEnraged && !mob.HasShownRage)
            {
                mob.HasShownRage = true;
                map.Notify($"The eyes of the {mob.Name} burn!", Color.OrangeRed);
            }

            float pace = mob.IsEnraged ? mob.Rage.SpeedFactor : 1f;
            mob.SwingCooldown -= dt * pace;
            // Only what it can do on its feet counts, so there is always a while between a charge and the next
            if (mob.Action == MobAction.None) mob.ChargeCooldown -= dt * pace;

            switch (mob.UpdateAction(dt))
            {
                case MobAction.RaisingSword:
                    mob.StartAction(MobAction.Swinging, MobSwing.Duration);
                    mob.MakeSound(Sound.SwordSwing);
                    break;
                case MobAction.Bracing:
                    mob.StartAction(MobAction.Charging, MobCharge.MaxDuration);
                    mob.ChargeCooldown = mob.Charge.Interval;
                    break;
            }

            if (mob.Action == MobAction.Swinging && IsInReach(mob, onlyInFront: true)) HurtPlayer(mob, mob.AttackPower);
            if (mob.Action != MobAction.None || !mob.IsOnSolidBlock || mob.IsRetreating || mob.OffScreenTime > 0 || player.Health <= 0) return;

            if (mob.Charge != null && mob.ChargeCooldown <= 0 && CanChargeAtPlayer(mob)) mob.StartAction(MobAction.Bracing, mob.Charge.WindUp, player);
            else if (mob.Swing != null && mob.SwingCooldown <= 0 && IsInReach(mob, onlyInFront: false))
            {
                mob.StartAction(MobAction.RaisingSword, mob.Swing.WindUp, player);
                mob.SwingCooldown = mob.Swing.Interval;
            }
        }

        /// <summary>Whether the weapon of a mob gets to the player, with no block in between.</summary>
        /// <param name="onlyInFront">Whether only the side it faces counts, or also the other, to which it could turn.</param>
        private bool IsInReach(Mob mob, bool onlyInFront)
        {
            int reach = (int)(mob.Swing.Reach * Global.TileSize);
            Rectangle area = mob.GetRectangle();
            area.Y -= reach;
            area.Height += reach;
            bool facesLeft = mob.ChargeDirection < 0;
            if (!onlyInFront || facesLeft) area.X -= reach;
            area.Width += onlyInFront ? reach : 2 * reach;
            return area.Intersects(player.GetRectangle()) && CanSeePlayer(mob.GetRectangle().Center.ToVector2());
        }

        /// <summary>Whether the player is where a charge would get: far enough to the side, and about as high.</summary>
        private bool CanChargeAtPlayer(Mob mob)
        {
            Rectangle bounds = mob.GetRectangle(), target = player.GetRectangle();
            return Math.Abs(target.Center.X - bounds.Center.X) >= MobCharge.MinDistance * Global.TileSize
                && Math.Abs(target.Bottom - bounds.Bottom) <= MobCharge.MaxHeightDifference * Global.TileSize
                && CanSeePlayer(bounds.Center.ToVector2());
        }

        /// <summary>Lets a mob that throws do it, while it is on screen and sees the player neither too close nor too far away.</summary>
        private void ThrowAtPlayer(Mob mob, float dt)
        {
            if (mob.Throw == null || mob.Health < 1) return;

            int damage = GetDamage(mob, mob.ThrowPower);
            if (mob.UpdateThrow(dt))
            {
                if (damage > 0) Thrown?.Invoke(CreateThrown(mob, damage));
                mob.PickThrow(random);
                return;
            }
            if (!mob.CanThrow || damage <= 0 || mob.IsRetreating || !(mob.IsOnSolidBlock || mob.Movement is Fly { IsRoosting: false }) || mob.OffScreenTime > 0 || player.Health <= 0) return;

            float distance = GetThrowDistance(mob);
            if (distance < mob.Throw.MinDistance || distance > mob.Throw.MaxDistance || !CanSeePlayer(GetThrowStart(mob))) return;

            mob.StartThrow(player);
        }

        /// <summary>Where what it throws starts, in world pixels: at the height of a raised arm, unless its rule says another.</summary>
        private static Vector2 GetThrowStart(Mob mob)
        {
            Rectangle bounds = mob.GetRectangle();
            return new Vector2(bounds.Center.X, bounds.Top + (mob.Throw.StartY ?? bounds.Height / 4));
        }

        /// <summary>How far what it throws has to go to the player, in tiles.</summary>
        private float GetThrowDistance(Mob mob) => Vector2.Distance(GetThrowStart(mob), player.GetRectangle().Center.ToVector2()) / Global.TileSize;

        /// <summary>Something thrown to where the player is now, so a moving player can dodge it: in an arc, or straight if it doesn't fall.</summary>
        private Projectile CreateThrown(Mob mob, int damage)
        {
            Vector2 start = GetThrowStart(mob);
            Vector2 way = player.GetRectangle().Center.ToVector2() - start;
            float time = Math.Max(way.Length() / mob.Throw.Speed, 0.1f);
            float rise = mob.ThrownItem.AffectedByGravity ? Entity.Entity.Gravity * time / 2f : 0f;
            var velocity = new Vector2(way.X / time, way.Y / time - rise);
            // The arc is longer than the straight way, and it goes on if it misses
            float maxDistance = mob.Throw.MaxDistance * Global.TileSize * 4f;
            return new Projectile(mob.ThrownItem, start, velocity, maxDistance, damage, mob.Throw.Knockback) { TargetPlayer = player, Random = random };
        }

        /// <summary>Whether no block is on the straight line from a place, in world pixels, to the player.</summary>
        private bool CanSeePlayer(Vector2 start) => map.IsInSight(start, player.GetRectangle().Center.ToVector2());

        private void SpawnMobs(Rectangle visibleArea, Rectangle persistenceArea)
        {
            float enemyChance = Rules.SpawnChance * (player?.ActiveBonuses.SpawnRateFactor ?? 1f) * map.events.SpawnRateFactor;
            foreach (var reference in Global.ReferenceMobs)
            {
                if (reference.Spawn == null) continue;

                // The difficulty, the bonuses of the player and the events are only about the enemies
                bool isCritter = reference.MobType == MobType.Critter;
                if (!isCritter && ForcedEnemyCount != null) continue;

                bool roosts = reference.Spawn.RoostChance > 0 && random.NextDouble() < reference.Spawn.RoostChance;
                int limit = roosts ? Rules.GetEnemyLimit(MaxRoosting)
                    : isCritter ? MaxCritters
                    : Rules.GetEnemyLimit(Math.Min(MaxEnemies, reference.Spawn.MaxEnemies));
                float chance = isCritter ? reference.Spawn.Chance : reference.Spawn.Chance * enemyChance;
                if (HasMaxOfKind(reference)) continue;
                if (Count(reference.MobType, roosts) >= limit || random.NextDouble() >= chance) continue;

                if (TryFindSpawnPosition(reference, visibleArea, persistenceArea, out Vector2 position, roosts))
                {
                    Spawn(reference, position, level: PickLevel(reference, position), roosts: roosts);
                }
            }
        }

        private bool HasMaxOfKind(ReferenceMob reference) =>
            reference.Spawn.MaxOfKind > 0 && mobs.FindAll(mob => mob.ReferenceId == reference.Id).Count >= reference.Spawn.MaxOfKind;

        /// <summary>Adds enemies of every kind that can appear here, in turns, until there are as many as <see cref="ForcedEnemyCount"/>.</summary>
        private void SpawnForcedEnemies(Rectangle visibleArea, Rectangle persistenceArea)
        {
            int missing = ForcedEnemyCount.Value - EnemyCount;
            if (missing <= 0) return;

            var kinds = Global.ReferenceMobs.FindAll(reference => reference.Spawn != null && reference.MobType == MobType.Enemy);
            for (int round = 0; round < MaxForcedPerKind && kinds.Count > 0; round++)
            {
                for (int i = kinds.Count - 1; i >= 0; i--)
                {
                    var reference = kinds[i];
                    if (HasMaxOfKind(reference) || !TryFindSpawnPosition(reference, visibleArea, persistenceArea, out Vector2 position))
                    {
                        // Not tried again until the next time, because looking for a place in vain is slow
                        kinds.RemoveAt(i);
                        continue;
                    }
                    Spawn(reference, position, level: PickLevel(reference, position));
                    if (--missing == 0) return;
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
            if (player?.Level < reference.Spawn.MinPlayerLevel) return false;
            if (reference.Spawn.NeedsRain && !map.weather.IsRaining || !IsTimeFor(reference.Spawn)) return false;
            if (reference.Spawn.Event is WorldEvent worldEvent && map.events.Current != worldEvent) return false;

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
                    while (y * tileSize > spawnArea.Top && map.GetTileAt(x, y - 1)?.IsOccupied == false && !TreeAutotile.IsHorizontalBranch(map, x, y - 1)
                        && !(reference.HangsOnThread && IsUnderLeaves(x, y))) y--;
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

                bool fits = roosts ? CanRoostAt(bounds, reference.Spawn.MaxLight, reference.HangsOnThread)
                    : reference.Flies ? IsFreeAndDark(bounds, reference.Spawn.MaxLight)
                    : CanSpawnAt(bounds, reference.Spawn.MaxLight);
                // High up in a tree or in a tall cave there may be nothing around that tells of the biome, but there is on the ground
                int home = y;
                if (fits && reference.Movement == "Broom" && !Broom.IsHighEnough(bounds, map)) continue;
                if (fits && roosts && reference.HangsOnThread && !TryFindGroundBelow(x, y, Ambush.NoticeDepth, out home)) continue;
                if (fits && IsAtHome(reference, x, home))
                {
                    position = new Vector2(bounds.X, bounds.Y);
                    return true;
                }
            }
            return false;
        }

        /// <summary>Whether a mob belongs to the biome of a tile, or to that of the player if its rule says so. Those without a biome belong everywhere but in the void, the underworld and the dungeon, which only have their own. Critters also live where <see cref="Map.BiomeFinder.GetSharedLife"/> says, enemies don't.</summary>
        private bool IsAtHome(ReferenceMob reference, int x, int y)
        {
            if (reference.Spawn.UsesPlayerBiome && player != null)
            {
                Vector2 place = player.GetPosition();
                (x, y) = ((int)place.X / Global.TileSize, (int)place.Y / Global.TileSize);
            }
            var biome = Map.BiomeFinder.GetBiome(map, x, y);
            return reference.Spawn.Biome is Biome home ? biome == home || reference.MobType == MobType.Critter && Map.BiomeFinder.GetSharedLife(biome, map.GetLayer(y)) == home : biome is not (Biome.Void or Biome.Underworld or Biome.Dungeon);
        }

        /// <summary>Whether a mob fits in <paramref name="bounds"/> (world pixels), standing on a block, out of the water and of cacti, and in the dark.</summary>
        public bool CanSpawnAt(Rectangle bounds, float maxLight)
        {
            var ground = map.GetTileAt(bounds.Left / Global.TileSize, (bounds.Bottom - 1) / Global.TileSize + 1);
            return ground != null && ground.IsOccupied && !ground.IsSlope && IsFreeAndDark(bounds, maxLight);
        }

        /// <summary>Whether a mob fits in <paramref name="bounds"/> (world pixels), hanging from a flat block with nothing else on it, like a stalactite, or from a horizontal branch, and in the dark.</summary>
        /// <param name="onThread">For those that hang on a thread: the lowest leaves of a tree are enough, and vines are not in the way.</param>
        public bool CanRoostAt(Rectangle bounds, float maxLight, bool onThread = false)
        {
            int row = bounds.Top / Global.TileSize;
            for (int x = bounds.Left / Global.TileSize; x <= (bounds.Right - 1) / Global.TileSize; x++)
            {
                var ceiling = map.GetTileAt(x, row - 1);
                bool canHold = ceiling != null && (ceiling.IsOccupied && !ceiling.IsSlope || TreeAutotile.IsHorizontalBranch(map, x, row - 1)
                    || onThread && IsUnderLeaves(x, row));
                var place = map.GetTileAt(x, row);
                if (!canHold || !(onThread ? IsAirOrVine(place) : place?.TileId == (int)TileType.Air)) return false;
            }
            return IsFreeAndDark(bounds, maxLight);
        }

        private bool IsUnderLeaves(int x, int y) => IsAirOrVine(map.GetTileAt(x, y)) && TreeSpecies.IsLeaf(map.GetTileAt(x, y - 1)?.TileId);

        private static bool IsAirOrVine(Tile tile) => tile != null && (tile.TileId == (int)TileType.Air || VineManager.IsVine(tile));

        /// <param name="ground">The row right above the first block below a place.</param>
        /// <returns>False if there is none within some tiles, or its chunk is not loaded.</returns>
        private bool TryFindGroundBelow(int x, int y, int maxTiles, out int ground)
        {
            for (ground = y; ground <= y + maxTiles; ground++)
            {
                var below = map.GetTileAt(x, ground + 1);
                if (below == null) return false;
                if (below.IsOccupied) return true;
            }
            return false;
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
