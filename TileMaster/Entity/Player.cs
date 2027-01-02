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
using TileMaster.Map;
using TileMaster.Model;

namespace TileMaster.Entity
{
    public class Player : Entity
    {
        public Layer Layer { get; set; } = Layer.Surface;
        public bool InterruptInput { get; set; }
        public float UseCooldown { get; set; }

        private Dictionary<string, Animation> _animations;

        // Remembered so the player keeps facing the same way after stopping
        private bool _facingLeft;

        // Vertical speed (px/s) needed to show the jump/fall pose. Slopes also add small vertical speeds, so keep it above those.
        private const float AirPoseSpeed = 100f;

        protected override bool IsFacingLeft => _facingLeft;

        // Shoulder in the sprite frame, when facing right
        private static readonly Vector2 Shoulder = new Vector2(12f, 21f);
        private readonly ToolSwing _swing = new ToolSwing();
        private readonly VoidLook _voidLook = new VoidLook();
        private Texture2D _armTexture;

        /// <summary>Seconds after a hit in which nothing else can hurt the player, so touching a mob doesn't drain all the health at once.</summary>
        public const float HurtImmunityDuration = 0.7f;
        private const float BlinkInterval = 0.1f;
        private float _immunityTimer;

        public bool IsImmune => _immunityTimer > 0;

        /// <summary>Seconds without being hit before health starts to come back.</summary>
        public const float RegenerationDelay = 5f;
        /// <summary>Health recovered each second, without <see cref="Bonuses.Regeneration"/>.</summary>
        public const float RegenerationRate = 2f;
        private float _regenerationDelayTimer;
        // Health is a whole number: the fraction recovered so far waits here
        private float _recoveredHealth;

        // The character is narrower than its 32x48 sprite frame. The hitbox spans the feet of the idle pose (pixels 7-24)
        // and is centered in the frame, so it also fits when the sprite is flipped. Position is the hitbox's top-left corner.
        private const int SpriteFrameWidth = 32;
        private const int PlayerHitboxWidth = 18;
        protected override int HitboxWidth => PlayerHitboxWidth;

        // Shorter than three tiles, or the player could only enter a tunnel of that height from the air when aligned
        // with it to the pixel. The feet stay at the bottom of the frame, so only the hair goes over the ceiling.
        private const int SpriteFrameHeight = 48;
        private const int PlayerHitboxHeight = 42;
        protected override int HitboxHeight => PlayerHitboxHeight;

        // Where the hitbox starts inside the sprite frame
        private static readonly Vector2 SpriteOffset = new Vector2((SpriteFrameWidth - PlayerHitboxWidth) / 2f, SpriteFrameHeight - PlayerHitboxHeight);

        /// <summary>How many slots the inventory has, besides those of the action bar.</summary>
        public const int InventorySlots = 40;
        public const int ActionBarSlots = 10;
        /// <summary>Stands for the stack at the cursor, <see cref="CursorItem"/>, where a slot of the action bar is expected.</summary>
        public const int CursorSlot = -1;
        public Dictionary<int, InventoryItem> Inventory { get; set; } = new Dictionary<int, InventoryItem>(InventorySlots);
        public Dictionary<int, InventoryItem> ActionBar { get; set; } = new Dictionary<int, InventoryItem>(ActionBarSlots);
        /// <summary>The stack the cursor carries between slots, or null. It is used instead of the selected item, see <see cref="GetSlotInUse"/>.</summary>
        public InventoryItem CursorItem { get; set; }
        public event Action<int, bool> OnInventoryChanged;

        /// <summary>The slots for what the player wears, and what fits in each.</summary>
        public static readonly IReadOnlyList<EquipmentType> EquipmentSlots = new[]
        {
            EquipmentType.Head, EquipmentType.Chest, EquipmentType.Legs, EquipmentType.Feet, EquipmentType.Hands,
            EquipmentType.Accessory, EquipmentType.Accessory, EquipmentType.Accessory
        };

        /// <summary>How many of the slots are for armor. The others are for accessories.</summary>
        public static readonly int ArmorSlots = EquipmentSlots.Count(slot => slot != EquipmentType.Accessory);

        /// <summary>What the player wears, by the index of its slot in <see cref="EquipmentSlots"/>. It doesn't change how the player looks.</summary>
        public Dictionary<int, InventoryItem> Equipment { get; set; } = new Dictionary<int, InventoryItem>(EquipmentSlots.Count);

        /// <summary>The sets the player wears all the items of. Each one gives its bonus.</summary>
        public IEnumerable<ItemSet> CompleteSets => Global.ItemSets.Where(set => set.IsComplete(WornItems));

        /// <summary>How many of the <see cref="ArmorSlots"/> have something in them.</summary>
        public int WornArmorPieces => WornItems.Count(item => item.EquipmentType != EquipmentType.Accessory);

        /// <summary>What the player wears and carries, once for each stack. Without the one at the cursor.</summary>
        public IEnumerable<Item> OwnedItems => ActionBar.Values.Concat(Inventory.Values).Concat(Equipment.Values)
            .Where(stack => stack?.Item != null).Select(stack => stack.Item);

        /// <summary>Whether the player sees the wires and can choose their color. Also while the pliers are at the cursor.</summary>
        public bool HasPliers => CursorItem?.Item?.ToolAction == ToolAction.LayWire || OwnedItems.Any(item => item.ToolAction == ToolAction.LayWire);

        /// <summary>What the player has done in this world, with the achievements.</summary>
        public PlayerRecords Records { get; set; } = new PlayerRecords();

        /// <summary>How many companions every player can have at once, see <see cref="MaxCompanions"/>.</summary>
        public const int BaseCompanions = 1;

        /// <summary>How many companions the player can have at once. What should raise it goes here.</summary>
        public int MaxCompanions => BaseCompanions;

        private readonly List<Item> _companions = new List<Item>();

        /// <summary>The items whose <see cref="Item.Companion"/> is with the player, the first one called first. <see cref="Manager.CompanionManager"/> moves the companions themselves.</summary>
        public IReadOnlyList<Item> Companions => _companions;

        /// <summary>Calls the companion of an item, or sends it away if it is already there. Without room for another, the one that was called first leaves.</summary>
        /// <returns>Whether it is with the player now.</returns>
        public bool ToggleCompanion(Item item)
        {
            if (_companions.Remove(item)) return false;

            while (_companions.Count >= MaxCompanions) _companions.RemoveAt(0);
            _companions.Add(item);
            return true;
        }

        /// <summary>For loading a save.</summary>
        /// <param name="items">Null in saves made before there were companions.</param>
        public void RestoreCompanions(IEnumerable<Item> items)
        {
            _companions.Clear();
            if (items != null) _companions.AddRange(items.Where(item => item.Companion != null).Take(MaxCompanions));
        }

        /// <summary>What the item in the hand is enchanted with, or null. Set it together with <see cref="Entity.HeldItem"/>.</summary>
        public Enchantment? HeldEnchantment { get; set; }

        /// <summary>What an open enchanting table holds.</summary>
        public EnchantingTable Enchanting { get; } = new EnchantingTable();

        /// <summary>The enchantments of what the player wears.</summary>
        private IEnumerable<EnchantmentRules> WornEnchantments => Equipment.Values
            .Where(stack => stack?.Item != null && stack.Enchantment != null).Select(stack => EnchantmentRules.For(stack.Enchantment.Value));

        /// <summary>The skills that what the player wears gives a point of, once for each point. They are not in <see cref="Skills"/>.</summary>
        public IEnumerable<Skill> SkillBoosts => WornEnchantments.Where(rules => rules.Skill != null).Select(rules => rules.Skill.Value);

        /// <summary>The weapon in the hand, or null. What is worn does nothing there.</summary>
        private Item HeldWeapon => HeldItem is { IsWeapon: true, EquipmentType: null } ? HeldItem : null;

        /// <summary>What the player has whatever is in the hand: from each worn item and its enchantment, the complete sets, the skills and the status effects.</summary>
        private IEnumerable<Bonuses> LastingBonuses => WornItems.Concat<Bonuses>(WornEnchantments).Concat(CompleteSets).Concat(SkillBonuses).Concat(EffectRules);

        /// <summary>Everything that helps or hinders the player now, together. Also that of the weapon in the hand.</summary>
        public Bonuses ActiveBonuses => Bonuses.Combine(HeldWeapon == null ? LastingBonuses : LastingBonuses.Concat(GetWeaponBonuses(HeldWeapon, HeldEnchantment)));

        /// <summary>What counts for an attack with a weapon, which may not be in the hand anymore when it hits.</summary>
        /// <param name="ammo">What the weapon shoots, or null.</param>
        /// <param name="enchantment">That of the weapon, or null.</param>
        public Bonuses GetAttackBonuses(Item weapon, Item ammo = null, Enchantment? enchantment = null) =>
            Bonuses.Combine(LastingBonuses.Concat(GetWeaponBonuses(weapon, enchantment)).Concat(ammo == null ? Enumerable.Empty<Bonuses>() : new[] { ammo }));

        private static IEnumerable<Bonuses> GetWeaponBonuses(Item weapon, Enchantment? enchantment)
        {
            yield return weapon;
            if (enchantment != null) yield return EnchantmentRules.For(enchantment.Value);
        }

        /// <summary>What the hit of an attack does besides its damage: it can set the mob on fire, and gives mana if it defeated it.</summary>
        /// <param name="wasAlive">Whether the mob was alive before the hit. One that is already defeated gives nothing again.</param>
        /// <param name="bonuses">Those of the attack, see <see cref="GetAttackBonuses"/>.</param>
        public void FinishHit(Mob mob, bool wasAlive, Bonuses bonuses, Map.Map map, Random random)
        {
            if (!wasAlive) return;

            if (mob.Health > 0)
            {
                if (bonuses.BurnChance > 0f) new HitDebuff { Type = StatusEffect.Burning, Seconds = Bonuses.BurnSeconds, Chance = bonuses.BurnChance }.Apply(mob, map, random);
            }
            else if (mob.MobType != MobType.Critter)
            {
                Mana = Math.Max(Mana, Math.Min(MaxMana, Mana + bonuses.ManaPerKill));
            }
        }

        /// <summary>The defense of everything the player wears, with the bonus of the complete sets, and of the skills and the status effects. Rounded down after <see cref="Bonuses.DefenseFactor"/>.</summary>
        public override int Defense
        {
            get
            {
                var bonuses = ActiveBonuses;
                return (int)(bonuses.Defense * bonuses.DefenseFactor);
            }
        }

        /// <summary>The part of <see cref="Defense"/> that each item gives on its own with its enchantment, before <see cref="Bonuses.DefenseFactor"/>.</summary>
        public int ItemDefense => WornItems.Sum(item => item.Defense) + WornEnchantments.Sum(rules => rules.Defense)
            + (HeldWeapon == null ? 0 : GetWeaponBonuses(HeldWeapon, HeldEnchantment).Sum(bonuses => bonuses.Defense));

        /// <summary>The part of <see cref="Defense"/> from the bonus of the complete sets, before <see cref="Bonuses.DefenseFactor"/>.</summary>
        public int SetDefense => CompleteSets.Sum(set => set.Defense);

        /// <summary>The part of <see cref="Defense"/> from the skills, before <see cref="Bonuses.DefenseFactor"/>.</summary>
        public int SkillDefense => SkillBonuses.Sum(skill => skill.Defense);

        /// <summary>The part of <see cref="Defense"/> from the status effects, before <see cref="Bonuses.DefenseFactor"/>.</summary>
        public int EffectDefense => EffectRules.Sum(effect => effect.Defense);

        protected override bool IsImmuneToLava => ActiveBonuses.StopsLava;

        /// <summary>What makes the ores around the player glow, or null if nothing does.</summary>
        public OreGlow? GetOreGlow()
        {
            int radius = ActiveBonuses.OreGlowRadius;
            if (radius == 0) return null;

            var center = rectangle.Center;
            return new OreGlow(center.X / Global.TileSize, center.Y / Global.TileSize, radius);
        }

        protected override IEnumerable<Item> WornItems => Equipment.Values.Where(stack => stack?.Item != null).Select(stack => stack.Item);

        /// <summary>Raised each time the player loses health, but not by what they are immune to.</summary>
        public event Action Hurt;

        /// <summary>Health lost in a fall for each tile of its height. Shorter drops than <see cref="Entity.MinFallHeight"/> don't hurt.</summary>
        public const float FallDamagePerTile = 2f;

        /// <summary>Raised when the player lands from a fall.</summary>
        public event Action Fell;

        /// <summary>Raised when the player drinks a potion, but not when it is kept.</summary>
        public event Action Drank;

        /// <summary>Raised when the player jumps again in the air, see <see cref="Bonuses.AirJumps"/>.</summary>
        public event Action JumpedInAir;

        /// <summary>Raised at the start of each swing of a tool or a weapon, with the item.</summary>
        public event Action<Item> Swung
        {
            add => _swing.Started += value;
            remove => _swing.Started -= value;
        }

        /// <summary>Health at level 1.</summary>
        private const int BaseHealth = 100;

        /// <summary>That of the level, and what gives more of it.</summary>
        public override int MaxHealth => base.MaxHealth + ActiveBonuses.Health;

        /// <summary>From 1 to <see cref="LevelRules.MaxLevel"/>. Gives health, and mobs follow it.</summary>
        public int Level { get; private set; } = 1;

        /// <summary>What was gained since the last level. The next one takes <see cref="LevelRules.GetExperienceToNext"/>.</summary>
        public int Experience { get; private set; }

        /// <summary>Raised when the player gains experience, with how much.</summary>
        public event Action<int> ExperienceGained;

        /// <summary>Raised when the player reaches a higher level, once even if it is several levels higher.</summary>
        public event Action LevelReached;

        /// <summary>Gives experience to the player, and the levels it is enough for. Nothing at the last level.</summary>
        public void AddExperience(int amount)
        {
            if (amount <= 0 || Level >= LevelRules.MaxLevel) return;

            int level = Level;
            int experience = Experience + amount;
            while (level < LevelRules.MaxLevel && experience >= LevelRules.GetExperienceToNext(level))
            {
                experience -= LevelRules.GetExperienceToNext(level);
                level++;
            }

            bool isHigher = level > Level;
            int healthGained = (level - Level) * LevelRules.PlayerHealthPerLevel;
            SetLevel(level, experience);
            // A dead player stays dead until they appear again
            if (Health > 0) Health += healthGained;

            ExperienceGained?.Invoke(amount);
            if (isHigher) LevelReached?.Invoke();
        }

        /// <summary>Takes the experience towards the next level, as the punishment for dying. The level stays, and so do the secondary skills.</summary>
        /// <returns>How much was lost.</returns>
        public int LoseExperience()
        {
            int lost = Experience;
            Experience = 0;
            return lost;
        }

        private readonly Dictionary<Skill, int> _skills = new Dictionary<Skill, int>();

        /// <summary>The points spent on each skill. Those without any are left out.</summary>
        public IReadOnlyDictionary<Skill, int> Skills => _skills;

        /// <summary>The bonuses of the skills, once for each point, also those of <see cref="SkillBoosts"/>.</summary>
        private IEnumerable<SkillRules> SkillBonuses => _skills.SelectMany(skill => Enumerable.Repeat(SkillRules.For(skill.Key), skill.Value))
            .Concat(SkillBoosts.Select(SkillRules.For));

        /// <summary>Whether points can already be spent on the main skills.</summary>
        public bool HasSkillTrees => Level >= SkillRules.UnlockLevel;

        /// <summary>Whether there is anything to see in the trees of skills: the main ones, or a secondary one that was practised.</summary>
        public bool CanOpenSkills => HasSkillTrees || _practice.Count > 0;

        /// <summary>The points of the level of the player that are left to spend, on the main skills.</summary>
        public int SkillPoints => SkillRules.GetPoints(Level) - _skills.Where(skill => !PracticeRules.IsSecondary(SkillRules.For(skill.Key).Tree)).Sum(skill => skill.Value);

        /// <summary>The points that are left to spend in one of the trees. The main ones share theirs.</summary>
        public int GetSkillPoints(SkillTree tree) => PracticeRules.IsSecondary(tree) ? SkillRules.GetPoints(GetPracticeLevel(tree)) - GetSpentPoints(tree) : SkillPoints;

        private readonly Dictionary<SkillTree, int> _practice = new Dictionary<SkillTree, int>();

        /// <summary>All the experience in each of the secondary skills, see <see cref="PracticeRules"/>. Those without any are left out.</summary>
        public IReadOnlyDictionary<SkillTree, int> Practice => _practice;

        /// <summary>Raised when the player gains experience in a secondary skill, with how much.</summary>
        public event Action<SkillTree, int> Practised;

        /// <summary>Raised when the player reaches a higher level in a secondary skill.</summary>
        public event Action<SkillTree> PracticeLevelReached;

        /// <summary>The level in a secondary skill, from 1 to <see cref="PracticeRules.MaxLevel"/>.</summary>
        public int GetPracticeLevel(SkillTree tree) => PracticeRules.GetLevel(_practice.GetValueOrDefault(tree));

        /// <summary>Gives experience in a secondary skill. Nothing at its last level.</summary>
        public void Practise(SkillTree tree, int amount)
        {
            int level = GetPracticeLevel(tree);
            if (amount <= 0 || level >= PracticeRules.MaxLevel) return;

            _practice[tree] = PracticeRules.Clamp(_practice.GetValueOrDefault(tree) + amount);
            Practised?.Invoke(tree, amount);
            if (GetPracticeLevel(tree) > level) PracticeLevelReached?.Invoke(tree);
        }

        /// <summary>Puts the player at a level in a secondary skill, for testing. One that is too low for its spent points gives them all back.</summary>
        public void RestorePractice(SkillTree tree, int level)
        {
            _practice[tree] = PracticeRules.GetTotalExperience(Math.Clamp(level, 1, PracticeRules.MaxLevel));
            RemoveOverspentSkills();
        }

        /// <summary>Gives back the points of the trees where more were spent than there are.</summary>
        private void RemoveOverspentSkills()
        {
            foreach (var tree in Enum.GetValues<SkillTree>().Where(tree => GetSkillPoints(tree) < 0).ToList())
                foreach (var skill in SkillRules.GetTree(tree)) _skills.Remove(skill);
        }

        /// <summary>The points spent in one of the trees.</summary>
        public int GetSpentPoints(SkillTree tree) => _skills.Where(skill => SkillRules.For(skill.Key).Tree == tree).Sum(skill => skill.Value);

        /// <summary>Whether enough was spent in its tree to learn a skill, also without points left.</summary>
        public bool IsUnlocked(Skill skill) =>
            (HasSkillTrees || PracticeRules.IsSecondary(SkillRules.For(skill).Tree)) && GetSpentPoints(SkillRules.For(skill).Tree) >= SkillRules.For(skill).RequiredPoints;

        public bool CanLearn(Skill skill) => GetSkillPoints(SkillRules.For(skill).Tree) > 0 && IsUnlocked(skill) && _skills.GetValueOrDefault(skill) < SkillRules.For(skill).MaxPoints;

        /// <summary>Spends a point on a skill.</summary>
        /// <returns>False if that is not possible, see <see cref="CanLearn"/>.</returns>
        public bool Learn(Skill skill)
        {
            if (!CanLearn(skill)) return false;

            _skills[skill] = _skills.GetValueOrDefault(skill) + 1;
            return true;
        }

        /// <summary>Gives back the skills of a save, after its level. Without any, or with more points than its level gives, all points of a tree are left to spend.</summary>
        /// <param name="practice">The experience in the secondary skills, or null for none.</param>
        public void RestoreSkills(IReadOnlyDictionary<Skill, int> skills, IReadOnlyDictionary<SkillTree, int> practice = null)
        {
            _practice.Clear();
            foreach (var (tree, experience) in practice ?? new Dictionary<SkillTree, int>())
            {
                if (Enum.IsDefined(tree) && PracticeRules.IsSecondary(tree) && experience > 0) _practice[tree] = PracticeRules.Clamp(experience);
            }
            _skills.Clear();
            foreach (var (skill, points) in skills ?? new Dictionary<Skill, int>())
            {
                if (Enum.IsDefined(skill) && points > 0) _skills[skill] = Math.Min(points, SkillRules.For(skill).MaxPoints);
            }
            RemoveOverspentSkills();
            Mana = MaxMana;
        }

        /// <summary>Puts the player at a level with full health and mana, for loading a world and for testing. A level that is too low for the spent skill points gives them all back.</summary>
        public void RestoreLevel(int level, int experience = 0)
        {
            SetLevel(Math.Clamp(level, 1, LevelRules.MaxLevel), Math.Max(0, experience));
            RemoveOverspentSkills();
            Health = MaxHealth;
            Mana = MaxMana;
        }

        private void SetLevel(int level, int experience)
        {
            Level = level;
            Experience = level < LevelRules.MaxLevel ? experience : 0;
            base.MaxHealth = BaseHealth + (level - 1) * LevelRules.PlayerHealthPerLevel;
        }

        /// <summary>The latest age the player has reached, by making something of it. Mobs only drop the items of the ages up to it.</summary>
        public Age Age { get; set; }

        /// <summary>Raised when the player makes the first item of a later age, with the age they were in and the new one.</summary>
        public event Action<Age, Age> AgeReached;

        /// <summary>Brings the player to an age, unless they are already there or further.</summary>
        public void ReachAge(Age age)
        {
            if (age <= Age) return;
            var previous = Age;
            Age = age;
            AgeReached?.Invoke(previous, age);
        }

        /// <summary>The age that what the player carries and wears belongs to, for saves made before there were ages.</summary>
        public Age GuessAge() =>
            OwnedItems
                // Ore can be mined in any age, and the steel sword was once made of stone and dropped by zombies
                .Where(item => !item.IsTile && item.Id != (int)Items.SteelSword)
                .Max(item => item.Age) ?? Age.Copper;

        public Player()
        {
            this.MoveSpeed = WalkSpeed;
            this.Height = 3; //the height of the player in blocks
            base.MaxHealth = BaseHealth;
            // Without bonuses, whose data may not be loaded yet
            this.Health = BaseHealth;
            Mana = BaseMana;
        }

        public override void TakeDamage(int damage, Vector2 knockback)
        {
            if (IsImmune || Health <= 0) return;

            LoseHealth(damage, knockback);
        }

        /// <summary>Kills the player, whatever is worn and also right after a hit.</summary>
        public void TakeDeadlyBlow(Vector2 knockback) => LoseHealth(Health + Defense, knockback);

        /// <summary>Hurts for the height of the fall alone: armor doesn't help, nor does having just been hit.</summary>
        protected override void OnFell(float height)
        {
            if (Health <= 0) return;

            Fell?.Invoke();
            LoseHealth((int)MathF.Round(height / Global.TileSize * FallDamagePerTile) + Defense, Vector2.Zero);
        }

        private void LoseHealth(int damage, Vector2 knockback)
        {
            _immunityTimer = HurtImmunityDuration;
            LoseHealthWithoutImmunity(damage, knockback);
        }

        private void LoseHealthWithoutImmunity(int damage, Vector2 knockback)
        {
            _regenerationDelayTimer = RegenerationDelay;
            _recoveredHealth = 0f;
            base.TakeDamage(damage, knockback);
            Hurt?.Invoke();
        }

        /// <summary>Without the immunity of a hit, or burning would protect the player from everything else.</summary>
        protected override void HurtByEffects(int damage) => LoseHealthWithoutImmunity(damage, Vector2.Zero);

        public override void ApplyKnockback(Vector2 knockback)
        {
            // Replaces the speed: running into a mob would cancel most of the push
            velocity = knockback;
            _canCutJump = false;
        }

        /// <summary>The mana the player can have, without <see cref="Bonuses.Mana"/>.</summary>
        public const int BaseMana = 100;

        /// <summary>Mana recovered each second, without <see cref="Bonuses.ManaRegeneration"/>. Unlike health it doesn't wait.</summary>
        public const float ManaRegenerationRate = 4f;

        // Mana is a whole number: the fraction recovered so far waits here
        private float _recoveredMana;

        /// <summary>What spells use up. It is not saved: the player enters a world with all of it.</summary>
        public int Mana { get; private set; }

        public int MaxMana => BaseMana + ActiveBonuses.Mana;

        /// <summary>Uses up mana for a spell.</summary>
        /// <returns>False if there is not enough. Then it stays as it is.</returns>
        public bool TrySpendMana(int amount)
        {
            if (Mana < amount) return false;

            Mana -= amount;
            return true;
        }

        /// <summary>Gives mana, up to <see cref="MaxMana"/>.</summary>
        /// <returns>How much it was.</returns>
        public int RestoreMana(int amount)
        {
            int restored = Math.Clamp(MaxMana - Mana, 0, amount);
            Mana += restored;
            return restored;
        }

        /// <summary>Gives health, up to <see cref="MaxHealth"/>, unless the player is defeated.</summary>
        /// <returns>How much it was.</returns>
        public int RestoreHealth(int amount)
        {
            if (Health <= 0) return 0;

            int restored = Math.Clamp(MaxHealth - Health, 0, amount);
            Health += restored;
            return restored;
        }

        private void RegenerateMana(float dt)
        {
            var bonuses = ActiveBonuses;
            int max = BaseMana + bonuses.Mana;
            if (Mana >= max)
            {
                // What gave more of it may be gone
                Mana = max;
                _recoveredMana = 0f;
                return;
            }

            _recoveredMana += (ManaRegenerationRate + bonuses.ManaRegeneration) * dt;
            int whole = (int)_recoveredMana;
            _recoveredMana -= whole;
            Mana = Math.Min(max, Mana + whole);
        }

        /// <summary>Drinks a potion or eats a meal, unless it would be wasted. The caller takes it from the inventory.</summary>
        /// <param name="problem">Why it was not drunk, for the player, or null if it was.</param>
        public bool Drink(Potion potion, out string problem)
        {
            problem = null;
            if (Health <= 0) return false;
            if (potion.Mana > 0 && potion.Heals == 0 && potion.Effect == null && Mana >= MaxMana)
            {
                problem = "Your mana is already full.";
                return false;
            }
            if (potion.Heals > 0)
            {
                if (Effects.TryGetValue(StatusEffect.HealingCooldown, out float left))
                    problem = $"You can't drink another healing potion for {(int)MathF.Ceiling(left)} s.";
                else if (Health >= MaxHealth)
                    problem = "You are already at full health.";
                if (problem != null) return false;

                Health = Math.Min(MaxHealth, Health + Strengthen(potion.Heals));
                AddEffect(StatusEffect.HealingCooldown, Potion.HealingCooldown);
            }
            if (potion.Mana > 0) Mana = Math.Min(MaxMana, Mana + Strengthen(potion.Mana));
            if (potion.IsMeal)
            {
                foreach (var meal in Potion.MealEffects) RemoveEffect(meal);
            }
            else Records.PotionsDrunk++;
            if (potion.Effect is StatusEffect effect) AddEffect(effect, potion.Seconds * (1f + (potion.IsMeal ? ActiveBonuses.MealDuration : ActiveBonuses.PotionDuration)));
            Drank?.Invoke();
            return true;
        }

        /// <summary>What a potion gives at once to this player.</summary>
        private int Strengthen(int amount) => (int)MathF.Round(amount * (1f + ActiveBonuses.PotionStrength), MidpointRounding.AwayFromZero);

        /// <summary>Walking speed without bonuses, in pixels per second. Leaves room for items that make the player faster.</summary>
        public const float WalkSpeed = 220f;

        /// <summary>Seconds of walking to get from standing to full speed, so a short press only moves the player a little.</summary>
        public const float SecondsToFullSpeed = 0.35f;

        /// <summary>The part of the walking speed that is left in water.</summary>
        private const float WaterSpeedFactor = 0.9f;

        // Whether the player walked or swam to a side in this step
        private bool _isWalking;

        // The side of the wall the player pushed against in the last step: 1 is right, -1 left, 0 none
        private int _pushedWallSide;

        // From the tiles the player is in, like cobwebs
        private float _tileSpeedFactor = 1f;

        // From the ground under the feet, see ReferenceTile.Grip
        private float _grip = 1f;

        /// <summary>How fast the player walks compared to normal, with the bonuses and what slows it down, like cobwebs.</summary>
        public float SpeedFactor
        {
            get
            {
                var bonuses = ActiveBonuses;
                return (1f + bonuses.Speed * Global.TileSize / MoveSpeed) * bonuses.SpeedFactor * _tileSpeedFactor;
            }
        }

        /// <summary>How high the player jumps compared to normal.</summary>
        public float JumpHeightFactor => ActiveBonuses.JumpHeightFactor;

        /// <summary>Speed of a jump with the bonuses. The height grows with its square.</summary>
        private float CurrentJumpVelocity => JumpVelocity * MathF.Sqrt(JumpHeightFactor);

        /// <summary>Letting go of the jump key while rising slows the player down to this part of the jump speed, so short presses give lower jumps.</summary>
        private const float ReleasedJumpSpeedFactor = 0.5f;

        // While rising from a jump off the ground with the key held. Not for swimming, nor when a hit throws the player up
        private bool _canCutJump;

        // Since the player last stood, swam or climbed
        private int _airJumpsUsed;

        // Jumping in the air needs a new press. The key is still down from the jump off the ground
        private bool _wasJumpDown;
        private bool _isJumpPressed;

        /// <summary>Jumping again at the top of a jump must not hurt on the way down, so each jump in the air adds its height.</summary>
        public override float MinFallHeight => base.MinFallHeight + ActiveBonuses.AirJumps * FullJumpHeight;

        private void Regenerate(float dt)
        {
            int max = MaxHealth;
            if (Health <= 0) return;
            if (Health >= max)
            {
                // What gave more of it may be gone
                Health = max;
                return;
            }

            if (_regenerationDelayTimer > 0)
            {
                _regenerationDelayTimer -= dt;
                return;
            }

            _recoveredHealth += (RegenerationRate + ActiveBonuses.Regeneration) * dt;
            int whole = (int)_recoveredHealth;
            _recoveredHealth -= whole;
            Health = Math.Min(max, Health + whole);
        }

        /// <summary>Seconds that the warmth of a campfire, and the peace of a dreamcatcher, last after leaving them.</summary>
        public const float WarmthSeconds = 2f;

        /// <summary>Seconds between the searches for a campfire and a dreamcatcher, which look at many tiles.</summary>
        private const float WarmthInterval = 0.25f;
        private float _warmthTimer;

        private void UpdateWarmth(float dt, Map.Map map)
        {
            _warmthTimer -= dt;
            if (_warmthTimer > 0) return;
            _warmthTimer = WarmthInterval;
            Vector2 center = GetRectangle().Center.ToVector2();
            if (map.IsNearWarmth(center)) AddEffect(StatusEffect.Warm, WarmthSeconds);
            if (map.IsNearDreamcatcher(center)) AddEffect(StatusEffect.Dreamless, WarmthSeconds);
        }

        /// <summary>Puts the player back at the start of the world with full health and mana.</summary>
        /// <param name="spawnPoint">See <see cref="Map.Map.SpawnPoint"/>.</param>
        public void Respawn(Vector2 spawnPoint)
        {
            Health = MaxHealth;
            velocity = Vector2.Zero;
            hasJumped = false;
            _canCutJump = false;
            IsClimbing = false;
            _immunityTimer = 0f;
            ClearEffects();
            Mana = MaxMana;
            _swing.Cancel();
            Teleport(spawnPoint);
        }

        private float _drawAlpha = 1f;

        public override void SetDrawMoment(float alpha)
        {
            base.SetDrawMoment(alpha);
            _drawAlpha = alpha;
        }

        /// <summary>Whether what is worn changes how the player looks, see <see cref="VoidLook"/>.</summary>
        public bool HasVoidLook => CompleteSets.Any(set => set.VoidLook);

        /// <summary>Whether an explosive trap only hurts the player, see <see cref="ItemSet.BlastProof"/>.</summary>
        public bool IsBlastProof => CompleteSets.Any(set => set.BlastProof);

        public override IEnumerable<LightSource> GetLights() => HasVoidLook ? base.GetLights().Append(CreateLight(VoidLook.Glow)) : base.GetLights();

        /// <summary>What is only seen, once per frame.</summary>
        public void UpdateLook(GameTime gameTime)
        {
            _voidLook.Update((float)gameTime.ElapsedGameTime.TotalSeconds, HasVoidLook, DrawPosition, PlayerHitboxWidth, PlayerHitboxHeight);
        }

        public override void Draw(SpriteBatch spriteBatch, Color light)
        {
            light = ApplyTint(light);

            // Blinks after a hit, for as long as nothing else can hurt the player
            bool faded = IsImmune && (int)(_immunityTimer / BlinkInterval) % 2 == 0;
            if (faded) light *= 0.35f;

            float opacity = faded ? 0.35f : 1f;
            var flip = IsFacingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            _voidLook.DrawBehind(spriteBatch, _animationManager, flip, DrawOffset, opacity);
            base.Draw(spriteBatch, light);
            // Below the arm and what it holds
            _voidLook.DrawEyes(spriteBatch, _animationManager, flip, DrawOffset, opacity);

            if (_swing.IsActive)
            {
                _swing.Draw(spriteBatch, _armTexture, GetShoulderPosition(_swing.FacingLeft) + DrawOffset, light, _drawAlpha);
            }
            else if (IsHoldingLine)
            {
                ToolSwing.DrawHeld(spriteBatch, _armTexture, HeldItem, GetShoulderPosition(_facingLeft) + DrawOffset, _facingLeft, light);
            }
            else if (IsCarryingLight)
            {
                // Lights glow on their own, like the placed ones, unless water has put them out
                Color itemColor = IsHeldLightOut ? light : faded ? Color.White * 0.35f : Color.White;
                ToolSwing.DrawCarried(spriteBatch, _armTexture, HeldItem, IsHeldLightOut, GetShoulderPosition(_facingLeft) + DrawOffset, _facingLeft, light, itemColor);
            }
        }

        /// <summary>The shoulder of the arm that swings or carries an item, in world pixels.</summary>
        private Vector2 GetShoulderPosition(bool facingLeft)
        {
            var shoulder = Shoulder;
            if (facingLeft) shoulder.X = SpriteFrameWidth - shoulder.X;
            return position - SpriteOffset + shoulder;
        }

        /// <summary>Plays the swing animation of the item, if it has one, towards a point in world pixels.</summary>
        /// <param name="enchantment">That of the item, or null.</param>
        public void Swing(Item item, Vector2 target, Enchantment? enchantment = null)
        {
            _swing.Use(item, target.X < position.X + HitboxWidth / 2f, enchantment);
        }

        /// <summary>Plays the animation of pulling something in with a fishing rod, from a point in world pixels.</summary>
        public void PullRod(Item rod, Vector2 from) => _swing.Pull(rod, from.X < position.X + HitboxWidth / 2f);

        /// <summary>While a melee weapon is swung, hurts the mobs it touches. Each swing hits a mob only once.</summary>
        /// <param name="random">Decides what is left to chance, or null for any.</param>
        public void HitMobs(IEnumerable<Mob> mobs, Map.Map map, Random random = null)
        {
            if (!_swing.IsActive || _swing.Item.ToolAction != ToolAction.MeleeWeapon) return;

            var weapon = _swing.Item;
            var bonuses = GetAttackBonuses(weapon, enchantment: _swing.Enchantment);
            foreach (var mob in mobs)
            {
                if (mob.Health <= 0 || !_swing.TryHit(mob, GetShoulderPosition(_swing.FacingLeft), map)) continue;

                // Away from the player with a slight upward pop, like projectiles
                var knockback = Vector2.Normalize(new Vector2(_swing.FacingLeft ? -1f : 1f, -0.4f));
                mob.TakeDamage(bonuses.GetDamage(weapon.WeaponDamage, CombatStyle.Melee, mob), knockback * weapon.WeaponKnockback * 150f);
                if (mob.Health > 0) weapon.HitDebuff?.Apply(mob, map, random ?? Random.Shared);
                FinishHit(mob, true, bonuses, map, random ?? Random.Shared);
            }
        }

        /// <summary>Whether a bug net that is being swung touches a critter, for the first time in this swing.</summary>
        public bool TryCatch(Mob mob, Map.Map map) =>
            _swing.IsActive && _swing.Item.ToolAction == ToolAction.CatchCritter && _swing.TryHit(mob, GetShoulderPosition(_swing.FacingLeft), map);

        /// <summary>Where the fishing line of the player ends, in world pixels, or null while it is not out. The player looks there. Set by <see cref="FishingManager"/>.</summary>
        public Vector2? LineEnd { get; set; }

        private bool IsHoldingLine => LineEnd != null && HeldItem?.IsFishingRod == true;

        /// <summary>Where the line leaves the rod, in world pixels, as it is drawn. Null while no line is seen.</summary>
        public Vector2? RodTip => !IsHoldingLine ? null
            : _swing.IsActive ? GetShoulderPosition(_swing.FacingLeft) + DrawOffset + _swing.GetTip()
            : GetShoulderPosition(_facingLeft) + DrawOffset + ToolSwing.GetHeldTip(HeldItem, _facingLeft);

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
                    OnInventoryChanged?.Invoke(kvp.Key, true);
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
                    OnInventoryChanged?.Invoke(kvp.Key, false);
                    return;
                }
            }
        }

        /// <summary>Adds an item to the stacks the player already has, then to empty slots. The action bar goes before the inventory in both.</summary>
        /// <param name="enchantment">That of the item, or null.</param>
        /// <returns>How many didn't fit.</returns>
        public int AddItem(Item itemRef, int quantity, Enchantment? enchantment = null)
        {
            if (itemRef == null) return 0;

            foreach (bool useEmpty in new[] { false, true })
            {
                quantity = AddTo(ActionBar, ActionBarSlots, itemRef, quantity, useEmpty, i => OnInventoryChanged?.Invoke(i, true), enchantment);
                quantity = AddTo(Inventory, InventorySlots, itemRef, quantity, useEmpty, i => OnInventoryChanged?.Invoke(i, false), enchantment);
            }
            return quantity;
        }

        /// <summary>Takes everything that fits out of a container. The rest stays in its slots.</summary>
        public void TakeAll(Container container)
        {
            foreach (int index in container.Items.Keys.ToList()) TakeFrom(container, index);
        }

        /// <summary>Takes one stack out of a container. What doesn't fit stays in its slot.</summary>
        public void TakeFrom(Container container, int index)
        {
            var stack = container.Items.GetValueOrDefault(index);
            if (stack?.Item == null) return;

            stack.Quantity = AddItem(stack.Item, stack.Quantity, stack.Enchantment);
            if (stack.Quantity <= 0) container.Items[index] = null;
        }

        /// <summary>How many of an item can still be added.</summary>
        public int GetRoomFor(Item item) => GetRoom(ActionBar, ActionBarSlots, item) + GetRoom(Inventory, InventorySlots, item);

        private static int GetRoom(Dictionary<int, InventoryItem> slots, int count, Item item)
        {
            int room = 0;
            for (int i = 0; i < count; i++)
            {
                var slot = slots.GetValueOrDefault(i);
                if (slot?.Item == null) room += item.StackSize;
                else if (slot.Item.Id == item.Id) room += Math.Max(0, item.StackSize - slot.Quantity);
            }
            return room;
        }

        /// <summary>Adds an item either to the empty slots or to the existing stacks of it.</summary>
        /// <param name="onChanged">Called with the index of each slot that changes.</param>
        /// <param name="enchantment">That of the item, or null. Only the same ones go together.</param>
        /// <returns>How many didn't fit.</returns>
        internal static int AddTo(Dictionary<int, InventoryItem> slots, int count, Item item, int quantity, bool useEmpty, Action<int> onChanged = null, Enchantment? enchantment = null)
        {
            for (int i = 0; i < count && quantity > 0; i++)
            {
                var slot = slots.GetValueOrDefault(i);
                bool isEmpty = slot?.Item == null;
                if (isEmpty != useEmpty || (!isEmpty && (slot.Item.Id != item.Id || slot.Enchantment != enchantment))) continue;

                int toAdd = Math.Min(item.StackSize - (isEmpty ? 0 : slot.Quantity), quantity);
                if (toAdd <= 0) continue;

                if (isEmpty) slots[i] = new InventoryItem(item, toAdd) { Enchantment = enchantment };
                else slot.Quantity += toAdd;
                quantity -= toAdd;
                onChanged?.Invoke(i);
            }
            return quantity;
        }

        /// <summary>How many of an item the player carries in the action bar and the inventory, which <see cref="ConsumeItem"/> can use up.</summary>
        public int CountItem(int itemId) => ActionBar.Values.Concat(Inventory.Values)
            .Where(stack => stack?.Item?.Id == itemId && stack.Enchantment == null).Sum(stack => stack.Quantity);

        /// <summary>Uses up an ingredient. Enchanted gear is never one, or it could be lost by accident.</summary>
        public void ConsumeItem(int itemId, int quantity)
        {
            int remaining = quantity;
            // ActionBar first
            foreach (var kvp in ActionBar)
            {
                var item = kvp.Value;
                if (item != null && item.Item != null && item.Item.Id == itemId && item.Enchantment == null)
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
                if (item != null && item.Item != null && item.Item.Id == itemId && item.Enchantment == null)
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

        /// <summary>The slot whose item is used: the cursor while it carries something, otherwise the selected one of the action bar.</summary>
        public int GetSlotInUse(int selectedSlot) => CursorItem != null ? CursorSlot : selectedSlot;

        /// <summary>The stack in a slot of the action bar or in <see cref="CursorSlot"/>, or null if it is empty.</summary>
        public InventoryItem GetItemInSlot(int slotIndex) => slotIndex == CursorSlot ? CursorItem : ActionBar.GetValueOrDefault(slotIndex);

        /// <summary>Turns one item of an action bar slot, or of <see cref="CursorSlot"/>, into another, in the same slot unless it holds more of them.</summary>
        /// <returns>False if there was no room for the new item, which is then lost unless the caller drops it.</returns>
        public bool ReplaceItemInSlot(int slotIndex, Item newItem)
        {
            if (RemoveItemFromSlot(slotIndex, 1) > 0) return AddItem(newItem, 1) == 0;

            if (slotIndex == CursorSlot)
            {
                CursorItem = new InventoryItem(newItem, 1);
                return true;
            }

            ActionBar[slotIndex] = new InventoryItem(newItem, 1);
            OnInventoryChanged?.Invoke(slotIndex, true);
            return true;
        }

        public int RemoveItemFromSlot(int slotIndex, int quantity, bool fromActionBar = true)
        {
            if (slotIndex == CursorSlot)
            {
                var held = CursorItem;
                if (held == null) return 0;
                held.Quantity -= quantity;
                if (held.Quantity > 0) return held.Quantity;
                CursorItem = null;
                return 0;
            }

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

            foreach (var (name, animation) in _animations) _voidLook.Load(content, animation, name == "Idle" ? "Player" : name);

            _animationManager = new AnimationManager(_animations["Idle"]);

            _armTexture = content.Load<Texture2D>("Entities/Player/Arm");

            // Keep reference for base entity logic if needed, though AnimationManager handles drawing now
            Texture = idleTexture;
        }

        // After dropping through a platform, so the same key press doesn't also jump, or drop, from the next one
        private bool _waitForJumpRelease;

        /// <summary>Moves the feet just below the top of the platforms the player stands on. From there they don't hold it.</summary>
        /// <returns>False if the player doesn't stand on platforms alone.</returns>
        private bool TryDropThroughPlatform(Map.Map map)
        {
            if (!IsOnSolidBlock || !PlatformHelper.IsOnlyOnPlatforms(this, map, out int row)) return false;

            SetPosition(new Vector2(position.X, row * Global.TileSize - HitboxHeight + 1));
            velocity.Y = 0f;
            IsOnSolidBlock = false;
            _waitForJumpRelease = true;
            return true;
        }

        /// <summary>How fast the player goes up and down a rope, in pixels per second.</summary>
        public const float ClimbSpeed = 140f;

        /// <summary>From the top of the hitbox to the hands, which don't go past the lower end of a rope.</summary>
        private const int HandsHeight = 12;

        /// <summary>How far under the feet a rope is found when climbing down from the platform that holds it.</summary>
        private const int RopeBelowFeet = 2;

        /// <summary>Whether the player holds on to a rope. Gravity does nothing then, see <see cref="RopeHelper"/>.</summary>
        public bool IsClimbing { get; private set; }

        // After jumping off a rope, so the up key doesn't grab it again right away
        private bool _jumpedOffRope;

        /// <summary>Takes hold of a rope with the up and down keys, moves along it, and lets go at its upper end or when there is none.</summary>
        private void UpdateClimbing(Map.Map map, KeyboardState keyboardState, float dt)
        {
            bool isJumpDown = !InterruptInput && keyboardState.IsKeyDown(Keys.Space);
            if (!isJumpDown) _jumpedOffRope = false;
            bool up = !InterruptInput && keyboardState.IsKeyDown(Keys.W);
            bool down = !InterruptInput && !up && keyboardState.IsKeyDown(Keys.S);
            bool wasClimbing = IsClimbing;
            IsClimbing = false;
            IgnorePlatformsAbove = 0f;

            var body = rectangle;
            if (down) body.Height += RopeBelowFeet;
            var rope = RopeHelper.Find(map, body);
            if (rope == null)
            {
                // At the top, onto the platform and not over it
                if (wasClimbing && velocity.Y < 0f) velocity.Y = 0f;
                return;
            }

            float step = ClimbSpeed * dt;
            bool goesOn = RopeHelper.IsClimbable(map, rope.Value.X, (int)(rectangle.Bottom + step) / Global.TileSize);
            if (!wasClimbing)
            {
                if (_jumpedOffRope || !(up || down)) return;
                // Already on the ground at its lower end
                if (down && IsOnSolidBlock && !goesOn) return;
                // Held since before, like when jumping to reach the rope
                if (isJumpDown) _waitForJumpRelease = true;
            }
            else if (down && isJumpDown && !_waitForJumpRelease)
            {
                // Lets go without a jump
                _waitForJumpRelease = true;
                _jumpedOffRope = true;
                velocity.Y = 0f;
                return;
            }

            IsClimbing = true;
            hasJumped = false;
            _canCutJump = false;
            // The platform that holds the rope, and those beside it, are in the way of the feet. The ones under its end are not
            if (goesOn) IgnorePlatformsAbove = float.MaxValue;

            int end = (rope.Value.Y + 1) * Global.TileSize;
            bool isAtEnd = !goesOn && end <= rectangle.Top + HandsHeight + step;
            velocity.Y = up ? -ClimbSpeed : down && !isAtEnd ? ClimbSpeed : 0f;
        }

        /// <summary>The grappling hook that the player shoots, whichever of them it is.</summary>
        public GrapplingHook Hook { get; } = new GrapplingHook();

        /// <summary>The grappling hook with the longest reach that the player carries, or null. It needs no slot of its own.</summary>
        private Item BestHook => OwnedItems.Where(item => item.HookReach > 0).MaxBy(item => item.HookReach);

        /// <summary>The middle of the hitbox, in world pixels. The chain of the hook ends there.</summary>
        public Vector2 BodyCenter => position + new Vector2(HitboxWidth, HitboxHeight) / 2f;

        /// <summary>Whether the player hangs from the hook in the air.</summary>
        private bool IsSwinging => Hook.IsTaut && !IsOnSolidBlock;

        /// <summary>How much the left and right keys push while swinging, in px/s^2. Little, but in time with the swing it gets higher.</summary>
        private const float SwingAcceleration = 250f;

        /// <summary>The keys don't make the player swing faster than this, in pixels per second.</summary>
        private const float MaxSwingSpeed = 500f;

        /// <summary>The jump off the hook is this much faster than one off the ground, to get onto a ledge up to two blocks over the hook.</summary>
        private const float HookJumpFactor = 1.2f;

        // From the hook until the player lands: the speed of the swing stays in the air, instead of slowing down to walking speed
        private bool _keepsMomentum;

        /// <summary>Shoots the best grappling hook that the player carries.</summary>
        /// <returns>False without one.</returns>
        public bool ShootHook(Vector2 target)
        {
            if (Health <= 0 || BestHook is not Item hook) return false;

            Hook.Shoot(hook, BodyCenter, target);
            return true;
        }

        public override void Teleport(Vector2 newPosition)
        {
            base.Teleport(newPosition);
            Hook.Cancel();
            _keepsMomentum = false;
        }

        /// <summary>Whether the middle of the player is under water, or under lava, where it swims the same way.</summary>
        public bool IsInWater { get; private set; }

        /// <summary>At the surface the player leaps out of the water with a full jump instead of a swim stroke.</summary>
        public bool IsHeadUnderwater { get; private set; }

        private bool CheckIfInWater(Map.Map map)
        {
            return map.IsUnderwater(position + new Vector2(HitboxWidth / 2f, HitboxHeight / 2f));
        }

        /// <summary>How far away blocks can be mined and placed, and placed items used, in tiles.</summary>
        public const int InteractionRange = 5;

        /// <summary>Whether the player is close enough to mine a tile, place something on it, or use what is there.</summary>
        /// <param name="tile">Grid position of the tile.</param>
        public bool CanReach(Point tile) =>
            Vector2.Distance(position, tile.ToVector2() * Global.TileSize) <= InteractionRange * Global.TileSize;

        public override void Update(GameTime gameTime, Map.Map map) => Update(gameTime, map, Keyboard.GetState());

        /// <summary>The nearest position to this one with the whole hitbox inside the map.</summary>
        private Vector2 ClampToMap(Vector2 target, Map.Map map) => new Vector2(
            MathHelper.Clamp(target.X, 0, map.Width - HitboxWidth),
            MathHelper.Clamp(target.Y, 0, map.Height - HitboxHeight));

        public void Update(GameTime gameTime, Map.Map map, KeyboardState keyboardState)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

            // Brings back players that were saved outside the map, where there are no tiles and they can't move
            Vector2 inside = ClampToMap(position, map);
            if (inside != position) Teleport(inside);

            bool isJumpDown = keyboardState.IsKeyDown(Keys.Space);
            if (!isJumpDown) _waitForJumpRelease = false;
            _isJumpPressed = isJumpDown && !_wasJumpDown;
            _wasJumpDown = isJumpDown;

            _immunityTimer = Math.Max(0f, _immunityTimer - dt);
            Regenerate(dt);
            RegenerateMana(dt);
            UpdateEffects(dt, map);
            UpdateWarmth(dt, map);
            // The time it is immune after each hit sets the pace
            int damage = GetDamageFromTiles(map);
            if (damage > 0) TakeDamage(damage, Vector2.Zero);
            _tileSpeedFactor = map.GetPlayerSpeedFactor(GetRectangle());
            IsInWater = CheckIfInWater(map);
            IsHeadUnderwater = map.IsUnderwater(position + new Vector2(HitboxWidth / 2f, 0));
            UpdateHeldLight(map);

            if (UseCooldown > 0)
            {
                UseCooldown -= (float)gameTime.ElapsedGameTime.TotalMilliseconds;
            }

            // set if the player is in motion or not
            // We use a slightly more generous threshold for "stationary" to account for floating point jitter
            isMoving = Math.Abs(velocity.X) > 0.1f || Math.Abs(velocity.Y) > 0.5f;

            Hook.Update(dt, BodyCenter, map);
            bool isReeling = Hook.IsHolding && !InterruptInput && keyboardState.IsKeyDown(Keys.W);
            if (Hook.IsHolding)
            {
                // The keys of ropes are those of the chain
                IsClimbing = false;
                IgnorePlatformsAbove = 0f;
                _keepsMomentum = true;
            }
            else
            {
                UpdateClimbing(map, keyboardState, dt);
                if (IsOnSolidBlock || IsInWater || IsClimbing) _keepsMomentum = false;
            }

            // Check if we can skip physics (Stationary check)
            // Skip physics if: Not moving, No movement keys pressed, and already on solid block
            bool moveKeyPressed = keyboardState.IsKeyDown(Keys.A) || keyboardState.IsKeyDown(Keys.D) || keyboardState.IsKeyDown(Keys.Space);

            if (!isMoving && !moveKeyPressed && IsOnSolidBlock && !InterruptInput && !IsInWater && !IsClimbing && !Hook.IsHolding)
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
                    UpdateStationaryState(gameTime, map);
                    return;
                }
            }

            // compute current grid indices from current position (needed by InputHelper)
            UpdateGridPosition(map);

            _isWalking = false;
            _grip = GetGrip(map);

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
            // Climbing up leaves the ground. It is slow enough for the feet to be pulled back to it
            IsOnSolidBlock = !shouldFall && !(IsClimbing && velocity.Y < 0f);

            // gravity (time-based) - applied to velocity before integration
            // Water Physics: Buoyancy and Drag
            if (IsClimbing)
            {
                // The rope holds the player, also in water
            }
            else if (IsInWater)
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
                // Walk already counts the water, and drag would eat up what it gains each step
                if (!_isWalking) velocity.X *= drag;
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


            if (Hook.IsHolding)
            {
                velocity = Hook.Pull(BodyCenter, velocity, dt, IsOnSolidBlock, isReeling);
                // Or the ground would hold the feet
                if (isReeling && velocity.Y < 0f) IsOnSolidBlock = false;
            }

            // per-axis integration with collision resolution to avoid tunneling
            // Horizontal movement
            // The edges of the map stop the player like walls. There are no tiles outside for the collisions to find
            float wantedX = position.X + velocity.X * dt;
            float newX = ClampToMap(new Vector2(wantedX, position.Y), map).X;
            if (newX != wantedX) velocity.X = 0f;
            Rectangle testRectX = new Rectangle((int)newX, (int)position.Y, HitboxWidth, HitboxHeight);

            float previousX = position.X;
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

                    if (_isWalking) _pushedWallSide = Math.Sign(velocity.X);
                    velocity.X = 0f;
                }
                else
                {
                    // Ensure the player climbs OR descends the slope as they move horizontally.
                    // Use the same whole-pixel edges as the vertical step below, or the two steps disagree and the player shakes
                    float slopeRestY = SlopeCollisionHelper.GetSlopeRestPosition(hitTile, testRectX.Bottom, testRectX.Left, testRectX.Right);

                    // No room for the head further up: stop here like at a wall. Inside the ceiling, the next fall would land on top of it
                    if (IsCeilingInTheWay(map, testRectX, (int)(slopeRestY - HitboxHeight)))
                    {
                        newX = position.X;
                        velocity.X = 0f;
                    }
                    // Always push the player UP to prevent penetration
                    else if (slopeRestY < position.Y + HitboxHeight)
                    {
                        position.Y = slopeRestY - HitboxHeight;
                    }
                    // Snap the player DOWN if they were already grounded to keep them stuck to the slope
                    else if (IsOnSolidBlock)
                    {
                        position.Y = slopeRestY - HitboxHeight;
                    }

                    // The slope must not hide a wall behind it, or the player ends up inside the wall
                    testRectX.Y = (int)position.Y;
                    if (velocity.X != 0 && IsWallBehindSlope(testRectX, map, hitTileX, velocity.X < 0, out int wallX))
                    {
                        newX = velocity.X > 0 ? wallX * Global.TileSize - HitboxWidth : (wallX + 1) * Global.TileSize;
                        velocity.X = 0f;
                    }
                    position.X = newX;
                }
            }
            else
            {
                position.X = newX;
            }

            // Vertical movement
            float wantedY = position.Y + velocity.Y * dt;
            float newY = ClampToMap(new Vector2(position.X, wantedY), map).Y;
            bool hitMapBottom = newY < wantedY;
            Rectangle currentRect = new Rectangle((int)position.X, (int)position.Y, HitboxWidth, HitboxHeight);
            Rectangle testRectY = new Rectangle((int)position.X, (int)newY, HitboxWidth, HitboxHeight);

            if (IsVerticalMoveBlocked(currentRect, testRectY, map, out hitTileX, out hitTileY))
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
                        if (IsCeilingInTheWay(map, currentRect, (int)(slopeRestY - HitboxHeight)))
                        {
                            // The way here goes up to the next slope, where the head has no room
                            position.X = previousX;
                            velocity = Vector2.Zero;
                        }
                        else
                        {
                            position.Y = slopeRestY - HitboxHeight;

                            // Adjust velocity for slope influence
                            var adjustedVelocity = SlopeCollisionHelper.AdjustVelocityForSlope(hitTile, velocity.X, true);
                            velocity.Y = adjustedVelocity.Y;
                        }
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
                        if (IsCeilingInTheWay(map, currentRect, testRectY.Top))
                        {
                            // The slope at the feet hides the ceiling that the head hits
                            position.Y = currentRect.Top / Global.TileSize * Global.TileSize;
                            velocity.Y = 0f;
                        }
                        else if (hitTileY == feetTileY)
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

                if (newY != wantedY) velocity.Y = 0f;
                if (hitMapBottom)
                {
                    IsOnSolidBlock = true;
                    hasJumped = false;
                }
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
                    // Just above the ground, like after the push at the top of a slope. The player counts as supported there, so gravity would not finish the way
                    float gap = tileTop + Global.TileSize - bottom;
                    if (gap <= snapTolerance && HasFlatGround(map, tileBelowIdx + 1))
                    {
                        tileTop += Global.TileSize;
                        delta = gap;
                    }

                    if (Math.Abs(delta) <= snapTolerance)
                    {
                        position.Y = tileTop - rectangle.Height;
                        velocity.Y = 0f;
                        hasJumped = false;
                        rectangle = new Rectangle((int)position.X, (int)position.Y, HitboxWidth, HitboxHeight);
                    }
                }
            }

            if (isReeling) Hook.StopReeling(BodyCenter);

            // update grid indices to reflect new position
            UpdateGridPosition(map);
            // At the lower end of a rope that reaches the ground
            if (IsOnSolidBlock) IsClimbing = false;
            TrackFall(map, IsClimbing || IsSwinging);

            // set layers
            UpdateLayer(map);

            UpdateAnimation(gameTime);

        }

        /// <summary>Whether raising the hitbox to this height would push the head into a block that it does not touch yet.</summary>
        private static bool IsCeilingInTheWay(Map.Map map, Rectangle bounds, int raisedTop)
        {
            for (int y = Math.Max(raisedTop, 0) / Global.TileSize; y < bounds.Top / Global.TileSize; y++)
            {
                for (int x = bounds.Left / Global.TileSize; x <= (bounds.Right - 1) / Global.TileSize; x++)
                {
                    if (map.GetTileAt(x, y)?.IsOccupied == true) return true;
                }
            }
            return false;
        }

        /// <summary>Whether a foot is over a block or platform of the row, and none is over a slope in the row above it.</summary>
        private bool HasFlatGround(Map.Map map, int row)
        {
            bool found = false;
            for (int x = rectangle.Left / Global.TileSize; x <= (rectangle.Right - 1) / Global.TileSize; x++)
            {
                if (map.GetTileAt(x, row - 1)?.IsSlope == true) return false;
                var tile = map.GetTileAt(x, row);
                found |= tile != null && (PlatformHelper.Supports(tile, this) || tile.IsOccupied && !tile.IsSlope);
            }
            return found;
        }

        /// <summary>The <see cref="ReferenceTile.Grip"/> of the ground. One foot on a normal block is enough to brake normally, and so is being in the air.</summary>
        private float GetGrip(Map.Map map)
        {
            // The feet can be a little above the ground. IsOnSolidBlock doesn't tell, as it is off in many of the steps on a slope
            const int reach = 3;
            float grip = 0f;
            bool found = false;
            for (int x = rectangle.Left / Global.TileSize; x <= (rectangle.Right - 1) / Global.TileSize; x++)
            {
                // On a slope the feet are inside its tile
                var tile = map.GetTileAt(x, (rectangle.Bottom - 1) / Global.TileSize);
                if (tile?.IsSlope != true) tile = map.GetTileAt(x, (rectangle.Bottom + reach) / Global.TileSize);
                if (tile == null || !tile.IsOccupied && !PlatformHelper.Supports(tile, this)) continue;
                if (tile.IsSlope && SlopeCollisionHelper.GetSlopeRestPosition(tile, rectangle.Bottom, rectangle.Left, rectangle.Right) > rectangle.Bottom + reach) continue;

                found = true;
                grip = Math.Max(grip, Global.ReferenceTiles[tile.TileId].Grip);
            }
            return found ? grip : 1f;
        }

        private void UpdateStationaryState(GameTime gameTime, Map.Map map)
        {
            TrackFall(map);
            UpdateLayer(map);
            UpdateAnimation(gameTime);
            _animationManager.Position = position - SpriteOffset;
        }

        private void UpdateLayer(Map.Map map)
        {
            Layer = map.GetLayer(GridY);
        }

        private void UpdateAnimation(GameTime gameTime)
        {
            // Hanging from the hook never gets completely still
            if (Math.Abs(velocity.X) > (IsSwinging ? 20f : 0f))
                _facingLeft = velocity.X < 0;

            // While swinging, the player faces the target even when walking away from it
            _swing.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
            if (_swing.IsActive)
                _facingLeft = _swing.FacingLeft;
            else if (LineEnd is Vector2 line)
                _facingLeft = line.X < position.X + HitboxWidth / 2f;

            if (IsClimbing || IsSwinging || (!IsOnSolidBlock && velocity.Y < -AirPoseSpeed))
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

            // The steps are as fast as the player
            float pace = _animationManager.CurrentAnimation == _animations["Walk"] ? Math.Abs(velocity.X) / MoveSpeed : SpeedFactor;
            _animationManager.Update(pace == 1f ? gameTime : new GameTime(gameTime.TotalGameTime, gameTime.ElapsedGameTime * pace));
            _animationManager.Position = position - SpriteOffset;
        }

        /// <summary>Gains speed to a side little by little, up to the walking speed. Turning around also brakes.</summary>
        private void Walk(int direction, float dt)
        {
            _isWalking = true;
            float topSpeed = MoveSpeed * SpeedFactor * (IsInWater ? WaterSpeedFactor : 1f);
            float speed = velocity.X * direction; // negative while still moving the other way

            // Collisions use whole pixels. In the air, less than one in this step would miss the opening of a tunnel on the way past it
            if (!IsOnSolidBlock && _pushedWallSide == direction && speed >= 0f) speed = Math.Max(speed, Math.Min(topSpeed, 1f / dt));

            // Faster than it can walk, like after a hit or when entering a cobweb
            if (speed > topSpeed) speed = _keepsMomentum && !IsOnSolidBlock ? speed : Math.Max(topSpeed, speed - Friction * _grip * dt);
            else
            {
                if (speed < 0f) speed = Math.Min(0f, speed + Friction * _grip * dt);
                speed = Math.Min(topSpeed, speed + topSpeed / SecondsToFullSpeed * dt);
            }
            velocity.X = speed * direction;
        }

        // linear momentum left/right (friction)
        private void ApplyFriction(float dt)
        {
            if (_keepsMomentum && !IsOnSolidBlock) return;

            if (velocity.X > 0.4F)
            {
                velocity.X -= Friction * _grip * dt;
                if (velocity.X < 0f) velocity.X = 0f;
            }
            else if (velocity.X < -0.4F)
            {
                velocity.X += Friction * _grip * dt;
                if (velocity.X > 0f) velocity.X = 0f;
            }
            else { velocity.X = 0; }
        }

        public void Input(GameTime gameTime, Player player, Map.Map map, KeyboardState keyboardState)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

            int wallSide = 0;

            if (IsSwinging)
            {
                int push = (keyboardState.IsKeyDown(Keys.D) ? 1 : 0) - (keyboardState.IsKeyDown(Keys.A) ? 1 : 0);
                if (velocity.X * push < MaxSwingSpeed) velocity.X += push * SwingAcceleration * dt;
                _canCutJump = false;
            }

            // move right
            else if (InputHelper.HandleMovingRight(player, map, keyboardState))
            {
                Walk(1, dt);
            }

            // move left
            else if (InputHelper.HandleMovingLeft(player, map, keyboardState))
            {
                Walk(-1, dt);
            }
            else
            {
                ApplyFriction(dt);
                // With a key held it only gets here when there is a wall
                if (keyboardState.IsKeyDown(Keys.D)) wallSide = 1;
                else if (keyboardState.IsKeyDown(Keys.A)) wallSide = -1;
            }
            _pushedWallSide = wallSide;

            if (velocity.Y >= 0f || IsInWater) _canCutJump = false;
            if (_canCutJump && keyboardState.IsKeyUp(Keys.Space))
            {
                velocity.Y = Math.Max(velocity.Y, -CurrentJumpVelocity * ReleasedJumpSpeedFactor);
                _canCutJump = false;
            }

            if (Hook.IsHolding && !IsOnSolidBlock && _isJumpPressed && !_waitForJumpRelease)
            {
                // On the way it only lets go, with the speed of the swing. At the hook it jumps, to get onto the ledge over it
                if (Hook.HasArrived)
                {
                    velocity.Y = -CurrentJumpVelocity * HookJumpFactor;
                    hasJumped = true;
                    _canCutJump = true;
                    _airJumpsUsed = 0;
                    BreakFall();
                }
                Hook.Release();
            }
            else if (IsOnSolidBlock || IsInWater || IsClimbing || IsSwinging) _airJumpsUsed = 0;
            else if (_isJumpPressed && !_waitForJumpRelease && _airJumpsUsed < ActiveBonuses.AirJumps)
            {
                _airJumpsUsed++;
                velocity.Y = -CurrentJumpVelocity;
                hasJumped = true;
                _canCutJump = true;
                BreakFall();
                JumpedInAir?.Invoke();
            }

            // handle player jump (jump impulse is in px/s)
            // only allow a jump when we believe we are on solid ground OR IN WATER (Swimming)
            bool canJump = !hasJumped && !_waitForJumpRelease && (IsOnSolidBlock || IsInWater || IsClimbing);
            if (keyboardState.IsKeyDown(Keys.Space) && canJump && !(keyboardState.IsKeyDown(Keys.S) && TryDropThroughPlatform(map)))
            {
                var standing = new Rectangle((int)position.X, (int)position.Y, HitboxWidth, HitboxHeight);
                // small positional tweak to avoid immediate collision
                position.Y -= 5F;

                if (IsInWater && IsHeadUnderwater)
                {
                    velocity.Y = -CurrentJumpVelocity * 0.7f; // Reduced jump strength in water (swimming up)
                }
                else
                {
                    velocity.Y = -CurrentJumpVelocity;
                }

                hasJumped = true;
                _canCutJump = !IsInWater;
                IsOnSolidBlock = false;
                bool wasClimbing = IsClimbing;
                IsClimbing = false;
                _jumpedOffRope = wasClimbing;

                // Only when taking off. In the air Update stops the player at ceilings, and the nudge down
                // would push the feet into the floor of a tunnel entered while jumping
                if (!InputHelper.HandleJump(player, map) || IsCeilingInTheWay(map, standing, (int)position.Y))
                {
                    // no room to jump: cancel upward motion and nudge down
                    velocity.Y = 0f;
                    position.Y += 5F;
                    hasJumped = false;
                    _canCutJump = false;
                    IsClimbing = wasClimbing;
                    _jumpedOffRope = false;
                }
                // One that is still on its way can hold on during the jump
                else if (Hook.IsHolding) Hook.Release();
            }
            // Reset jump flag if space is released while in water to allow repeated swim strokes
            if (IsInWater && keyboardState.IsKeyUp(Keys.Space))
            {
                hasJumped = false;
            }
        }
    }
}