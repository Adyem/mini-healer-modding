$code=Get-Content $PSScriptRoot/TotemRules.cs -Raw
$ErrorActionPreference='Stop'
Add-Type -TypeDefinition ($code + @'

public class Check {
 public static void Run() {
  var t = new MiniHealerImprovementMod.TotemRules();
  foreach (MiniHealerImprovementMod.Totem k in Enum.GetValues(typeof(MiniHealerImprovementMod.Totem))) {
   foreach (int fps in new[]{1,30,60,144}) {
    int count=0;
    t.Place(k);
    for(int i=0;i<fps*21;i++) t.Advance(1f/fps, x=>count++);
    int expected = k == MiniHealerImprovementMod.Totem.HealingStream ? 10 :
        k == MiniHealerImprovementMod.Totem.ManaTide ? 5 :
        k == MiniHealerImprovementMod.Totem.SpiritLink ? 6 : 0;
    if(count != expected || t.Active != MiniHealerImprovementMod.Totem.None)
        throw new Exception(k + " at " + fps + " fps");
   }
  }
  foreach (MiniHealerImprovementMod.Totem kind in Enum.GetValues(typeof(MiniHealerImprovementMod.Totem))) {
    int count=0;
    t.Place(kind,20);
    t.Advance(30, x=>count++);
    int expected = kind == MiniHealerImprovementMod.Totem.HealingStream ? 12 :
        kind == MiniHealerImprovementMod.Totem.ManaTide || kind == MiniHealerImprovementMod.Totem.SpiritLink ? 6 : 0;
    if(count != expected) throw new Exception("Invalid accelerated pulse count for " + kind);
  }
  t.Place(MiniHealerImprovementMod.Totem.ManaTide);
  t.Advance(1.9f, x=> { throw new Exception("Early pulse"); });
  t.Place(MiniHealerImprovementMod.Totem.SpiritLink,35);
  int links=0;
  for(int second=1;second<=3;second++) {
    t.Advance(.875f, x=> { throw new Exception("Early link"); });
    t.Advance(.125f, x=> {
      if(x != MiniHealerImprovementMod.Totem.SpiritLink) throw new Exception("Wrong totem");
      links++;
    });
    if(links != second) throw new Exception("Wrong link cadence");
  }
  t.Place(MiniHealerImprovementMod.Totem.Stormlash);
  t.Advance(30, x=> { throw new Exception("Replaced totem pulsed"); });
  var rng = new Random(42);
  for(int n=0;n<10000;n++) {
    var max = Enumerable.Range(0,4).Select(i=>(long)rng.Next(1,100000)).ToArray();
    var hp = max.Select(h=>(long)rng.Next(1,(int)h+1)).ToArray();
    var shared = MiniHealerImprovementMod.TotemRules.Share(hp,max);
    if(shared.Sum()!=hp.Sum() || shared.Where((h,i)=>h<1 || h>max[i] ||
       Math.Abs(h-max[i]*(double)hp.Sum()/max.Sum())>4).Any())
       throw new Exception("Invalid redistribution");
  }
  Console.WriteLine("Spirit Link cadence, totem timing, replacement and 10000 health pools passed.");
 }
}
'@)
[Check]::Run()
