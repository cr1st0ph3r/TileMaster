using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using TileMaster.Entity.Enums;

namespace TileMaster.Model
{
    public class ReferenceMob
    {
        public int Id { get; set; }
        public string Name { get; set; }
        /// <summary>What the almanac says about it, or null for nothing. See <see cref="MobAlmanac"/>.</summary>
        public string Description { get; set; }
        public string Movement { get; set; }
        /// <summary>Whether it flies, and so needs no ground to appear on.</summary>
        [JsonIgnore]
        public bool Flies => Movement is "Fly" or "Broom";
        /// <summary>Whether some can appear hanging from a ceiling, see <see cref="MobSpawnRule.RoostChance"/>.</summary>
        [JsonIgnore]
        public bool CanRoost => Flies || HangsOnThread;
        /// <summary>Whether it hangs on a thread, also from leaves, and drops on the player. Needs the sprite Hang.png. See <see cref="Entity.MobMovement.Ambush"/>.</summary>
        [JsonIgnore]
        public bool HangsOnThread => Movement == "Ambush";
        public int MoveSpeed { get; set; }
        /// <summary>Upward speed of its jumps, in pixels per second. 0 means the default of <see cref="Entity.Entity.JumpVelocity"/>.</summary>
        public int JumpVelocity { get; set; }
        /// <summary>Seconds from the start of a hop to the next, for mobs that hop. It never hops again before landing.</summary>
        public float HopInterval { get; set; } = 0.8f;
        /// <summary>Frames shown while it rests.</summary>
        public int IdleFrames { get; set; } = 1;
        /// <summary>Frames shown while it moves. Mobs that hop show them once per hop, while they are in the air.</summary>
        public int WalkFrames { get; set; }
        /// <summary>Seconds each walk frame is shown.</summary>
        public float WalkFrameSpeed { get; set; } = 0.2f;
        public int DamageFrames { get; set; }
        public int Health { get; set; }
        public int AttackPower { get; set; }
        /// <summary>For companions: each of their hits does from <see cref="AttackPower"/> to this. 0 for everything else, whose hits are all the same.</summary>
        public int MaxAttackPower { get; set; }
        public int Defense { get; set; }
        /// <summary>What each of its blows takes from the hardness of a closed door, on the difficulties where doors can be broken. 0 if it leaves them alone.</summary>
        public int DoorDamage { get; set; }
        /// <summary>Whether tiles that hurt when touched, like cactus, do nothing to it. Lava still burns it.</summary>
        public bool ImmuneToContactDamage { get; set; }
        /// <summary>Whether lava does nothing to it, and it can't be set on fire. Slimes also hop across it like they do on water.</summary>
        public bool ImmuneToLava { get; set; }
        public MobType MobType { get; set; }
        /// <summary>What kind of mob it is, for the items that do more damage to some. Null if it is of none.</summary>
        public MobFamily? Family { get; set; }
        /// <summary>Size of the collision area, for sprites with empty space around the body. 0 means the size of the sprite.</summary>
        public int HitboxWidth { get; set; }
        public int HitboxHeight { get; set; }
        /// <summary>Whether it leaves when the sun rises, if it is on the surface layer.</summary>
        public bool RetreatsAtDawn { get; set; }
        /// <summary>Whether it leaves when the day ends or clouds cover the sun, if it is on the surface layer. The opposite of <see cref="RetreatsAtDawn"/>.</summary>
        public bool RetreatsAtDusk { get; set; }
        /// <summary>Health it recovers each second while nothing hurts it, see <see cref="Entity.Mob.RegenerationDelay"/>. 0 for none.</summary>
        public float Regeneration { get; set; }
        /// <summary>Played each time it jumps, or null for none.</summary>
        public Sound? JumpSound { get; set; }
        /// <summary>Played now and then while it is alive, or null for none.</summary>
        public Sound? IdleSound { get; set; }
        /// <summary>Heard all the time while it walks or flies, see <see cref="Manager.SoundManager.UpdateWalks"/>, or null for none.</summary>
        public Sound? WalkSound { get; set; }
        /// <summary>Played each time it is hurt, also by the last hit unless it has a <see cref="DeathSound"/>, or null for none.</summary>
        public Sound? HurtSound { get; set; }
        /// <summary>Played by the last hit instead of <see cref="HurtSound"/>, or null to play that one.</summary>
        public Sound? DeathSound { get; set; }
        /// <summary>Played when it lands from a fall, see <see cref="Entity.Entity.MinFallHeight"/>, or null for none.</summary>
        public Sound? FallSound { get; set; }
        /// <summary>What it does to the player with each hit besides the damage, or null for nothing.</summary>
        public HitDebuff HitDebuff { get; set; }
        /// <summary>What it throws at the player from a distance, or null when it only hits on contact.</summary>
        public MobThrow Throw { get; set; }
        /// <summary>What else it throws, each like <see cref="Throw"/>. It picks one of all of them by chance each time.</summary>
        public List<MobThrow> OtherThrows { get; set; } = new List<MobThrow>();
        /// <summary><see cref="Throw"/> and <see cref="OtherThrows"/>.</summary>
        [JsonIgnore]
        public IEnumerable<MobThrow> AllThrows => Throw == null ? OtherThrows : OtherThrows.Prepend(Throw);
        /// <summary>How it hits with a weapon, or null when it has none. Needs the sprites Raise.png and Swing.png.</summary>
        public MobSwing Swing { get; set; }
        /// <summary>How it runs at the player, or null when it only walks. Needs the sprites Brace.png, Charge.png, with as many frames as Walk.png, and Stunned.png.</summary>
        public MobCharge Charge { get; set; }
        /// <summary>What changes when it has little health left, or null for nothing. Needs the sprite Eyes.png, see <see cref="Entity.Mob.Load"/>.</summary>
        public MobRage Rage { get; set; }
        /// <summary>Multiplies how far attacks push it. 0 to never move.</summary>
        public float KnockbackFactor { get; set; } = 1f;
        /// <summary>Whether it is a boss: no other mob appears on its own while it is alive, and it never leaves the player alone. See <see cref="Manager.MobManager.IsBossAlive"/>.</summary>
        public bool IsBoss { get; set; }
        /// <summary>The mobs it calls to help it, or null when it fights alone.</summary>
        public MobSummon Summon { get; set; }
        /// <summary>When it appears on its own, or null when it never does. Needs the hitbox size.</summary>
        public MobSpawnRule Spawn { get; set; }
        /// <summary>What some of them carry, or null when they never carry anything.</summary>
        public MobHeldItem HeldItem { get; set; }
        /// <summary>
        /// Name in Items.json of what all of them wear, or null for nothing. If it is a light source it lights the way. It is part of
        /// their sprite, and they only leave it if it is also in <see cref="Drops"/>.
        /// </summary>
        public string WornItem { get; set; }
        /// <summary>Id of <see cref="WornItem"/>, found by <see cref="Data.DataLoader.ParseMobs"/>.</summary>
        [JsonIgnore]
        public int WornItemId { get; set; }
        /// <summary>For critters: the name in Items.json of what a bug net turns it into, or null if it can't be caught.</summary>
        public string CaughtItem { get; set; }
        /// <summary>Id of <see cref="CaughtItem"/>, found by <see cref="Data.DataLoader.ParseMobs"/>.</summary>
        [JsonIgnore]
        public int CaughtItemId { get; set; }
        /// <summary>What it can leave when it is defeated, besides the item it carries.</summary>
        public List<MobDrop> Drops { get; set; } = new List<MobDrop>();
    }
}
