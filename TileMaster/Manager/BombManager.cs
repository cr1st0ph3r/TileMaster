using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Map;
using TileMaster.Model;

namespace TileMaster.Manager
{
    /// <summary>The bombs and glowsticks that were thrown, and what bombs do when they go off. They are not saved.</summary>
    public class BombManager
    {
        /// <summary>In pixels per second. Gets about 15 tiles far on flat ground.</summary>
        private const float ThrowSpeed = 500f;
        /// <summary>How fast a blast at full force throws the player and mobs away, in pixels per second.</summary>
        private const float KnockbackSpeed = 450f;

        private readonly Map.Map _map;
        private readonly Player _player;
        private readonly IReadOnlyList<Mob> _mobs;
        private readonly List<Throwable> _thrown = new List<Throwable>();

        public IReadOnlyList<Throwable> Thrown => _thrown;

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

        public void Update(GameTime step)
        {
            for (int i = _thrown.Count - 1; i >= 0; i--)
            {
                var thrown = _thrown[i];
                thrown.Update(step, _map);
                if (!thrown.IsSpent) continue;

                _thrown.RemoveAt(i);
                if (thrown is Bomb) Explode(thrown.Center, thrown.Item.Explosive);
            }
        }

        private void Explode(Vector2 center, Explosive explosive)
        {
            if (explosive.Creates != null)
            {
                _map.Fill(center, explosive);
            }
            else
            {
                // Before the blocks are gone, which protect those behind them
                Hurt(_player, center, explosive);
                foreach (var mob in _mobs.ToList()) Hurt(mob, center, explosive);
                _map.Explode(center, explosive);
            }
            Exploded?.Invoke(center, explosive);
        }

        private void Hurt(Entity.Entity entity, Vector2 center, Explosive explosive)
        {
            if (entity.Health <= 0) return;

            Vector2 target = GetCenter(entity);
            float strength = Blast.GetForce(_map, center, target, explosive.Power) / explosive.Power;
            if (strength <= 0f) return;

            Vector2 direction = target - center;
            if (direction != Vector2.Zero) direction.Normalize();
            direction.Y -= 0.4f; // a bit upwards, off the ground
            direction.Normalize();
            entity.TakeDamage(Math.Max(1, (int)MathF.Round(explosive.Damage * strength)), direction * KnockbackSpeed * strength);
        }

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
