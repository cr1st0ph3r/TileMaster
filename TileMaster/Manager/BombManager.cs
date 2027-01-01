using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Map;
using TileMaster.Model;

namespace TileMaster.Manager
{
    /// <summary>The bombs and glowsticks that were thrown, the boulders of traps, and what explodes. They are not saved.</summary>
    public class BombManager
    {
        /// <summary>In pixels per second. Gets about 15 tiles far on flat ground.</summary>
        private const float ThrowSpeed = 500f;
        /// <summary>How fast a blast at full force throws the player and mobs away, in pixels per second.</summary>
        private const float KnockbackSpeed = 450f;

        /// <summary>How fast a boulder pushes away who it hits, in pixels per second.</summary>
        private const float BoulderKnockback = 250f;

        /// <summary>What an explosive trap does to those it doesn't kill, see <see cref="IsDeadlyTo"/>. Stronger than a bomb, because it is hidden behind a block, but dungeon brick withstands it too.</summary>
        public static readonly Explosive TrapExplosive = new Explosive { Power = 170, Damage = 90, MiningPower = 40 };

        private readonly Map.Map _map;
        private readonly Player _player;
        private readonly IReadOnlyList<Mob> _mobs;
        private readonly List<Throwable> _thrown = new List<Throwable>();

        public IReadOnlyList<Throwable> Thrown => _thrown;

        /// <summary>Decides how much traps hurt the player. Bombs always hurt the same.</summary>
        public Difficulty Difficulty { get; set; } = Difficulty.Normal;

        /// <summary>Raised when a boulder breaks, with where, in world pixels.</summary>
        public event Action<Vector2> Crumbled;

        /// <summary>Raised by each bomb that goes off, with where, in world pixels, and what it was.</summary>
        public event Action<Vector2, Explosive> Exploded;

        /// <param name="mobs">Those that can be hurt. The list can change afterwards.</param>
        public BombManager(Map.Map map, Player player, IReadOnlyList<Mob> mobs)
        {
            _map = map;
            _player = player;
            _mobs = mobs;
        }

        /// <summary>Throws a bomb or a glowstick from the player towards a place, in world pixels. Uses up nothing.</summary>
        public void Throw(Item item, Vector2 target)
        {
            Vector2 start = GetCenter(_player);
            Vector2 direction = target - start;
            // To the right if the target is the player
            if (direction != Vector2.Zero) direction.Normalize();
            else direction = new Vector2(1, 0);
            Vector2 velocity = direction * ThrowSpeed;
            _thrown.Add(item.Glow != null ? new Glowstick(item, start, velocity) : new Bomb(item, start, velocity));
        }

        /// <summary>Drops the boulder of a trap, which then rolls towards the player.</summary>
        /// <param name="center">In world pixels.</param>
        public void DropBoulder(Vector2 center) =>
            _thrown.Add(new Boulder(Global.ReferenceItems[(int)Items.Boulder], center, GetCenter(_player).X < center.X ? -1 : 1));

        /// <summary>Lets an explosive trap go off. Its tile must be empty, or it would take most of the force.</summary>
        public void ExplodeTrap(Point trap) => Explode((trap.ToVector2() + new Vector2(0.5f)) * Global.TileSize, TrapExplosive, isTrap: true);

        private void HitWithBoulder(Boulder boulder)
        {
            int damage = WiringManager.GetBoulderDamage(_map.GetLayer((int)boulder.Center.Y / Global.TileSize));
            foreach (var entity in _mobs.Prepend<Entity.Entity>(_player).ToList())
            {
                if (!boulder.TryHit(entity)) continue;
                var away = new Vector2(GetCenter(entity).X < boulder.Center.X ? -1f : 1f, -0.4f);
                HurtByTrap(entity, damage, Vector2.Normalize(away) * BoulderKnockback);
            }
        }

        /// <summary>The difficulty only counts for the player, who on peaceful isn't hurt at all.</summary>
        private void HurtByTrap(Entity.Entity entity, int damage, Vector2 knockback)
        {
            if (entity is Mob mob)
            {
                mob.TakeTrapDamage(damage, knockback);
                return;
            }
            damage = DifficultyRules.Of(Difficulty).GetDamage(damage);
            if (damage > 0) entity.TakeDamage(damage, knockback);
        }

        public void Update(GameTime step)
        {
            for (int i = _thrown.Count - 1; i >= 0; i--)
            {
                var thrown = _thrown[i];
                thrown.Update(step, _map);
                if (thrown is Boulder boulder) HitWithBoulder(boulder);
                if (!thrown.IsSpent) continue;

                _thrown.RemoveAt(i);
                if (thrown is Bomb) Explode(thrown.Center, thrown.Item.Explosive);
                else if (thrown is Boulder) Crumbled?.Invoke(thrown.Center);
            }
        }

        private void Explode(Vector2 center, Explosive explosive, bool isTrap = false)
        {
            if (explosive.Creates != null)
            {
                _map.Fill(center, explosive);
            }
            else
            {
                // Before the blocks are gone, which protect those behind them
                Hurt(_player, center, explosive, isTrap);
                foreach (var mob in _mobs.ToList()) Hurt(mob, center, explosive, isTrap);
                _map.Explode(center, explosive);
            }
            Exploded?.Invoke(center, explosive);
        }

        private void Hurt(Entity.Entity entity, Vector2 center, Explosive explosive, bool isTrap)
        {
            if (entity.Health <= 0) return;

            Vector2 target = GetCenter(entity);
            float strength = Blast.GetForce(_map, center, target, explosive.Power) / explosive.Power;
            if (strength <= 0f) return;

            Vector2 direction = target - center;
            if (direction != Vector2.Zero) direction.Normalize();
            direction.Y -= 0.4f; // a bit upwards, off the ground
            direction.Normalize();
            int damage = Math.Max(1, (int)MathF.Round(explosive.Damage * strength));
            Vector2 knockback = direction * KnockbackSpeed * strength;
            if (!isTrap) entity.TakeDamage(damage, knockback);
            else if (!IsDeadlyTo(entity)) HurtByTrap(entity, damage, knockback);
            else if (entity is Mob mob) mob.TakeTrapDamage(mob.Health + mob.Defense, knockback);
            else _player.TakeDeadlyBlow(knockback);
        }

        /// <summary>
        /// Whether an explosive trap kills who it gets to, however weak the blast is there. Only bosses and who wears a set with
        /// <see cref="ItemSet.BlastProof"/> get away with the damage, and on peaceful the player isn't hurt.
        /// </summary>
        private bool IsDeadlyTo(Entity.Entity entity) =>
            entity is Mob mob ? !mob.IsBoss : !_player.IsBlastProof && DifficultyRules.Of(Difficulty).Damage > 0f;

        private static Vector2 GetCenter(Entity.Entity entity)
        {
            Rectangle bounds = entity.GetRectangle();
            return entity.GetPosition() + new Vector2(bounds.Width / 2f, bounds.Height / 2f);
        }

        /// <summary>The lights of the wicks and the glowsticks.</summary>
        public IEnumerable<LightSource> GetLights() => _thrown.Select(thrown => thrown.GetLight()).OfType<LightSource>();

        public void Draw(SpriteBatch spriteBatch, Func<Entity.Entity, Color> getLight)
        {
            foreach (var thrown in _thrown) thrown.Draw(spriteBatch, getLight(thrown));
        }
    }
}
