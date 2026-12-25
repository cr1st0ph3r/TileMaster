using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework.Graphics;
using Myra;
using Myra.Graphics2D.TextureAtlases;
using TileMaster.Entity;

namespace TileMaster.UI
{
    /// <summary>Loads the icons of the items, each file only once.</summary>
    public static class ItemIcons
    {
        private static readonly Dictionary<string, TextureRegion> _icons = new Dictionary<string, TextureRegion>();

        public static TextureRegion Get(Item item) => Get(item.UIIcon);

        /// <param name="name">Name of the file, without extension.</param>
        public static TextureRegion Get(string name)
        {
            if (!_icons.TryGetValue(name, out var icon))
            {
                // Sprites are drawn with premultiplied alpha. Without it (as Myra's own loader does), the color that
                // drawing programs leave in transparent pixels shows up as a box behind the icon
                string path = Path.Combine(AppContext.BaseDirectory, Global.UIIconsLocation, name + ".png");
                var texture = Texture2D.FromFile(MyraEnvironment.GraphicsDevice, path, DefaultColorProcessors.PremultiplyAlpha);
                icon = new TextureRegion(texture);
                _icons.Add(name, icon);
            }
            return icon;
        }
    }
}