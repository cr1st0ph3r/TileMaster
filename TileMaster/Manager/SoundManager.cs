using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Misc;

namespace TileMaster.Manager
{
    /// <summary>
    /// Plays the sound effects. Those made somewhere in the world are quieter the further they are from the player, and come
    /// from their side. Also plays the drops that fall now and then in the caves, and the background of each biome and of the caves,
    /// which make up the ambience and have a volume of their own.
    /// </summary>
    /// <remarks>
    /// To add a sound: put its files in Content/Audio and Content.mgcb, and add it to <see cref="Sound"/> and <see cref="Definitions"/>.
    /// </remarks>
    public class SoundManager
    {
        /// <summary>Distance from the player, in world pixels, from which nothing is heard.</summary>
        public const float HearingDistance = 1100f;

        /// <summary>The most a sound goes to one side, from 0 to 1. Not all the way, which is unpleasant with headphones.</summary>
        private const float MaxPan = 0.7f;

        /// <summary>Seconds between the drops in the caves.</summary>
        public const float MinDropInterval = 6f;
        public const float MaxDropInterval = 20f;

        /// <param name="Files">Names in Content/Audio. One of them is picked each time.</param>
        /// <param name="Volume">How loud it is right next to the player, from 0 to 1. Evens out how loud the files are.</param>
        /// <param name="PitchVariation">How much higher or lower it can be each time, in octaves, so that it doesn't get repetitive.</param>
        private record Definition(string[] Files, float Volume, float PitchVariation);

        private static readonly Dictionary<Sound, Definition> Definitions = new Dictionary<Sound, Definition>
        {
            [Sound.SlimeJump] = new Definition(new[] { "slime_jump" }, 0.5f, 0.15f),
            [Sound.ZombieGrowl] = new Definition(new[] { "zombie_growl_1", "zombie_growl_2", "zombie_growl_3", "zombie_growl_4" }, 1f, 0.08f),
            [Sound.ZombieHurt] = new Definition(new[] { "zombie_hurt_1", "zombie_hurt_2", "zombie_hurt_3" }, 0.5f, 0.08f),
            [Sound.BatHurt] = new Definition(new[] { "rat_hurt_1", "rat_hurt_2", "rat_hurt_3" }, 0.7f, 0.08f),
            [Sound.BatDeath] = new Definition(new[] { "rat_die" }, 0.4f, 0.08f),
            [Sound.CaveDrop] = new Definition(new[] { "cave_drop_1", "cave_drop_2", "cave_drop_3", "cave_drop_4", "cave_drop_5", "cave_drop_6" }, 0.6f, 0.05f),
            [Sound.ItemPickup] = new Definition(new[] { "drop_loot" }, 0.2f, 0.08f),
            [Sound.PlayerHurt] = new Definition(new[] { "take_damage" }, 0.2f, 0.08f),
            [Sound.HumanoidFall] = new Definition(new[] { "fall_damage" }, 0.5f, 0.08f),
            [Sound.DigDirt] = new Definition(new[] { "dig_dirt_1", "dig_dirt_2", "dig_dirt_3", "dig_dirt_4", "dig_dirt_5", "dig_dirt_6", "dig_dirt_7", "dig_dirt_8" }, 1f, 0.12f),
            [Sound.MineRock] = new Definition(new[] { "rock_mine_1", "rock_mine_2", "rock_mine_3", "rock_mine_4" }, 0.2f, 0.12f),
            [Sound.SwordSwing] = new Definition(new[] { "sword_swing" }, 0.3f, 0.12f),
            [Sound.AgeReached] = new Definition(new[] { "age_reached" }, 0.5f, 0f),
            [Sound.Drink] = new Definition(new[] { "consume" }, 1f, 0.08f),
            [Sound.LevelUp] = new Definition(new[] { "level_up" }, 0.5f, 0f),
            [Sound.Explosion] = new Definition(new[] { "explosion" }, 0.8f, 0.12f),
            [Sound.MenuClick] = new Definition(new[] { "button_click" }, 0.6f, 0.05f),
            [Sound.BowShot] = new Definition(new[] { "bow_usage" }, 0.8f, 0.08f),
            [Sound.ArrowHit] = new Definition(new[] { "arrow_hit_1", "arrow_hit_2", "arrow_hit_3", "arrow_hit_4" }, 0.2f, 0.08f),
            [Sound.ArcaneCast] = new Definition(new[] { "arcane_cast" }, 0.25f, 0.1f),
            [Sound.ArcaneHit] = new Definition(new[] { "arcane_hit" }, 0.3f, 0.1f),
            [Sound.FireCast] = new Definition(new[] { "fire_cast" }, 0.4f, 0.1f),
            [Sound.FireHit] = new Definition(new[] { "fire_hit" }, 0.4f, 0.1f),
            [Sound.IceCast] = new Definition(new[] { "ice_cast" }, 0.25f, 0.1f),
            [Sound.IceHit] = new Definition(new[] { "ice_hit" }, 0.3f, 0.1f),
            // Quiet, because each skeleton adds its own
            [Sound.BonesWalk] = new Definition(new[] { "bones_walking" }, 0.2f, 0.15f),
            [Sound.BonesHurt] = new Definition(new[] { "bones_hit" }, 0.55f, 0.12f),
            [Sound.BonesDeath] = new Definition(new[] { "bones_die" }, 0.35f, 0.08f),
            // Quiet too, because it never stops while a hornet is around
            [Sound.BeeFly] = new Definition(new[] { "bee_fly" }, 0.3f, 0.1f),
            [Sound.ChestOpen] = new Definition(new[] { "latch_open" }, 0.4f, 0.05f),
            [Sound.ChestClose] = new Definition(new[] { "latch_close" }, 0.4f, 0.05f),
            [Sound.IceBreak] = new Definition(new[] { "ice_block_crack_1", "ice_block_crack_2", "ice_block_crack_3", "ice_block_crack_4" }, 0.35f, 0.12f)
        };

        /// <summary>Seconds the background of a place takes to fade in or out.</summary>
        public const float BackgroundFadeTime = 4f;

        /// <summary>Seconds the background takes to change between day and night. Slow, like the light.</summary>
        public const float DayNightFadeTime = 20f;

        /// <summary>The background is decoded this much at a time, and this many times ahead, so that it goes on through slow frames.</summary>
        private static readonly TimeSpan StreamBufferTime = TimeSpan.FromMilliseconds(100);
        private const int StreamBuffers = 8;

        /// <param name="Day">Name in Content/Audio of what is heard while the sun is up. It repeats without a gap.</param>
        /// <param name="Night">The same for the night, or null where day and night sound the same.</param>
        /// <param name="Volume">How loud they are, from 0 to 1.</param>
        private record Background(string Day, string Night, float Volume);

        /// <summary>
        /// What is heard all the time in each place. They are long, so they are .ogg files
        /// that Content.mgcb only copies, and are decoded little by little while they play.
        /// </summary>
        private static readonly Dictionary<Ambience, Background> Backgrounds = new Dictionary<Ambience, Background>
        {
            [Ambience.Forest] = new Background("forest_day", "forest_night", 0.5f),
            [Ambience.Desert] = new Background("desert_bg", null, 0.4f),
            [Ambience.Tundra] = new Background("tundra_bg", null, 1f),
            [Ambience.Caves] = new Background("cave_bg", null, 0.35f),
            [Ambience.Rain] = new Background("rain_bg", null, 1f),
            // A lot louder than the other files
            [Ambience.Void] = new Background("void_bg", null, 0.2f),
            [Ambience.Geode] = new Background("geode_bg", null, 0.15f)
        };

        private readonly Random random;
        private readonly Dictionary<Ambience, (SoundEffectInstance Day, SoundEffectInstance Night)> streams = new Dictionary<Ambience, (SoundEffectInstance Day, SoundEffectInstance Night)>();
        /// <summary>How far each place has faded in, from 0 to 1.</summary>
        private readonly Dictionary<Ambience, float> placeLevels = new Dictionary<Ambience, float>();
        /// <summary>From 0, when only the sounds of the day are heard, to 1, when only those of the night are.</summary>
        private float nightLevel;
        private float ambienceVolume = 1f;
        private readonly Dictionary<Sound, SoundEffect[]> effects = new Dictionary<Sound, SoundEffect[]>();
        private readonly Dictionary<Sound, int> lastPlayed = new Dictionary<Sound, int>();
        private float dropTimer;

        /// <param name="content">Where the sounds are loaded from, or null to run without audio.</param>
        public SoundManager(ContentManager content, Random random = null)
        {
            this.random = random ?? new Random();
            dropTimer = NextDropInterval();
            if (content == null) return;

            try
            {
                foreach (var (sound, definition) in Definitions)
                {
                    effects[sound] = Array.ConvertAll(definition.Files, file => content.Load<SoundEffect>($"Audio/{file}"));
                }
                foreach (var (place, background) in Backgrounds)
                {
                    SoundEffectInstance Create(string file) => file == null ? null : CreateStream($"{content.RootDirectory}/Audio/{file}.ogg");
                    streams[place] = (Create(background.Day), Create(background.Night));
                }
            }
            catch (NoAudioHardwareException)
            {
                // Without speakers or headphones the game stays silent
                effects.Clear();
                streams.Clear();
            }
        }

        /// <summary>Volume of the backgrounds and the drops in the caves, from 0 to 1. The other sounds don't change.</summary>
        public float AmbienceVolume
        {
            get => ambienceVolume;
            set
            {
                ambienceVolume = MathHelper.Clamp(value, 0f, 1f);
                // Also while the game is paused, when the backgrounds are not updated
                ApplyBackgroundVolumes();
            }
        }

        /// <summary>Prepares an .ogg file to be played without end, reading it as it is needed.</summary>
        private static SoundEffectInstance CreateStream(string path)
        {
            var ogg = new OggLoop(TitleContainer.OpenStream(path));
            var channels = ogg.Channels == 1 ? AudioChannels.Mono : AudioChannels.Stereo;
            var instance = new DynamicSoundEffectInstance(ogg.SampleRate, channels);
            var buffer = new byte[instance.GetSampleSizeInBytes(StreamBufferTime)];
            // Raised on the main thread, between updates
            instance.BufferNeeded += (sender, args) =>
            {
                while (instance.PendingBufferCount < StreamBuffers)
                {
                    ogg.Read(buffer);
                    instance.SubmitBuffer(buffer);
                }
            };
            return instance;
        }

        /// <summary>What is heard with each blow to a block, or null for those that have no sound yet.</summary>
        public static Sound? GetHitSound(int tileId) => (TileType)tileId switch
        {
            TileType.Dirt or TileType.DirtWithGrass or TileType.Clay or TileType.Mud or TileType.FungalGrass or TileType.DarkForestGrass
                or TileType.VoidDirt or TileType.VoidGrass or TileType.Ash or TileType.AshGrass => Sound.DigDirt,
            TileType.Stone or TileType.Granite or TileType.Basalt or TileType.BasaltBrick or TileType.DungeonBrick or TileType.VoidStone or TileType.VoidGranite or TileType.Sandstone or TileType.Stalactite or TileType.Stalagmite
                or TileType.IronOre or TileType.CopperOre or TileType.TinOre or TileType.VoidOre
                or TileType.RubyOre or TileType.EmeraldOre or TileType.SapphireOre
                or TileType.Quartz or TileType.Amethyst or TileType.Citrine
                or TileType.CrystalTrunk or TileType.QuartzCrystal or TileType.AmethystCrystal or TileType.CitrineCrystal or TileType.CrystalSapling
                or TileType.StoneBrick or TileType.SandstoneBrick or TileType.ClayBrick or TileType.MudBrick or TileType.RoofTiles or TileType.SlateTiles or TileType.Plaster
                or TileType.MossyRocks or TileType.Rubble or TileType.GraniteRubble or TileType.SandstoneRocks or TileType.IceRocks
                or TileType.Crystals or TileType.FungalRocks or TileType.PressurePlate or TileType.DartTrap or TileType.PiercingDartTrap or TileType.BoulderTrap or TileType.ExplosiveTrap
                // Moss is a thin cover on stone
                or TileType.RedMoss or TileType.GreenMoss or TileType.PurpleMoss or TileType.TealMoss or TileType.BlueMoss or TileType.LavaMoss => Sound.MineRock,
            _ => null
        };

        /// <summary>What is heard when a block breaks, besides its <see cref="GetHitSound"/>, or null for those that have no sound for it.</summary>
        public static Sound? GetBreakSound(int tileId) => (TileType)tileId == TileType.Ice ? Sound.IceBreak : null;

        /// <summary>What is heard with each swing of an item, or null for those that are silent. All the swords sound the same.</summary>
        public static Sound? GetSwingSound(Item item) => item.ToolAction == ToolAction.MeleeWeapon ? Sound.SwordSwing : null;

        /// <summary>What is heard with each shot of a weapon, or null for those that are silent. Everything that shoots arrows sounds like a bow, also the one that makes its own, and each tome like its spell. That of the angler is a spell of the arcane one.</summary>
        public static Sound? GetShotSound(Item weapon) => (Items)weapon.Id switch
        {
            Items.ArcaneTome or Items.AnglerTome => Sound.ArcaneCast,
            Items.FireTome => Sound.FireCast,
            Items.IceTome => Sound.IceCast,
            Items.IceBow => Sound.BowShot,
            _ => weapon.RequiredAmmoType == AmmoType.Arrow ? Sound.BowShot : null
        };

        /// <summary>What is heard when a projectile hits a block or someone, or null for those that are silent.</summary>
        /// <param name="ammo">What flew. For a spell, its tome, and for a weapon that needs no ammunition, the weapon.</param>
        public static Sound? GetImpactSound(Item ammo) => (Items)ammo.Id switch
        {
            Items.ArcaneTome or Items.AnglerTome => Sound.ArcaneHit,
            Items.FireTome => Sound.FireHit,
            Items.IceTome or Items.IceBow => Sound.IceHit,
            _ => ammo.AmmoType == AmmoType.Arrow ? Sound.ArrowHit : null
        };

        /// <summary>Plays a sound made at a place in the world, in world pixels, as heard by the player.</summary>
        public void PlayAt(Sound sound, Vector2 source, Vector2 listener)
        {
            var (volume, pan) = GetVolumeAndPan(source, listener);
            Play(sound, volume, pan);
        }

        /// <param name="volume">From 0 to 1, on top of the volume of the sound itself.</param>
        /// <param name="pan">From -1, only on the left, to 1, only on the right.</param>
        public void Play(Sound sound, float volume = 1f, float pan = 0f)
        {
            if (volume <= 0f || !effects.TryGetValue(sound, out var variants)) return;

            var definition = Definitions[sound];
            float pitch = ((float)random.NextDouble() * 2f - 1f) * definition.PitchVariation;
            // Does nothing when too many sounds are already playing
            variants[PickVariant(sound)].Play(definition.Volume * volume, pitch, pan);
        }

        /// <summary>Seconds the sound of a mob that walks takes to fade in or out. Short, but enough to not click.</summary>
        public const float WalkFadeTime = 0.15f;

        /// <summary>The sound of a mob that walks.</summary>
        private class WalkLoop
        {
            /// <summary>Null without audio.</summary>
            public SoundEffectInstance Instance;
            /// <summary>How far it has faded in, from 0 to 1.</summary>
            public float Level;
        }

        private readonly Dictionary<Mob, WalkLoop> walks = new Dictionary<Mob, WalkLoop>();

        /// <summary>
        /// Lets each mob with a <see cref="Mob.WalkSound"/> be heard while it walks or flies, from where it is. The sound goes on over and over,
        /// and waits while the mob stands, roosts, or is in the air without wings. Call it once per frame.
        /// </summary>
        /// <param name="listener">Where the player is, in world pixels.</param>
        public void UpdateWalks(GameTime gameTime, IReadOnlyList<Mob> mobs, Vector2 listener)
        {
            float step = (float)gameTime.ElapsedGameTime.TotalSeconds / WalkFadeTime;
            foreach (var mob in mobs)
            {
                if (mob.WalkSound is Sound sound && mob.IsWalking && !walks.ContainsKey(mob)) walks.Add(mob, new WalkLoop { Instance = CreateLoop(sound) });
            }

            var gone = new List<Mob>();
            foreach (var (mob, walk) in walks)
            {
                bool isHere = false;
                foreach (var other in mobs) isHere |= other == mob;

                walk.Level = MoveTowards(walk.Level, isHere && mob.IsWalking ? 1f : 0f, step);
                if (!isHere && walk.Level <= 0f) gone.Add(mob);
                if (walk.Instance == null) continue;

                var (volume, pan) = GetVolumeAndPan(mob.GetRectangle().Center.ToVector2(), listener);
                volume *= walk.Level * Definitions[mob.WalkSound.Value].Volume;
                if (volume > 0f)
                {
                    walk.Instance.Volume = volume;
                    walk.Instance.Pan = pan;
                    if (walk.Instance.State == SoundState.Stopped) walk.Instance.Play();
                    else if (walk.Instance.State == SoundState.Paused) walk.Instance.Resume();
                }
                else if (walk.Instance.State == SoundState.Playing) walk.Instance.Pause();
            }
            foreach (var mob in gone)
            {
                walks[mob].Instance?.Dispose();
                walks.Remove(mob);
            }
        }

        /// <summary>How loud a mob walks, from 0 to 1, before the distance and the volume of the sound.</summary>
        public float GetWalkLevel(Mob mob) => walks.TryGetValue(mob, out var walk) ? walk.Level : 0f;

        /// <summary>Silences the mobs that walk while the game is paused. They go on with the next <see cref="UpdateWalks"/>.</summary>
        public void PauseWalks()
        {
            foreach (var walk in walks.Values)
            {
                if (walk.Instance?.State == SoundState.Playing) walk.Instance.Pause();
            }
        }

        /// <summary>Forgets the mobs that walk, when leaving the world.</summary>
        public void StopWalks()
        {
            foreach (var walk in walks.Values) walk.Instance?.Dispose();
            walks.Clear();
        }

        /// <returns>Null without audio.</returns>
        private SoundEffectInstance CreateLoop(Sound sound)
        {
            if (!effects.TryGetValue(sound, out var variants)) return null;

            var instance = variants[PickVariant(sound)].CreateInstance();
            instance.IsLooped = true;
            // So that several of them don't sound like one
            instance.Pitch = ((float)random.NextDouble() * 2f - 1f) * Definitions[sound].PitchVariation;
            return instance;
        }

        /// <summary>Plays a drop now and then while the player is in the caves, from anywhere around.</summary>
        /// <returns>Whether a drop fell.</returns>
        public bool UpdateCaveDrops(GameTime gameTime, Layer layer)
        {
            if (!IsCave(layer)) return false;

            dropTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (dropTimer > 0f) return false;

            dropTimer = NextDropInterval();
            float volume = 0.4f + 0.6f * (float)random.NextDouble();
            float pan = ((float)random.NextDouble() * 2f - 1f) * MaxPan;
            Play(Sound.CaveDrop, volume * AmbienceVolume, pan);
            return true;
        }

        private static bool IsCave(Layer layer) => layer == Layer.Caverns || layer == Layer.Underground;

        /// <summary>The place whose background is heard, or null where there is silence.</summary>
        /// <param name="biome">The biome around the player, also in the caves. The void sounds the same at any depth, the geodes have their own background, the fungal biome sounds like the other caves, and the dark forest like the forest.</param>
        /// <param name="isRaining">Whether it rains outside. The animals are quiet meanwhile.</param>
        public static Ambience? GetAmbience(Layer layer, Biome? biome, bool isRaining = false)
        {
            if (biome == Biome.Void) return Ambience.Void;
            if (biome == Biome.Geode) return Ambience.Geode;
            if (IsCave(layer)) return Ambience.Caves;
            if (isRaining && layer is (Layer.Surface or Layer.Sky)) return Ambience.Rain;
            return biome switch
            {
                Biome.Forest or Biome.DarkForest => Ambience.Forest,
                Biome.Desert => Ambience.Desert,
                Biome.TundraForest => Ambience.Tundra,
                _ => null
            };
        }

        /// <summary>Silences the backgrounds at once, when leaving the world. They fade in again in the next one.</summary>
        public void StopBackground()
        {
            placeLevels.Clear();
            ApplyBackgroundVolumes();
        }

        /// <summary>
        /// Fades in the background of the place the player is in, and fades out the others. At sunrise and sunset, blends
        /// between the sounds of the day and those of the night.
        /// </summary>
        /// <param name="current">The place, from <see cref="GetAmbience"/>.</param>
        public void UpdateBackground(GameTime gameTime, Ambience? current, bool isNight)
        {
            float seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;

            bool isSilent = true;
            foreach (float level in placeLevels.Values) isSilent &= level == 0f;
            // Nothing to blend when nothing is heard, like after loading
            nightLevel = MoveTowards(nightLevel, isNight ? 1f : 0f, isSilent ? 1f : seconds / DayNightFadeTime);

            foreach (var place in Backgrounds.Keys)
            {
                placeLevels[place] = MoveTowards(placeLevels.GetValueOrDefault(place), place == current ? 1f : 0f, seconds / BackgroundFadeTime);
            }
            ApplyBackgroundVolumes();
        }

        /// <summary>How loud the two backgrounds of a place are, from 0 to 1, before the volumes are applied.</summary>
        public (float Day, float Night) GetBackgroundLevels(Ambience place)
        {
            float level = placeLevels.GetValueOrDefault(place);
            if (Backgrounds[place].Night == null) return (level, 0f);

            // Exactly 0 at the ends, so that the one that is not heard stops
            float day = nightLevel >= 1f ? 0f : MathF.Cos(nightLevel * MathHelper.PiOver2);
            float night = nightLevel <= 0f ? 0f : MathF.Sin(nightLevel * MathHelper.PiOver2);
            return (level * day, level * night);
        }

        private void ApplyBackgroundVolumes()
        {
            foreach (var (place, stream) in streams)
            {
                var (day, night) = GetBackgroundLevels(place);
                float volume = Backgrounds[place].Volume * AmbienceVolume;
                SetStreamVolume(stream.Day, day * volume);
                if (stream.Night != null) SetStreamVolume(stream.Night, night * volume);
            }
        }

        /// <summary>Plays the stream, or stops it when it can't be heard, so that it is not decoded for nothing.</summary>
        private static void SetStreamVolume(SoundEffectInstance stream, float volume)
        {
            bool isPlaying = stream.State == SoundState.Playing;
            if (volume <= 0f)
            {
                if (isPlaying) stream.Stop();
                return;
            }
            if (stream.Volume != volume) stream.Volume = volume;
            if (!isPlaying) stream.Play();
        }

        private static float MoveTowards(float value, float target, float step)
        {
            return value < target ? Math.Min(target, value + step) : Math.Max(target, value - step);
        }

        /// <summary>How loud a sound is, from 0 to 1, and from which side it comes, from -1 (left) to 1 (right).</summary>
        public static (float Volume, float Pan) GetVolumeAndPan(Vector2 source, Vector2 listener)
        {
            Vector2 offset = source - listener;
            float volume = Math.Max(0f, 1f - offset.Length() / HearingDistance);
            float pan = MathHelper.Clamp(offset.X / HearingDistance, -1f, 1f) * MaxPan;
            return (volume, pan);
        }

        /// <summary>Picks one of the files of a sound, never the same one twice in a row unless it is the only one.</summary>
        public int PickVariant(Sound sound)
        {
            int count = Definitions[sound].Files.Length;
            int variant = lastPlayed.TryGetValue(sound, out int last) && count > 1
                ? (last + random.Next(1, count)) % count
                : random.Next(count);
            lastPlayed[sound] = variant;
            return variant;
        }

        private float NextDropInterval() => MathHelper.Lerp(MinDropInterval, MaxDropInterval, (float)random.NextDouble());
    }
}
