using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Xna.Framework;
using TileMaster.Entity;

namespace TileMaster.Helper
{
    /// <summary>Reads the arguments of the commands typed in the debug window.</summary>
    public static class CommandHelper
    {
        /// <summary>Reads a tile position: "(x,y)", or "cursor", "cur" or "c" for the tile under the cursor.</summary>
        public static bool TryParseCoordinates(string text, Point cursor, out Point coordinates)
        {
            coordinates = cursor;
            if (text == "cursor" || text == "cur" || text == "c") return true;

            var match = Regex.Match(text, @"\((\d+),(\d+)\)");
            coordinates = Point.Zero;
            if (!match.Success || !int.TryParse(match.Groups[1].Value, out int x) || !int.TryParse(match.Groups[2].Value, out int y)) return false;

            coordinates = new Point(x, y);
            return true;
        }

        /// <summary>
        /// Reads what follows the name or id of something to add: an amount and a position, in any order. Both are optional.
        /// The name can have spaces, so they are looked for from the end.
        /// </summary>
        /// <param name="amount">Null if there is none.</param>
        /// <param name="position">Null if there is none.</param>
        /// <returns>False if there is no name, or the amount is less than 1.</returns>
        public static bool TryParseAddArguments(string[] parts, Point cursor, out string name, out int? amount, out Point? position)
        {
            amount = null;
            position = null;
            int end = parts.Length;
            // The first part is always the name, because it can be a number: the id
            for (; end > 1; end--)
            {
                if (amount == null && int.TryParse(parts[end - 1], out int number)) amount = number;
                else if (position == null && TryParseCoordinates(parts[end - 1], cursor, out Point coordinates)) position = coordinates;
                else break;
            }
            name = string.Join(' ', parts.Take(end));
            return name.Length > 0 && !(amount < 1);
        }

        /// <summary>Finds an item by its id or its name, in any case and with or without spaces. Null if there is none.</summary>
        public static Item FindItem(string text, IReadOnlyList<Item> items)
        {
            if (int.TryParse(text, out int id)) return items.FirstOrDefault(i => i.Id == id);

            string name = text.Replace(" ", "");
            return items.FirstOrDefault(i => i.Name.Replace(" ", "").Equals(name, StringComparison.OrdinalIgnoreCase));
        }
    }
}
