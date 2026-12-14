using System.Collections.Generic;
using UnityEngine;

namespace MiniHealerImprovementMod
{
    internal static class ShamanIcons
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static readonly Color32 Ink = new Color32(19, 24, 39, 255);
        private static readonly Color32 Bone = new Color32(255, 242, 188, 255);
        private static readonly Color32 Wood = new Color32(155, 83, 49, 255);
        private static readonly Color32[] Colors =
        {
            new Color32(42, 206, 166, 255), new Color32(60, 151, 246, 255),
            new Color32(255, 191, 55, 255), new Color32(193, 128, 77, 255),
            new Color32(119, 222, 95, 255), new Color32(81, 212, 243, 255)
        };

        // Each row is a nine-pixel silhouette, drawn from the top down.
        private static readonly int[][] Marks =
        {
            new[] { 0, 30, 121, 227, 198, 206, 255, 510, 0 }, // wave
            new[] { 14, 17, 21, 26, 16, 176, 336, 272, 224 }, // chain
            new[] { 60, 66, 153, 165, 181, 145, 78, 32, 28 }, // whirlpool
            new[] { 16, 124, 511, 471, 443, 254, 108, 56, 16 }, // stone shield
            new[] { 0, 56, 56, 254, 254, 254, 56, 56, 0 }, // stream
            new[] { 16, 16, 56, 56, 124, 238, 254, 124, 56 }, // tide
            new[] { 0, 198, 297, 273, 427, 198, 108, 56, 16 }, // spirits
            new[] { 12, 24, 56, 112, 254, 28, 56, 48, 96 }, // storm
            new[] { 273, 443, 254, 124, 341, 124, 40, 56, 16 } // crest
        };

        internal static Sprite ClassIcon() => Draw("SHAMAN", 8, 0, true, false);

        internal static Sprite Equipment(string key)
        {
            if (Cache.TryGetValue(key, out var cached)) return cached;
            string[] rows;
            int tone;
            var divine = key.EndsWith(ShamanGear.Divine, System.StringComparison.Ordinal);
            switch (divine ? key.Substring(0, key.Length - ShamanGear.Divine.Length) : key)
            {
                case ShamanGear.Reed:
                    tone = 4;
                    rows = new[] { "       +  *", "       ++*+", "      +**+ ", "    ++*#   ", "    **#++", "     # *", "    #", "   #", "  #", " *" };
                    break;
                case ShamanGear.Bell:
                    tone = 5;
                    rows = new[] { "#       #", " #     #", "  *   *", "   #*#", "   *+*", "  *+++*", "  *+++#", " *+++++#", "*********", "    +" };
                    break;
                case ShamanGear.Foam:
                    tone = 0;
                    rows = new[] { "    * *", "  * + + *", "  +*+*+*+", "  #+++++*", "*+*#**#+#", " +#++++#", "  **##**", "   ++++", "  *####*" };
                    break;
                case ShamanGear.Delta:
                    tone = 1;
                    rows = new[] { "    *", "   *+*", "  *+++*", " *++*++*", "#**###**#", "#       #", " #     #", "  *###*" };
                    break;
                case ShamanGear.Staff:
                    tone = 0;
                    rows = new[] { "         **", "        *++*", "       *+ +*", "       *  +*", "        **+", "       #*#", "      ##", "     ##", "    *#", "   ##", "  ##", " *#" };
                    break;
                case ShamanGear.Wand:
                    tone = 2;
                    rows = new[] { "         *", "       *+*", "      #++##", "      #*+#", "      *##", "     ##", "    *#", "   +#", "  ##", "  *" };
                    break;
                case ShamanGear.Shield:
                    tone = 3;
                    rows = new[] { "    **", "  **++**", "**++##++**", "*+#****#+*", "*+#*++*#+*", " #+#**#+#", " #++##++#", "  #+# +#", "   #++#", "    ##" };
                    break;
                case ShamanGear.Helm:
                    tone = 5;
                    rows = new[] { "*    *    *", "#*  *+*  *#", " #**+++**#", " #++***++#", "  *#+++#*", "  ## * ##", "  #  +  #" };
                    break;
                case ShamanGear.Chest:
                    tone = 1;
                    rows = new[] { " **     **", "*++*   *++*", "++#+* *+#++", "##+#*+*#+##", "  #++*++#", "  #++#++#", "  #*****#", "  #++#++#", " #+++#+++#", " #**###**#" };
                    break;
                case ShamanGear.Gloves:
                    tone = 4;
                    rows = new[] { "    * *", "  * + + *", "  + + + +", "* +++++++", " +++**++#", "  ++**++#", "   #+++#", "   *****", "   #+++#" };
                    break;
                case ShamanGear.Ring:
                    tone = 0;
                    rows = new[] { "   **", "  *++*", " **++**", "*  **  #", "*      #", "#      #", " #    #", "  ####" };
                    break;
                case ShamanGear.Amulet:
                    tone = 5;
                    rows = new[] { "*       *", "#       #", " #     #", "  *   *", "   #*#", "  *+++*", " #+*#++#", " #++#*+#", "  #+++#", "   #*#" };
                    break;
                default: throw new System.ArgumentException(key);
            }
            var pixels = new Color32[1024];
            var width = 0;
            foreach (var row in rows) width = System.Math.Max(width, row.Length);
            for (int pass = 0; pass <= 1; pass++)
                for (int y = 0; y < rows.Length; y++)
                    for (int x = 0; x < rows[y].Length; x++)
                    {
                        var symbol = rows[y][x];
                        if (symbol == ' ') continue;
                        var color = symbol == '*' ? Bone : symbol == '#' ? Wood : Colors[tone];
                        for (int i = pass - 1; i < 3 - pass; i++)
                            for (int j = pass - 1; j < 3 - pass; j++)
                                pixels[(15 + rows.Length - 2 * y - j) * 32 + 16 - width + 2 * x + i] =
                                    pass == 0 ? Ink : color;
                    }
            if (divine)
            {
                var gold = new Color32(255, 180, 39, 255);
                foreach (var center in new[] { 4 + 26 * 32, 27 + 5 * 32 })
                {
                    for (int i = -3; i <= 3; i++)
                        pixels[center + i] = pixels[center + i * 32] = gold;
                    pixels[center] = Bone;
                }
            }
            return Create(key, pixels);
        }

        internal static Sprite Spell(string key)
        {
            switch (key)
            {
                case "WAVE": return Draw(key, 0, 0, false, false);
                case "CHAIN": return Draw(key, 1, 4, false, false);
                case "RIPTIDE": return Draw(key, 2, 1, false, false);
                case "EARTH": return Draw(key, 3, 3, false, false);
                case "STREAM": return Draw(key, 4, 4, true, false);
                case "TIDE": return Draw(key, 5, 1, true, false);
                case "LINK": return Draw(key, 6, 0, true, false);
                case "STORM": return Draw(key, 7, 2, true, false);
                default: throw new System.ArgumentException(key);
            }
        }

        internal static Sprite Talent(string key, int index) =>
            Draw("TALENT_" + key, index % Marks.Length,
                (index / Marks.Length + index % Marks.Length) % Colors.Length, false, true);

        private static Sprite Draw(string key, int mark, int tone, bool pole, bool talent)
        {
            if (Cache.TryGetValue(key, out var existing)) return existing;
            var pixels = new Color32[32 * 32];
            void Box(int x, int y, int w, int h, Color32 color)
            {
                for (int j = y; j < y + h; j++)
                    for (int i = x; i < x + w; i++) pixels[(31 - j) * 32 + i] = color;
            }

            var color = Colors[tone];
            var shadow = new Color32((byte)(color.r / 2), (byte)(color.g / 2), (byte)(color.b / 2), 255);
            if (pole)
            {
                Box(12, 19, 8, 11, Ink);
                Box(14, 20, 4, 9, Wood);
                Box(10, 23, 12, 3, Ink);
                Box(11, 24, 10, 1, Bone);
                for (int i = 0; i < 3; i++)
                {
                    Box(1 + i * 2, 6 + i * 4, 30 - i * 4, 5, Ink);
                    Box(2 + i * 2, 7 + i * 4, 28 - i * 4, 2, Wood);
                }
            }
            if (talent)
            {
                for (int i = 0; i < 6; i++)
                {
                    Box(9 - i, 3 + i, 14 + i * 2, 26 - i * 2, Ink);
                    Box(10 - i, 4 + i, 12 + i * 2, 24 - i * 2, shadow);
                }
                Box(6, 7, 20, 18, Ink);
                Box(13, 27, 6, 1, Bone);
            }
            for (int pass = 0; pass < 2; pass++)
                for (int y = 0; y < 9; y++)
                    for (int x = 0; x < 9; x++)
                    {
                        if ((Marks[mark][y] & (256 >> x)) == 0) continue;
                        var left = 7 + x * 2;
                        var top = (pole ? 3 : 7) + y * 2;
                        if (pass == 0) Box(left - 1, top - 1, 4, 4, Ink);
                        else
                        {
                            Box(left, top, 2, 2, y > 6 ? shadow : color);
                            if (y == 0 || (Marks[mark][y - 1] & (256 >> x)) == 0)
                                Box(left, top, 2, 1, Bone);
                        }
                    }
            return Create(key, pixels);
        }

        private static Sprite Create(string key, Color32[] pixels)
        {
            var texture = new Texture2D(32, 32, TextureFormat.RGBA32, false)
            {
                name = key, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(.5f, .5f), 32);
            sprite.name = key;
            return Cache[key] = sprite;
        }
    }
}
