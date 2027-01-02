using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Model;

namespace TileMaster.Manager
{
    /// <summary>The arrows, spells, snowballs and the like that are flying, or stuck in a block.</summary>
    public class ProjectileManager
    {
        /// <summary>Pixels per second for each point of <see cref="Item.RangedVelocity"/>.</summary>
        private const float VelocityScale = 100f;
        /// <summary>How far they get with weapons that don't say it, in pixels.</summary>
        private const float DefaultDistance = 2000f;

        /// <summary>How far the darts of the traps get, in tiles, and how fast they are, in pixels per second.</summary>
        private const int DartDistance = 40;
        private const float DartSpeed = 420f;
        private const float DartKnockback = 1f;

        private readonly Map.Map _map;
        private readonly Player _player;
        private readonly IReadOnlyList<Mob> _mobs;
        private readonly List<Projectile> _projectiles = new List<Projectile>();

        public IReadOnlyList<Projectile> Projectiles => _projectiles;

        /// <summary>Decides how much traps hurt the player. Mobs have their own.</summary>
        public Difficulty Difficulty { get; set; } = Difficulty.Normal;

        /// <summary>The player shot this weapon, or cast the spell of this book. Not raised for what mobs throw.</summary>
        public event Action<Item> Shot;
        /// <summary>One of them hit a block, a mob or the player.</summary>
        public event Action<Projectile> Hit;
        /// <summary>One of them moved in this step: where its middle was before, and where it is now, in world pixels. Also raised for the step in which it hits something.</summary>
        public event Action<Projectile, Vector2, Vector2> Moved;

        /// <param name="mobs">Those that can be hit. The list can change afterwards.</param>
        public ProjectileManager(Map.Map map, Player player, IReadOnlyList<Mob> mobs)
        {
            _map = map;
            _player = player;
            _mobs = mobs;
        }

        /// <summary>Shoots from the player towards a place, in pixels. Uses up nothing.</summary>
        /// <param name="ammo">Null for weapons that need none. Their own texture is then what flies.</param>
        /// <param name="enchantment">That of the weapon, or null.</param>
        public void Shoot(Item weapon, Item ammo, Vector2 target, Enchantment? enchantment = null) => Launch(weapon, ammo ?? weapon, target, weapon.WeaponDamage + (ammo?.WeaponDamage ?? 0),
            weapon.WeaponKnockback + (ammo?.WeaponKnockback ?? 0), CombatStyle.Ranged, _player.GetAttackBonuses(weapon, ammo, enchantment));

        /// <summary>Casts the spell of a book from the player towards a place, in pixels. Uses up nothing.</summary>
        /// <param name="enchantment">That of the book, or null.</param>
        public void Cast(Item book, Vector2 target, Enchantment? enchantment = null) =>
            Launch(book, book, target, book.WeaponDamage, book.WeaponKnockback, CombatStyle.Magic, _player.GetAttackBonuses(book, enchantment: enchantment));

        /// <param name="flying">What is seen in flight, and whose trail and debuff it has. Those of the weapon count too.</param>
        private void Launch(Item weapon, Item flying, Vector2 target, int damage, int knockback, CombatStyle style, Bonuses bonuses)
        {
            Rectangle bounds = _player.GetRectangle();
            Vector2 start = _player.GetPosition() + new Vector2(bounds.Width / 2f, bounds.Height / 2f);
            Vector2 direction = target - start;
            // To the right if the target is the player
            if (direction != Vector2.Zero) direction.Normalize();
            else direction = new Vector2(1, 0);

            float maxDistance = weapon.RangedDistance * Global.TileSize;
            if (maxDistance <= 0) maxDistance = DefaultDistance;

            Add(new Projectile(flying, start, direction * weapon.RangedVelocity * VelocityScale, maxDistance, damage, knockback)
                { Weapon = weapon, Shooter = _player, Targets = _mobs, Style = style, Bonuses = bonuses });
            Shot?.Invoke(weapon);
        }

        /// <summary>
        /// Shoots a dart from a trap, which hurts whoever is in the way: mobs, and the player except on peaceful. That of a
        /// <see cref="TileType.PiercingDartTrap"/> goes on through them.
        /// </summary>
        /// <param name="trap">The tile of the trap.</param>
        /// <param name="direction">To one of its four sides, whose tile must be open.</param>
        public void ShootDart(Point trap, Point direction)
        {
            var dart = Global.ReferenceItems[(int)Items.Dart];
            bool pierces = _map.GetTileAt(trap.X, trap.Y)?.TileId == (int)TileType.PiercingDartTrap;
            int damage = WiringManager.GetDartDamage(_map.GetLayer(trap.Y), pierces);
            int playerDamage = DifficultyRules.Of(Difficulty).GetDamage(damage);
            // The hitbox starts in the middle of the open tile, and its position is its corner
            var start = ((trap + direction).ToVector2() + new Vector2(0.5f)) * Global.TileSize - new Vector2(2f);
            Add(new Projectile(dart, start, direction.ToVector2() * DartSpeed, DartDistance * Global.TileSize, damage, DartKnockback)
                { Targets = _mobs, TargetPlayer = playerDamage > 0 ? _player : null, PlayerDamage = playerDamage, IsFromTrap = true, Pierces = pierces });
        }

        /// <summary>Adds one that is already flying, like those thrown by mobs.</summary>
        public void Add(Projectile projectile)
        {
            projectile.Hit += () => Hit?.Invoke(projectile);
            _projectiles.Add(projectile);
        }

        public void Update(GameTime step)
        {
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                var projectile = _projectiles[i];
                Vector2 before = projectile.GetRectangle().Center.ToVector2();
                projectile.Update(step, _map);
                Vector2 now = projectile.GetRectangle().Center.ToVector2();
                if (now != before) Moved?.Invoke(projectile, before, now);
                if (projectile.CanBeCollected(_player, _map))
                {
                    _map.pickups.Spawn(projectile.GetRectangle().Center.ToVector2(), projectile.AmmunitionItem, 1, _player);
                    projectile.IsActive = false;
                }
                if (!projectile.IsActive) _projectiles.RemoveAt(i);
            }
        }

        /// <summary>The lights of the burning ones.</summary>
        public List<LightSource> GetLights()
        {
            var lights = new List<LightSource>();
            foreach (var projectile in _projectiles)
            {
                if (projectile.GetLight() is LightSource light) lights.Add(light);
            }
            return lights;
        }

        public void Draw(SpriteBatch spriteBatch, Func<Entity.Entity, Color> getLight)
        {
            foreach (var projectile in _projectiles) projectile.Draw(spriteBatch, getLight(projectile));
        }
    }
}
