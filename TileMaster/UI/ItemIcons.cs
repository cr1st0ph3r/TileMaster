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

        public static TextureRegion Get(Item item)
        {
            if (!_icons.TryGetValue(item.UIIcon, out var icon))
            {
                // Sprites are drawn with premultiplied alpha. Without it (as Myra's own loader does), the color that
                // drawing programs leave in transparent pixels shows up as a box behind the icon
                string path = Path.Combine(AppContext.BaseDirectory, Global.UIIconsLocation, item.UIIcon + ".png");
                var texture = Texture2D.FromFile(MyraEnvironment.GraphicsDevice, path, DefaultColorProcessors.PremultiplyAlpha);
                icon = new TextureRegion(texture);
                _icons.Add(item.UIIcon, icon);
            }
            return icon;
        }
    }
}