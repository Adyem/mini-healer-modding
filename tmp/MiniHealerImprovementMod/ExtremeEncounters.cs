using System;
using System.Collections.Generic;
using System.Linq;
using Element = DamageData.DamageElement;

namespace MiniHealerImprovementMod
{
    internal enum Pattern { Raid, Mark, Triage, Twins, Cascade, Healer, Split, Hunt }

    // One shared timeline per encounter, not per boss body.
    internal sealed class ExtremeEncounter
    {
        internal readonly string Name;
        internal readonly string[] Keys;
        internal readonly long Health;
        internal readonly int SpellPower, Attack;
        internal readonly float Interval;
        internal readonly Pattern Pattern;
        internal readonly Element Element;
        internal readonly int Percent;

        internal ExtremeEncounter(string keys, string name, int healthMillions, int power, int attack,
            Pattern pattern, Element element, int percent, float interval)
        {
            Keys = keys.Split(' ');
            Name = name;
            Health = healthMillions * 1000000L;
            SpellPower = power;
            Attack = attack;
            Pattern = pattern;
            Element = element;
            Percent = percent;
            Interval = interval;
        }

        internal string Hint
        {
            get
            {
                switch (Pattern)
                {
                    case Pattern.Mark: return "Shield the marked ally";
                    case Pattern.Triage: return "Heal everyone above 70%";
                    case Pattern.Twins: return "Alternating pairs";
                    case Pattern.Cascade: return "Three party pulses";
                    case Pattern.Healer: return "Protect the healer";
                    case Pattern.Split: return "Keep everyone alive to split damage";
                    case Pattern.Hunt: return "Lowest health takes the hit";
                    default: return "Shield the party";
                }
            }
        }

        internal void Scale(Character body, BossDifficultyData stats, long totalHealth)
        {
            var share = (double)stats.BaseHealth / totalHealth;
            body.maxHealth = Math.Max((long)(body.maxHealth * 1.5), (long)Math.Round(Health * share));
            body.currentHealth = body.maxHealth;
            var pressure = Math.Sqrt(share);
            body.baseSpellPower = Math.Max((int)(body.baseSpellPower * 1.3), (int)(SpellPower * pressure));
            var sum = body.baseDamage + body.baseFireDamage + body.baseIceDamage +
                body.baseLightningDamage + body.baseNemesisDamage;
            if (sum <= 0) return;
            var factor = Math.Max(1.3f, (float)(Attack * pressure / sum));
            body.baseDamage *= factor;
            body.baseFireDamage *= factor;
            body.baseIceDamage *= factor;
            body.baseLightningDamage *= factor;
            body.baseNemesisDamage *= factor;
        }

        internal static readonly Dictionary<int, ExtremeEncounter> Campaign = new Dictionary<int, ExtremeEncounter>
        {
            [1] = new ExtremeEncounter("SKELETON_KING", "Bone Toll", 88, 16500, 13900, Pattern.Raid, Element.Physical, 38, 9),
            [2] = new ExtremeEncounter("GUMP", "Crushing Blow", 92, 17100, 22600, Pattern.Mark, Element.Physical, 62, 9),
            [3] = new ExtremeEncounter("SOLARIA LUNARIA", "Eclipse", 96, 17800, 14800, Pattern.Twins, Element.Fire, 48, 7),
            [4] = new ExtremeEncounter("IQSIOR", "Shatter", 100, 18400, 18500, Pattern.Triage, Element.Ice, 40, 9),
            [5] = new ExtremeEncounter("SEPITUS", "Grave Choir", 104, 16900, 14500, Pattern.Cascade, Element.Nemesis, 16, 10),
            [6] = new ExtremeEncounter("DESPAIR", "Last Light", 108, 17600, 15400, Pattern.Healer, Element.Nemesis, 55, 9),
            [7] = new ExtremeEncounter("CASSANDRA", "Doom Thread", 112, 17900, 15100, Pattern.Mark, Element.Lightning, 65, 8),
            [8] = new ExtremeEncounter("NORRIX", "Soul Tax", 116, 18500, 20700, Pattern.Split, Element.Nemesis, 38, 10),
            [9] = new ExtremeEncounter("TOLMON", "Thunder Roll", 120, 18800, 16600, Pattern.Cascade, Element.Lightning, 17, 10),
            [10] = new ExtremeEncounter("MIRROR_HEALER MIRROR_BERZERKER MIRROR_RANGER", "Refraction", 125, 17200, 14700, Pattern.Twins, Element.Ice, 52, 7),
            [11] = new ExtremeEncounter("GRUNZAR", "Cull the Weak", 130, 19300, 19800, Pattern.Hunt, Element.Physical, 49, 8),
            [12] = new ExtremeEncounter("IZKI", "Whiteout", 135, 20400, 22000, Pattern.Triage, Element.Ice, 46, 9),
            [13] = new ExtremeEncounter("SARGARIS", "Cinder Rain", 140, 19800, 15100, Pattern.Cascade, Element.Fire, 18, 10),
            [14] = new ExtremeEncounter("DROTO LOCKJAW", "Pack Hunt", 146, 20100, 18400, Pattern.Hunt, Element.Physical, 52, 8),
            [15] = new ExtremeEncounter("ATIEL", "Final Judgment", 152, 21500, 18500, Pattern.Split, Element.Lightning, 44, 9)
        };

        internal static ExtremeEncounter Find(Level level)
        {
            if (level == null || level.isGuardian || level.isHoK || level.isDepthRoom || level.isTrainingDummy ||
                level.isAireneTower || level.isTestLevel || level.Difficulties?.Length != 3 ||
                !Campaign.TryGetValue(level.Id, out var spec)) return null;
            var keys = level.Difficulties[2]?.Bosses;
            return keys != null && keys.Count == spec.Keys.Length && spec.Keys.All(keys.Contains) ? spec : null;
        }
    }
}
