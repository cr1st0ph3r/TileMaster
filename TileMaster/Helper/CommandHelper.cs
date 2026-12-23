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

        /// <summary>Finds an item by its id or its name, in any case and with or without spaces. Null if there is none.</summary>
        public static Item FindItem(string text, IReadOnlyList<Item> items)
        {
            if (int.TryParse(text, out int id)) return items.FirstOrDefault(i => i.Id == id);

            string name = text.Replace(" ", "");
            return items.FirstOrDefault(i => i.Name.Replace(" ", "").Equals(name, StringComparison.OrdinalIgnoreCase));
        }
    }
}
