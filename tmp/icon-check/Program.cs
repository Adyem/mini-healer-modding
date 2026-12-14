using System;
using System.Collections.Generic;
using System.Linq;
using MiniHealerImprovementMod;
using UnityEngine;
var icons = new List<Sprite> { ShamanIcons.ClassIcon() };
icons.AddRange("WAVE CHAIN RIPTIDE EARTH STREAM TIDE LINK STORM".Split().Select(ShamanIcons.Spell));
for (int i=0;i<38;i++) icons.Add(ShamanIcons.Talent(i.ToString(),i));
foreach (var key in "Staff Wand Shield Helm Chest Gloves Ring Amulet".Split()) icons.Add(ShamanIcons.Equipment(key));
foreach (var key in new[] { ShamanGear.Reed, ShamanGear.Bell, ShamanGear.Foam, ShamanGear.Delta })
{
    icons.Add(ShamanIcons.Equipment(key));
    icons.Add(ShamanIcons.Equipment(key + ShamanGear.Divine));
}
var sets = icons.GroupBy(icon => String.Join(";",icon.texture.data)).ToList();
foreach(var group in sets.Where(g=>g.Count()>1)) Console.WriteLine(String.Join(",",group.Select(x=>x.name)));
Console.WriteLine($"{sets.Count} distinct pixel buffers for {icons.Count} icons");
if (sets.Count != 63 || icons.Any(i=>!i.texture.data.Any(p=>p.a>0))) Environment.Exit(1);
var frames = new HashSet<string>();
using (var output = args.Length == 1 ? System.IO.File.Create(args[0]) : System.IO.Stream.Null)
foreach (var kind in new[] { Totem.HealingStream, Totem.ManaTide, Totem.SpiritLink, Totem.Stormlash })
{
    var pixels = new Color32[TotemArt.Width * TotemArt.Height];
    for (int i = 0; i < 24; i++)
    {
        TotemArt.Draw(pixels, kind, i / 12.0, i < 12 ? 0 : .32 - (i-12) / 12.0);
        if (!frames.Add(string.Join(";",pixels.Skip(8 * TotemArt.Width))))
            throw new Exception("Repeated animation frame: " + kind);
        foreach (var p in pixels) output.Write(new byte[] {p.r,p.g,p.b,p.a});
    }
}
Console.WriteLine($"{frames.Count} distinct animated totem frames");
static class ShamanGear {
    public const string Reed="Reed", Bell="Bell", Foam="Foam", Delta="Delta", Divine="_DIVINE";
    public const string Staff="Staff", Wand="Wand", Shield="Shield", Helm="Helm", Chest="Chest",
        Gloves="Gloves", Ring="Ring", Amulet="Amulet";
}
namespace UnityEngine {
    public record struct Color32(byte r, byte g, byte b, byte a);
    public record struct Vector2(float x, float y);
    public record struct Rect(int x,int y,int w,int h);
    public enum TextureFormat { RGBA32 }
    public enum TextureWrapMode { Clamp }
    public enum FilterMode { Point }
    public class Texture2D {
        public Color32[] data;
        public string name;
        public FilterMode filterMode;
        public TextureWrapMode wrapMode;
        public Texture2D(int w,int h,TextureFormat f,bool mip) {}
        public void SetPixels32(Color32[] p)=>data=p;
        public void Apply(bool a,bool b) {}
    }
    public class Sprite {
        public Texture2D texture;
        public string name;
        public static Sprite Create(Texture2D t,Rect r,Vector2 v,int p)=>new Sprite{texture=t};
    }
}
