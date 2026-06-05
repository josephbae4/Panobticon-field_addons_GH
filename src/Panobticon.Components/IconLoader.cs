using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;

namespace Panobticon.Components
{
    /// <summary>
    /// Loads component icons from embedded PNG resources.
    /// Each PNG lives in Resources/&lt;Name&gt;.png and is embedded at build time
    /// with the logical name "Panobticon.Components.Resources.&lt;Name&gt;.png".
    /// Bitmaps are cached so repeated Icon access is cheap.
    /// </summary>
    internal static class IconLoader
    {
        private const string Prefix = "Panobticon.Components.Resources.";
        private static readonly Dictionary<string, Bitmap> Cache =
            new Dictionary<string, Bitmap>();

        /// <summary>
        /// Returns the icon bitmap for the given base name (e.g. "PowerAnalyst"),
        /// or null if the resource is missing (so the component still loads).
        /// </summary>
        public static Bitmap Get(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (Cache.TryGetValue(name, out var cached)) return cached;

            try
            {
                var asm = Assembly.GetExecutingAssembly();
                using (var stream = asm.GetManifestResourceStream(Prefix + name + ".png"))
                {
                    if (stream == null)
                    {
                        Cache[name] = null;
                        return null;
                    }
                    var bmp = new Bitmap(stream);
                    Cache[name] = bmp;
                    return bmp;
                }
            }
            catch
            {
                // Never let an icon problem break component loading.
                Cache[name] = null;
                return null;
            }
        }
    }
}
