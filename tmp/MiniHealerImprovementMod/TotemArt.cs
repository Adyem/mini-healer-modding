using System;
using UnityEngine;

namespace MiniHealerImprovementMod
{
    internal static class TotemArt
    {
        internal const int Width = 48, Height = 64;
        private static readonly Color32 Ink = new Color32(23, 16, 33, 255);
        private static readonly Color32 Light = new Color32(255, 255, 218, 255);
        private static readonly Color32 Gold = new Color32(255, 189, 79, 255);
        private static readonly Color32 Wood = new Color32(163, 78, 46, 255);
        private static readonly Color32 Bark = new Color32(91, 43, 42, 255);

        // Top-down carvings. Each cell is two pixels, with a shared dark keyline.
        private static readonly string[][] Masks =
        {
            null,
            new[] { "      a      ", " aa  awa  aa ", " awa awa awa ", "  aadddddaa  ",
                    "   ggggggg   ", "  gbwwbwwbg  ", "  bbdbgbdbb  ", "   bgggggb   ",
                    "    bdddb    ", "   gboabog   ", "    baaab    ", "    boabb    ",
                    "   ggobogg   ", "  bbboobbbb  " },
            new[] { "      w      ", "     awa     ", "    awwaa    ", "    daaad    ",
                    " a   ddd   a ", " daagggggaad ", "  dwwbdwwdd  ", "   dadbdad   ",
                    "   bgggggb   ", "    dawwd    ", "   dwadbad   ", "    dbawd    ",
                    "   ggggggg   ", "   dbbbaad   " },
            new[] { " w         w ", " wg       gw ", "  wg  a  gw  ", "   ggawagg   ",
                    "  gwwwwwwwg  ", "  wbbbabbbw  ",
                    "   wawbwaw   ", "    wwbww    ",
                    "    gwwwg    ", "   aabobaa   ", "  adb gag bda ",
                    "    bawab    ", "    ggggg    ", "   bbbobbb   " },
            new[] { "  w       w  ", "  wa  a  aw  ", "   aawawaa   ", " a  ggggg  a ",
                    " awabooobawa ", "  dbwwbwwbd  ", "   ddbabdd   ", " aaagggggaaa ",
                    "  abboawbba  ", "   bbaabb    ", "    bawab    ", "    aabbb    ",
                    "   ggggggg   ", "  dbbbobbbd  " }
        };

        internal static void Draw(Color32[] pixels, Totem kind, double time, double flash)
        {
            Array.Clear(pixels, 0, pixels.Length);
            var bright = kind == Totem.HealingStream ? new Color32(135, 255, 110, 255) :
                kind == Totem.ManaTide ? new Color32(81, 194, 255, 255) :
                kind == Totem.SpiritLink ? new Color32(71, 255, 212, 255) : new Color32(255, 221, 54, 255);
            var dark = kind == Totem.HealingStream ? new Color32(29, 143, 84, 255) :
                kind == Totem.ManaTide ? new Color32(39, 81, 197, 255) :
                kind == Totem.SpiritLink ? new Color32(19, 135, 149, 255) : new Color32(171, 83, 29, 255);
            var glow = Math.Max(0, flash / .32);
            var top = 19 + (int)Math.Round(1.6 * Math.Sin(time * 4) - 3 * glow);
            void Dot(int x, int y, Color32 color)
            {
                if ((uint)x < Width && (uint)y < Height) pixels[(Height - 1 - y) * Width + x] = color;
            }
            void Box(int x, int y, int w, int h, Color32 color)
            {
                for (int j = 0; j < h; j++)
                    for (int i = 0; i < w; i++) Dot(x+i, y+j, color);
            }
            void Star(int x, int y, int r)
            {
                Box(x-r, y-1, r*2+2, 4, dark);
                Box(x-1, y-r, 4, r*2+2, dark);
                Box(x-r+1, y, r*2, 2, bright);
                Box(x, y-r+1, 2, r*2, bright);
                Box(x, y, 2, 2, Light);
            }

            // Breathing aura and the oval rune at the foot of the carving.
            for (int y = 0; y < 55; y++)
            for (int x = 0; x < Width; x++)
            {
                var dx = x - 23.5;
                var dy = y - top - 13;
                var alpha = (1 - (dx*dx + dy*dy) / 490) * (95 + 140 * glow);
                if (alpha > 0) Dot(x, y, new Color32(bright.r, bright.g, bright.b, (byte)alpha));
            }
            for (int i = 0; i < 100; i++)
            {
                var angle = i * Math.PI / 50;
                var x = 23 + (int)Math.Round(Math.Cos(angle) * (13 + 6 * glow));
                var y = 50 + (int)Math.Round(Math.Sin(angle) * 3);
                Box(x,y,2,2, (i + (int)(time * 32)) % 25 < 5 ? Light : bright);
            }
            var mask = Masks[(int)kind];
            for (int pass = 0; pass < 2; pass++)
            for (int row = 0; row < mask.Length; row++)
            for (int col = 0; col < mask[row].Length; col++)
            {
                var c = mask[row][col];
                if (c == ' ') continue;
                int x = 11 + 2 * col, y = top + 2 * row;
                if (pass == 0) Box(x-1,y-1,4,4,Ink);
                else
                {
                    var color = c == 'g' ? Gold : c == 'b' ? Bark : c == 'o' ? Wood :
                        c == 'd' ? dark : c == 'w' || glow > .7 ? Light : bright;
                    Box(x,y,2,2,color);
                }
            }

            switch (kind)
            {
                case Totem.HealingStream:
                    for (int i = 0; i < 3; i++)
                    {
                        var phase = (time * .65 + i / 3.0) % 1;
                        Star((i == 2 ? 23 : i == 0 ? 6 : 39) + (int)(2 * Math.Sin(phase * 7)),
                            (int)((i == 2 ? 17 : 40) * (1 - phase)) + 4, phase < .8 ? 3 : 1);
                    }
                    break;
                case Totem.ManaTide:
                    for (int i = 0; i < 42; i++)
                    {
                        var y = 44 + (int)((2 + glow * 3) * Math.Sin(i * .32 - time * 6));
                        Box(i+3,y,1,4,dark);
                        Box(i+3,y,1,2,bright);
                        if (y <= 43) Dot(i+3,y,Light);
                    }
                    for (int i = 0; i < 4; i++)
                    {
                        var y = 40 - (int)((time * 18 + i * 8) % 32);
                        var x = (i % 2 == 0 ? 6 : 38) + (int)(2 * Math.Cos(y * .3));
                        Box(x,y,4,4,bright);
                        Box(x+1,y+1,2,2,dark);
                        Dot(x,y,Light);
                    }
                    break;
                case Totem.SpiritLink:
                    for (int i = 0; i < 2; i++)
                    for (int j = 12; j >= 0; j--)
                    {
                        var angle = time * Math.PI + i * Math.PI - .08 * j;
                        var x = 22 + (int)(18 * Math.Cos(angle));
                        var y = 26 + (int)(10 * Math.Sin(2 * angle) + 4 * Math.Sin(angle));
                        Box(x,y,j < 4 ? 4 : 2,j < 4 ? 4 : 2,j > 6 ? dark : bright);
                        if (j == 0) Box(x+1,y+1,2,2,Light);
                    }
                    break;
                case Totem.Stormlash:
                    var frame = (int)(time * 12);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        int x = 23 + side * 9;
                        for (int j = 0; j < (glow > 0 ? 26 : 9); j++)
                        {
                            x += side * (j % 6 < 4 ? 1 : -1);
                            int y = top + j - (glow > 0 ? 1 : 8);
                            int jag = x + (int)(2 * Math.Sin(frame * 2 + j * .8));
                            Box(jag-1,y,4,2,bright);
                            Box(jag,y,2,1,Light);
                            if (glow > 0 && j == 13)
                                for (int k = 1; k < 8; k++) Box(jag-side*k,y+k,2,2,bright);
                        }
                    }
                    break;
            }
            Box(5,56,38,6,Ink);
            Box(7,58,34,2,Bark);
            Box(7,58,(int)Math.Ceiling(34 * (1 - time / TotemRules.Duration(kind))),2,bright);
        }
    }
}
