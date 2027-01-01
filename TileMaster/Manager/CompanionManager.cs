using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using TileMaster.Entity;

namespace TileMaster.Manager
{
    /// <summary>
    /// Owns the companions that are with the player. Which ones follows from <see cref="Player.Companions"/>, which is what is saved.
    /// They are apart from the mobs of <see cref="MobManager"/>, so neither weapons nor traps, limits or the end of a fight affect them.
    /// </summary>
    public class CompanionManager
    {
        private readonly Map.Map _map;
        private readonly Player _player;
        private readonly ContentManager _content;
        private readonly Random _random;
        private readonly List<Companion> _companions = new List<Companion>();

        public IReadOnlyList<Companion> Companions => _companions;

        /// <param name="content">Where the sprites are loaded from, or null to run without graphics.</param>
        public CompanionManager(Map.Map map, Player player, ContentManager content, Random random = null)
        {
            _map = map;
            _player = player;
            _content = content;
            _random = random ?? new Random();
        }

        /// <param name="mobs">Those that they can attack.</param>
        public void Update(GameTime gameTime, IReadOnlyList<Mob> mobs)
        {
            _companions.RemoveAll(companion => !_player.Companions.Contains(companion.CalledBy));
            foreach (var item in _player.Companions)
            {
                if (_companions.Exists(companion => companion.CalledBy == item)) continue;

                var reference = Global.ReferenceMobs.Find(mob => mob.Name == item.Companion);
                _companions.Add(new Companion(item, reference, _content, _player.GetRectangle().Center.ToVector2()));
            }
            foreach (var companion in _companions) companion.Update(gameTime, _map, _player, mobs, _random);
        }

        public void Draw(SpriteBatch spriteBatch, Func<Entity.Entity, Color> getLight)
        {
            foreach (var companion in _companions) companion.Draw(spriteBatch, getLight(companion));
        }
    }
}
