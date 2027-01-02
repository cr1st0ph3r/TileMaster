using Microsoft.Xna.Framework;
using System;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Helper;
using TileMaster.Model;

namespace TileMaster.Manager
{
    /// <summary>Runs the commands typed in the game, like "add item stone 5". The answers are told through <see cref="Map.Map.Notified"/>.</summary>
    public class CommandManager
    {
        private readonly Map.Map _map;
        private readonly Player _player;
        private readonly MobManager _mobs;

        public CommandManager(Map.Map map, Player player, MobManager mobs)
        {
            _map = map;
            _player = player;
            _mobs = mobs;
        }

        /// <param name="cursor">The tile under the cursor, for the commands that say "cur" instead of a position.</param>
        public void Run(string command, Point cursor)
        {
            var commandParts = command.ToLower().Split(' ');
            if (commandParts[0] == "add") ProcessAdd(commandParts.Skip(1).ToArray(), cursor);
            if (commandParts[0] == "set") ProcessSet(commandParts.Skip(1).ToArray(), cursor);
        }

        private void ProcessAdd(string[] commandParts, Point cursor)
        {
            if (commandParts.Length < 2)
            {
                _map.Notify("Usage: add <entity>", Color.Red);
                return;
            }

            if (commandParts[0] == "tile")
            {
                AddTile(commandParts.Skip(1).ToArray(), cursor);
            }
            else if (commandParts[0] == "item")
            {
                AddItem(commandParts.Skip(1).ToArray(), cursor);
            }
            else if (commandParts[0] == "mob")
            {
                AddMob(commandParts.Skip(1).ToArray(), cursor);
            }
        }
        private void ProcessSet(string[] commandParts, Point cursor)
        {
            if (commandParts.Length < 2)
            {
                _map.Notify("Usage: set <tile|time|weather|event|level|fishing|alchemy|blacksmithing|jewelcrafting|cooking|defeated> <value>", Color.Red);
                return;
            }

            if (commandParts[0] == "tile")
            {
                AddTile(commandParts.Skip(1).ToArray(), cursor);
            }
            else if (commandParts[0] == "time")
            {
                if (DayNightCycle.TryParseTime(commandParts[1], out float timeOfDay))
                {
                    _map.dayNight.TimeOfDay = timeOfDay;
                    _map.Notify($"Time set to {_map.dayNight}", Color.Green);
                }
                else
                {
                    _map.Notify("Usage: set time <dawn|day|noon|dusk|night|midnight|hh:mm>", Color.Red);
                }
            }
            else if (commandParts[0] == "level")
            {
                if (int.TryParse(commandParts[1], out int level) && level >= 1 && level <= LevelRules.MaxLevel)
                {
                    _player.RestoreLevel(level);
                    _map.Notify($"Level set to {level}", Color.Green);
                }
                else
                {
                    _map.Notify($"Usage: set level <1 to {LevelRules.MaxLevel}>", Color.Red);
                }
            }
            else if (Enum.TryParse(commandParts[0], ignoreCase: true, out SkillTree tree) && Enum.IsDefined(tree) && PracticeRules.IsSecondary(tree))
            {
                if (int.TryParse(commandParts[1], out int level) && level >= 1 && level <= PracticeRules.MaxLevel)
                {
                    _player.RestorePractice(tree, level);
                    _map.Notify($"{tree} level set to {level}", Color.Green);
                }
                else
                {
                    _map.Notify($"Usage: set {tree.ToString().ToLowerInvariant()} <1 to {PracticeRules.MaxLevel}>", Color.Red);
                }
            }
            else if (commandParts[0] == "defeated")
            {
                SetDefeated(commandParts.Skip(1).ToArray());
            }
            else if (commandParts[0] == "event")
            {
                SetEvent(commandParts[1]);
            }
            else if (commandParts[0] == "weather")
            {
                if (Enum.TryParse(commandParts[1], ignoreCase: true, out Weather weather) && Enum.IsDefined(weather))
                {
                    _map.weather.Set(weather);
                    _map.Notify($"Weather set to {weather}" + (_map.weather.Local != weather ? ", but it never rains here" : ""), Color.Green);
                }
                else
                {
                    _map.Notify("Usage: set weather <sunny|overcast|rainy|foggyrain>", Color.Red);
                }
            }
        }

        /// <summary>"set event nightmare" or "set event none". The start and the end are told by the event itself.</summary>
        private void SetEvent(string name)
        {
            if (!Enum.TryParse(name, ignoreCase: true, out WorldEvent worldEvent) || !Enum.IsDefined(worldEvent))
            {
                _map.Notify($"Usage: set event <{string.Join("|", Enum.GetNames<WorldEvent>()).ToLowerInvariant()}>", Color.Red);
            }
            else if (worldEvent == WorldEvent.None) _map.events.End();
            else if (!_map.events.Start(worldEvent)) _map.Notify("Events only happen at night. Use set time night first", Color.Red);
        }

        /// <summary>"set defeated 2 50" or "set defeated all 50": changes how many mobs of a kind the player defeated.</summary>
        private void SetDefeated(string[] commandParts)
        {
            int mobId = -1;
            bool isAll = commandParts[0] == "all";
            if (commandParts.Length != 2 || !int.TryParse(commandParts[1], out int defeats) || defeats < 0
                || !isAll && (!int.TryParse(commandParts[0], out mobId) || Global.ReferenceMobs.All(mob => mob.Id != mobId)))
            {
                _map.Notify("Usage: set defeated <mob id|all> <amount>", Color.Red);
                return;
            }

            foreach (var mob in Global.ReferenceMobs.Where(mob => isAll || mob.Id == mobId))
            {
                // None is the same as never having met it
                if (defeats == 0) _player.Records.Defeated.Remove(mob.Id);
                else _player.Records.Defeated[mob.Id] = defeats;
            }
            _map.Notify($"Defeated set to {defeats}", Color.Green);
        }

        private void AddTile(string[] commandParts, Point cursor)
        {
            if (commandParts.Length < 2)
            {
                _map.Notify("Usage: add tile <tileId> (<x>,<y>)", Color.Red);
                return;
            }
            try
            {
                int tileId = int.Parse(commandParts[0]);
                CommandHelper.TryParseCoordinates(commandParts[1], cursor, out Point position);
                var testTile = _map.GetTileAt(position.X, position.Y);
                _map.SetTile(testTile.ChunkId, testTile.GlobalId, tileId);
                _map.Notify($"Added tile {tileId} at block {testTile.GlobalId} on chunk {testTile.ChunkId}", Color.Green);
            }
            catch (Exception ex)
            {
                _map.Notify("Error adding tile: " + ex.Message, Color.Red);
            }
        }

        private void AddItem(string[] commandParts, Point cursor)
        {
            if (!CommandHelper.TryParseAddArguments(commandParts, cursor, out string name, out int? amount, out Point? target))
            {
                _map.Notify("Usage: add item <name|id> [amount] or add item <name|id> <(x,y)|cur>", Color.Red);
                return;
            }

            var item = CommandHelper.FindItem(name, Global.ReferenceItems);
            if (item == null)
            {
                _map.Notify($"There is no item named \"{name}\"", Color.Red);
                return;
            }
            // Only one fits in a tile. Several, and what can't be placed, like tools and materials, go to the player instead
            if (!item.IsPlaceable || amount != null || target is not Point position)
            {
                int wanted = amount ?? 1;
                int added = wanted - _player.AddItem(item, wanted);
                if (added > 0) _map.Notify($"Added {added} {item.Name} to the inventory", Color.Green);
                if (added < wanted) _map.Notify($"There is no room for {wanted - added} {item.Name} in the inventory", Color.Red);
                return;
            }

            var tile = _map.GetTileAt(position.X, position.Y);
            if (tile == null)
            {
                _map.Notify($"({position.X},{position.Y}) is outside the loaded map", Color.Red);
                return;
            }

            bool placed = item.IsTile
                ? _map.PlaceTile(tile.ChunkId, tile.GlobalId, item.TileId)
                : _map.PlaceItem(tile.ChunkId, tile.GlobalId, item); // says why when it can't
            if (placed)
            {
                _map.tileShadeMgr.MarkDirty();
                _map.Notify($"Added {item.Name} at ({position.X},{position.Y})", Color.Green);
            }
            else if (item.IsTile)
            {
                _map.Notify($"{item.Name} can't be placed at ({position.X},{position.Y})", Color.Red);
            }
        }

        /// <summary>The most mobs that one command adds, so that a typo doesn't freeze the game.</summary>
        private const int MaxAddedMobs = 50;

        private void AddMob(string[] commandParts, Point cursor)
        {
            // "add mob 2 cur item": always with the item it can carry
            bool? holdsItem = commandParts.Contains("item") ? true : null;
            // "add mob 14 cur roost": hanging from the block above, if it is one that can
            bool roosts = commandParts.Contains("roost");
            var arguments = commandParts.Where(part => part != "item" && part != "roost").ToArray();
            if (!CommandHelper.TryParseAddArguments(arguments, cursor, out string id, out int? amount, out Point? target)
                || target is not Point position || amount > MaxAddedMobs
                || !int.TryParse(id, out int mobId) || mobId < 0 || mobId >= Global.ReferenceMobs.Count)
            {
                _map.Notify($"Usage: add mob <id> [amount, up to {MaxAddedMobs}] <(x,y)|cur> [item] [roost]", Color.Red);
                return;
            }

            if (Global.ReferenceMobs[mobId].MobType == MobType.Companion)
            {
                _map.Notify($"A {Global.ReferenceMobs[mobId].Name} only comes with its item", Color.Red);
                return;
            }

            // Side by side, or they would move as one
            int count = amount ?? 1;
            for (int i = 0; i < count; i++)
            {
                var place = new Vector2(position.X - count / 2 + i, position.Y) * Global.TileSize;
                _mobs.Spawn(Global.ReferenceMobs[mobId], place, holdsItem, _mobs.PickLevel(Global.ReferenceMobs[mobId], place), roosts);
            }
        }
    }
}
