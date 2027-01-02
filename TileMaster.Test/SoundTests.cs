using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Misc;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class SoundTests : IDisposable
    {
        private const int GroundRow = 60;
        private const int Tile = 16;

        private readonly List<ReferenceMob> _previousMobs = Global.ReferenceMobs;

        public SoundTests()
        {
            Global.ReferenceMobs = DataLoader.LoadMobs(DataLoader.LoadItems(null));
        }

        public void Dispose()
        {
            Global.ReferenceMobs = _previousMobs;
        }

        private static GameTime Frame(float seconds) => new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(seconds));

        private static Map.Map CreateMap()
        {
            var map = TestHelper.CreateTestMap(6, 4);
            for (int y = GroundRow; y < map.TilesHigh; y++)
                for (int x = 0; x < map.TilesWide; x++)
                {
                    var tile = map.GetTileAt(x, y);
                    tile.TileId = (int)TileType.Dirt;
                    tile.IsOccupied = tile.IsSolid = true;
                }
            return map;
        }

        [Fact]
        public void EverySlime_SoundsOncePerHop()
        {
            var slimes = Global.ReferenceMobs.Where(mob => mob.Name.EndsWith("Slime")).ToList();
            Assert.Equal(12, slimes.Count);
            foreach (var slime in slimes)
            {
                var map = CreateMap();
                var mobs = new MobManager(map, null, null);
                var sounds = new List<Sound>();
                mobs.SoundMade += (_, sound) => sounds.Add(sound);
                var mob = mobs.Spawn(slime, new Vector2(30 * Tile, GroundRow * Tile - slime.HitboxHeight));
                mob.Target = new Entity.Entity();
                mob.Target.SetPosition(new Vector2(180 * Tile, GroundRow * Tile));

                int hops = 0;
                for (int i = 0; i < 60 * 12; i++)
                {
                    float before = mob.velocity.Y;
                    mob.Update(Frame(1 / 60f), map);
                    if (mob.velocity.Y < -100f && before >= 0f) hops++;
                }
                Assert.True(hops >= 4);
                Assert.Equal(Enumerable.Repeat(Sound.SlimeJump, hops), sounds);
            }
        }

        [Fact]
        public void Zombie_GrowlsNowAndThen()
        {
            var map = CreateMap();
            var mobs = new MobManager(map, null, null);
            var times = new List<float>();
            float time = 0f;
            mobs.SoundMade += (_, sound) =>
            {
                Assert.Equal(Sound.ZombieGrowl, sound);
                times.Add(time);
            };
            var zombie = mobs.Spawn(Global.ReferenceMobs[(int)Mobs.Zombie], new Vector2(30 * Tile, GroundRow * Tile - 48));
            for (int i = 0; i < 30 * 300; i++, time += 1 / 30f) zombie.Update(Frame(1 / 30f), map);

            Assert.InRange(times[0], 0f, Mob.MaxIdleSoundInterval + 0.1f);
            foreach (var (last, next) in times.Zip(times.Skip(1)))
            {
                Assert.InRange(next - last, Mob.MinIdleSoundInterval - 0.1f, Mob.MaxIdleSoundInterval + 0.1f);
            }
        }

        [Theory]
        [InlineData(Mobs.Zombie)]
        [InlineData(Mobs.MinerZombie)]
        [InlineData(Mobs.FungalZombie)]
        [InlineData(Mobs.FrozenZombie)]
        [InlineData(Mobs.RaincoatZombie)]
        public void Zombies_SoundOncePerHit_AlsoTheLastOne(Mobs type)
        {
            var mobs = new MobManager(CreateMap(), null, null);
            var sounds = new List<Sound>();
            mobs.SoundMade += (_, sound) => sounds.Add(sound);
            var zombie = mobs.Spawn(Global.ReferenceMobs[(int)type], new Vector2(30 * Tile, GroundRow * Tile - 48));

            zombie.TakeDamage(1, Vector2.Zero);
            Assert.Equal(new[] { Sound.ZombieHurt }, sounds);
            zombie.TakeDamage(1000, Vector2.Zero);
            Assert.Equal(new[] { Sound.ZombieHurt, Sound.ZombieHurt }, sounds);
        }

        [Theory]
        [InlineData(Mobs.CaveBat)]
        [InlineData(Mobs.FungalBat)]
        public void Bats_SoundOncePerHit_AndDifferentlyWhenTheyDie(Mobs type)
        {
            var mobs = new MobManager(CreateMap(), null, null);
            var sounds = new List<Sound>();
            mobs.SoundMade += (_, sound) => sounds.Add(sound);
            var bat = mobs.Spawn(Global.ReferenceMobs[(int)type], new Vector2(30 * Tile, GroundRow * Tile - 48));

            bat.TakeDamage(1, Vector2.Zero);
            Assert.Equal(new[] { Sound.BatHurt }, sounds);
            bat.TakeDamage(1000, Vector2.Zero);
            Assert.Equal(new[] { Sound.BatHurt, Sound.BatDeath }, sounds);
        }

        [Fact]
        public void EverySkeleton_RattlesWhenItIsHit_AndFallsApartInTheEnd()
        {
            var skeletons = Global.ReferenceMobs.Where(mob => mob.Family == MobFamily.Skeleton).ToList();
            Assert.Equal(5, skeletons.Count);
            foreach (var skeleton in skeletons)
            {
                var mobs = new MobManager(CreateMap(), null, null);
                var sounds = new List<Sound>();
                mobs.SoundMade += (_, sound) => sounds.Add(sound);
                var mob = mobs.Spawn(skeleton, new Vector2(30 * Tile, GroundRow * Tile - skeleton.HitboxHeight));

                Assert.Equal(Sound.BonesWalk, mob.WalkSound);
                mob.TakeDamage(1, Vector2.Zero);
                mob.TakeDamage(10000, Vector2.Zero);
                Assert.Equal(new[] { Sound.BonesHurt, Sound.BonesDeath }, sounds);
            }
        }

        [Fact]
        public void Skeleton_IsHeardOnlyWhileItWalks()
        {
            var map = CreateMap();
            var mobs = new MobManager(map, null, null);
            var sounds = new SoundManager(null);
            Mob Spawn(Mobs type) => mobs.Spawn(Global.ReferenceMobs[(int)type], new Vector2(30 * Tile, GroundRow * Tile - 48));
            var skeleton = Spawn(Mobs.ArmoredSkeleton);
            var zombie = Spawn(Mobs.Zombie);
            void Run(float seconds, IReadOnlyList<Mob> alive)
            {
                for (int i = 0; i < seconds * 60; i++)
                {
                    foreach (var mob in alive) mob.Update(Frame(1 / 60f), map);
                    sounds.UpdateWalks(Frame(1 / 60f), alive, Vector2.Zero);
                }
            }

            Run(1f, mobs.Mobs);
            Assert.Equal(0f, sounds.GetWalkLevel(skeleton));

            skeleton.Target = zombie.Target = new Entity.Entity();
            skeleton.Target.SetPosition(new Vector2(180 * Tile, GroundRow * Tile));
            Run(1f, mobs.Mobs);
            Assert.Equal((1f, 0f), (sounds.GetWalkLevel(skeleton), sounds.GetWalkLevel(zombie)));

            // In the air there are no steps
            skeleton.Jump();
            Run(0.3f, mobs.Mobs);
            Assert.Equal(0f, sounds.GetWalkLevel(skeleton));
            Run(1f, mobs.Mobs);
            Assert.Equal(1f, sounds.GetWalkLevel(skeleton));

            skeleton.Target = null;
            Run(2f, mobs.Mobs);
            Assert.Equal(0f, sounds.GetWalkLevel(skeleton));

            // Also when it is defeated or left behind on the way
            skeleton.Target = zombie.Target;
            Run(1f, mobs.Mobs);
            Assert.Equal(1f, sounds.GetWalkLevel(skeleton));
            Run(0.5f, new List<Mob>());
            Assert.Equal(0f, sounds.GetWalkLevel(skeleton));
        }

        [Fact]
        public void Hornet_BuzzesWhileItFlies_AndBatsDont()
        {
            var map = CreateMap();
            var mobs = new MobManager(map, null, null);
            var sounds = new SoundManager(null);
            Mob Spawn(Mobs type) => mobs.Spawn(Global.ReferenceMobs[(int)type], new Vector2(30 * Tile, (GroundRow - 20) * Tile));
            var hornet = Spawn(Mobs.Hornet);
            var bat = Spawn(Mobs.CaveBat);
            void Run(float seconds, IReadOnlyList<Mob> alive)
            {
                for (int i = 0; i < seconds * 60; i++)
                {
                    foreach (var mob in alive) mob.Update(Frame(1 / 60f), map);
                    sounds.UpdateWalks(Frame(1 / 60f), alive, Vector2.Zero);
                }
            }

            Assert.Equal(Sound.BeeFly, hornet.WalkSound);
            Run(1f, mobs.Mobs);
            Assert.Equal((1f, 0f), (sounds.GetWalkLevel(hornet), sounds.GetWalkLevel(bat)));

            // Once it is gone, so is the sound
            Run(0.5f, new List<Mob>());
            Assert.Equal(0f, sounds.GetWalkLevel(hornet));
        }

        [Fact]
        public void EverySword_SoundsOncePerSwing_AndToolsDont()
        {
            // Not all are named so, like the Slime Slayer
            static bool IsSword(Entity.Item item) => item.IsWeapon && !item.IsRangedWeapon;
            var items = DataLoader.LoadItems(null).Where(item => item.SwingTime > 0).ToList();
            Assert.Equal(12, items.Count(IsSword));
            foreach (var item in items)
            {
                var player = new Player();
                var sounds = new List<Sound?>();
                player.Swung += swung => sounds.Add(SoundManager.GetSwingSound(swung));

                player.Swing(item, Vector2.Zero);
                // While the first swing goes on, which only asks for another one
                player.Swing(item, Vector2.Zero);
                Assert.Equal(new Sound?[] { IsSword(item) ? Sound.SwordSwing : null }, sounds);
            }
        }

        private static Entity.Item GetItem(Items item) => Global.ReferenceItems.Single(i => i.Id == (int)item);

        [Theory]
        [InlineData(Items.WoodenBow, Items.WoodenArrow, Sound.BowShot)]
        [InlineData(Items.WoodenBow, Items.FireArrow, Sound.BowShot)]
        [InlineData(Items.WoodenBow, Items.VoidArrow, Sound.BowShot)]
        [InlineData(Items.VoidBow, Items.WoodenArrow, Sound.BowShot)]
        [InlineData(Items.IceBow, null, Sound.BowShot)]
        [InlineData(Items.Slingshot, Items.Pebble, null)]
        public void Bow_SoundsOncePerShot_AndTheSlingshotDoesnt(Items weapon, Items? ammo, Sound? expected)
        {
            var projectiles = new ProjectileManager(CreateMap(), new Player(), new List<Mob>());
            var sounds = new List<Sound?>();
            projectiles.Shot += shot => sounds.Add(SoundManager.GetShotSound(shot));

            projectiles.Shoot(GetItem(weapon), ammo is Items used ? GetItem(used) : null, new Vector2(500, 0));
            Assert.Equal(new[] { expected }, sounds);
        }

        [Theory]
        [InlineData(Items.ArcaneTome, Sound.ArcaneCast)]
        [InlineData(Items.FireTome, Sound.FireCast)]
        [InlineData(Items.IceTome, Sound.IceCast)]
        [InlineData(Items.AnglerTome, Sound.ArcaneCast)]
        public void Tome_SoundsLikeItsSpell_OncePerCast(Items tome, Sound expected)
        {
            var projectiles = new ProjectileManager(CreateMap(), new Player(), new List<Mob>());
            var sounds = new List<Sound?>();
            projectiles.Shot += shot => sounds.Add(SoundManager.GetShotSound(shot));

            projectiles.Cast(GetItem(tome), new Vector2(500, 0));
            Assert.Equal(new Sound?[] { expected }, sounds);
        }

        [Fact]
        public void EverySpell_HasSounds()
        {
            var tomes = DataLoader.LoadItems(null).Where(item => item.ToolAction == ToolAction.CastSpell).ToList();
            Assert.NotEmpty(tomes);
            Assert.All(tomes, tome =>
            {
                Assert.NotNull(SoundManager.GetShotSound(tome));
                Assert.NotNull(SoundManager.GetImpactSound(tome));
            });
        }

        [Theory]
        [InlineData(Items.WoodenArrow, false, Sound.ArrowHit)]
        [InlineData(Items.WoodenArrow, true, Sound.ArrowHit)]
        [InlineData(Items.FireArrow, false, Sound.ArrowHit)]
        [InlineData(Items.FireArrow, true, Sound.ArrowHit)]
        [InlineData(Items.VoidArrow, false, Sound.ArrowHit)]
        [InlineData(Items.VoidArrow, true, Sound.ArrowHit)]
        [InlineData(Items.IceBow, true, Sound.IceHit)]
        [InlineData(Items.Pebble, false, null)]
        [InlineData(Items.ArcaneTome, false, Sound.ArcaneHit)]
        [InlineData(Items.ArcaneTome, true, Sound.ArcaneHit)]
        [InlineData(Items.FireTome, false, Sound.FireHit)]
        [InlineData(Items.FireTome, true, Sound.FireHit)]
        [InlineData(Items.IceTome, false, Sound.IceHit)]
        [InlineData(Items.IceTome, true, Sound.IceHit)]
        public void ArrowOrSpell_SoundsOnce_WhenItHitsABlockOrAMob(Items ammo, bool atMob, Sound? expected)
        {
            var map = CreateMap();
            var mobs = new MobManager(map, null, null);
            var zombie = mobs.Spawn(Global.ReferenceMobs[(int)Mobs.Zombie], new Vector2(30 * Tile, GroundRow * Tile - 48));
            var projectiles = new ProjectileManager(map, new Player(), mobs.Mobs);
            var sounds = new List<Sound?>();
            projectiles.Hit += hit => sounds.Add(SoundManager.GetImpactSound(hit.AmmunitionItem));

            var velocity = atMob ? new Vector2(600, 0) : new Vector2(0, 600);
            var start = new Vector2(27 * Tile, zombie.GetRectangle().Center.Y);
            projectiles.Add(new Projectile(GetItem(ammo), start, velocity, 1600, 1, 0) { Targets = mobs.Mobs });
            // Also while it is stuck
            for (int i = 0; i < 60; i++) projectiles.Update(Frame(1 / 60f));

            Assert.Equal(new[] { expected }, sounds);
            Assert.Equal(atMob, zombie.WasAttacked);
        }

        [Fact]
        public void Arrow_ThatHitsNothing_IsSilent()
        {
            var projectiles = new ProjectileManager(CreateMap(), new Player(), new List<Mob>());
            int hits = 0;
            projectiles.Hit += _ => hits++;
            projectiles.Add(new Projectile(GetItem(Items.WoodenArrow), new Vector2(27 * Tile, 20 * Tile), new Vector2(600, 0), 100, 1, 0));
            for (int i = 0; i < 60; i++) projectiles.Update(Frame(1 / 60f));

            Assert.Empty(projectiles.Projectiles);
            Assert.Equal(0, hits);
        }

        [Theory]
        [InlineData(Layer.Sky, false)]
        [InlineData(Layer.Surface, false)]
        [InlineData(Layer.Caverns, true)]
        [InlineData(Layer.Underground, true)]
        [InlineData(Layer.Underworld, false)]
        public void Drops_FallOnlyInTheCaves(Layer layer, bool expected)
        {
            var sounds = new SoundManager(null, new Random(1));
            int drops = 0;
            for (int i = 0; i < 300; i++) if (sounds.UpdateCaveDrops(Frame(1f), layer)) drops++;

            if (expected) Assert.InRange(drops, 300 / (int)(SoundManager.MaxDropInterval + 1), 300 / (int)SoundManager.MinDropInterval);
            else Assert.Equal(0, drops);
        }

        private static void RunBackground(SoundManager sounds, float seconds, Ambience? place, bool isNight)
        {
            for (int i = 0; i < seconds * 60; i++) sounds.UpdateBackground(Frame(1 / 60f), place, isNight);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Background_FadesIn_InItsBiome_AndOutElsewhere(bool isNight)
        {
            var sounds = new SoundManager(null);
            void CheckLevel(float min, float max)
            {
                var (day, night) = sounds.GetBackgroundLevels(Ambience.Forest);
                Assert.InRange(isNight ? night : day, min, max);
                Assert.Equal(0f, isNight ? day : night); // the right one from the start, without blending
            }

            RunBackground(sounds, 5f, null, isNight);
            CheckLevel(0f, 0f);
            foreach (Ambience? elsewhere in new Ambience?[] { Ambience.Caves, null })
            {
                RunBackground(sounds, SoundManager.BackgroundFadeTime / 2, Ambience.Forest, isNight);
                CheckLevel(0.45f, 0.55f);
                RunBackground(sounds, SoundManager.BackgroundFadeTime, Ambience.Forest, isNight);
                CheckLevel(1f, 1f);
                RunBackground(sounds, SoundManager.BackgroundFadeTime / 2, elsewhere, isNight);
                CheckLevel(0.45f, 0.55f);
                RunBackground(sounds, SoundManager.BackgroundFadeTime, elsewhere, isNight);
                CheckLevel(0f, 0f);
            }
        }

        [Fact]
        public void Caves_SoundTheSame_DayAndNight()
        {
            var sounds = new SoundManager(null);
            foreach (bool isNight in new[] { false, true, false })
            {
                RunBackground(sounds, SoundManager.BackgroundFadeTime + 1f, Ambience.Caves, isNight);
                Assert.Equal((1f, 0f), sounds.GetBackgroundLevels(Ambience.Caves));
            }
        }

        [Theory]
        [InlineData(Layer.Sky, null, null)]
        [InlineData(Layer.Surface, Biome.Forest, Ambience.Forest)]
        [InlineData(Layer.Surface, Biome.Desert, Ambience.Desert)]
        [InlineData(Layer.Surface, Biome.TundraForest, Ambience.Tundra)]
        [InlineData(Layer.Surface, null, null)]
        [InlineData(Layer.Caverns, null, Ambience.Caves)]
        [InlineData(Layer.Underground, null, Ambience.Caves)]
        [InlineData(Layer.Underworld, null, null)]
        [InlineData(Layer.Caverns, Biome.Fungal, Ambience.Caves)]
        [InlineData(Layer.Caverns, Biome.Geode, Ambience.Geode)]
        [InlineData(Layer.Underground, Biome.Geode, Ambience.Geode)]
        [InlineData(Layer.Surface, Biome.Void, Ambience.Void)]
        [InlineData(Layer.Caverns, Biome.Void, Ambience.Void)]
        [InlineData(Layer.Underground, Biome.Void, Ambience.Void)]
        [InlineData(Layer.Underworld, Biome.Void, Ambience.Void)]
        public void EachPlace_HasItsBackground(Layer layer, Biome? biome, Ambience? expected)
        {
            Assert.Equal(expected, SoundManager.GetAmbience(layer, biome));
        }

        [Fact]
        public void Background_BlendsBetweenDayAndNight()
        {
            var sounds = new SoundManager(null);
            RunBackground(sounds, SoundManager.BackgroundFadeTime + 1f, Ambience.Forest, false);
            Assert.Equal((1f, 0f), sounds.GetBackgroundLevels(Ambience.Forest));

            foreach (bool isNight in new[] { true, false })
            {
                RunBackground(sounds, SoundManager.DayNightFadeTime / 2, Ambience.Forest, isNight);
                var (day, night) = sounds.GetBackgroundLevels(Ambience.Forest);
                // Both are heard, and together are as loud as one alone
                Assert.InRange(day, 0.65f, 0.75f);
                Assert.InRange(night, 0.65f, 0.75f);
                RunBackground(sounds, SoundManager.DayNightFadeTime / 2 + 1f, Ambience.Forest, isNight);
                Assert.Equal(isNight ? (0f, 1f) : (1f, 0f), sounds.GetBackgroundLevels(Ambience.Forest));
            }
        }

        [Theory]
        [InlineData(Layer.Surface, Biome.Forest, true, Ambience.Rain)]
        [InlineData(Layer.Surface, Biome.Forest, false, Ambience.Forest)]
        [InlineData(Layer.Surface, null, true, Ambience.Rain)]
        [InlineData(Layer.Sky, null, true, Ambience.Rain)]
        [InlineData(Layer.Caverns, null, true, Ambience.Caves)]
        [InlineData(Layer.Caverns, Biome.Geode, true, Ambience.Geode)]
        [InlineData(Layer.Underworld, null, true, null)]
        [InlineData(Layer.Surface, Biome.Void, true, Ambience.Void)]
        public void Rain_IsHeardInsteadOfTheForest_ButNotUnderground(Layer layer, Biome? biome, bool isRaining, Ambience? expected)
        {
            Assert.Equal(expected, SoundManager.GetAmbience(layer, biome, isRaining));
        }

        [Theory]
        [InlineData("forest_day")]
        [InlineData("forest_night")]
        [InlineData("cave_bg")]
        [InlineData("desert_bg")]
        [InlineData("tundra_bg")]
        [InlineData("rain_bg")]
        [InlineData("void_bg")]
        [InlineData("geode_bg")]
        public void Backgrounds_RepeatWithoutAGap(string file)
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Content", "Audio", file + ".ogg");
            int frames;
            using (var reader = new NVorbis.VorbisReader(path)) frames = (int)reader.TotalSamples;
            using var ogg = new OggLoop(File.OpenRead(path));
            int channels = ogg.Channels;
            Assert.InRange(channels, 1, 2);

            var first = new byte[frames * channels * 2];
            ogg.Read(first);
            // No jump from the end to the start, which clicks. Encoders fill the end with silence, up to a multiple of 64 samples,
            // so the sound has to be cut to such a length before
            int Step(int from, int to) => Enumerable.Range(0, channels).Max(channel =>
                Math.Abs(BitConverter.ToInt16(first, (to * channels + channel) * 2) - BitConverter.ToInt16(first, (from * channels + channel) * 2)));
            int biggestStep = 0;
            for (int i = 1; i < 44100 * 10; i++) biggestStep = Math.Max(biggestStep, Step(i - 1, i));
            Assert.InRange(Step(frames - 1, 0), 0, biggestStep);
            // In pieces that don't line up with the end of the file, like when it is played
            var piece = new byte[4410 * channels * 2];
            for (int start = 0; start < 44100 * channels * 2 * 5; start += piece.Length)
            {
                ogg.Read(piece);
                Assert.True(piece.AsSpan().SequenceEqual(first.AsSpan(start, piece.Length)), $"different at byte {start}");
            }
        }

        [Fact]
        public void Sounds_FadeWithDistance_AndComeFromTheirSide()
        {
            var listener = new Vector2(5000, 3000);
            Assert.Equal((1f, 0f), SoundManager.GetVolumeAndPan(listener, listener));

            var near = SoundManager.GetVolumeAndPan(listener + new Vector2(200, 0), listener);
            var far = SoundManager.GetVolumeAndPan(listener + new Vector2(600, 0), listener);
            var left = SoundManager.GetVolumeAndPan(listener - new Vector2(200, 0), listener);
            Assert.True(near.Volume > far.Volume && far.Volume > 0f);
            Assert.True(near.Pan > 0f);
            Assert.Equal((near.Volume, -near.Pan), left);

            Assert.Equal(0f, SoundManager.GetVolumeAndPan(listener + new Vector2(0, SoundManager.HearingDistance), listener).Volume);
            Assert.InRange(SoundManager.GetVolumeAndPan(listener + new Vector2(1e6f, 0), listener).Pan, 0f, 1f);
        }

        [Fact]
        public void EveryFileOfASound_IsUsed_ButNotTwiceInARow()
        {
            var sounds = new SoundManager(null, new Random(1));
            var picked = Enumerable.Range(0, 200).Select(_ => sounds.PickVariant(Sound.ZombieGrowl)).ToList();

            Assert.Equal(new[] { 0, 1, 2, 3 }, picked.Distinct().OrderBy(i => i));
            Assert.All(picked.Zip(picked.Skip(1)), pair => Assert.NotEqual(pair.First, pair.Second));
            Assert.Equal(0, sounds.PickVariant(Sound.SlimeJump));
            Assert.Equal(0, sounds.PickVariant(Sound.SlimeJump));
        }
    }
}
