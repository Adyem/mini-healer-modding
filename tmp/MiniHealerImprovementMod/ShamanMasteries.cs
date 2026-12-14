using System;
using Stat = ArtifactAttribute.AttriubteType;

namespace MiniHealerImprovementMod
{
    internal static class ShamanMasteries
    {
        // Match Talent.Learn: mastery alone does not activate a bonus after a respec.
        internal static bool Active(string key)
        {
            var id = "MH_SHAMAN_TALENT_" + key;
            var player = PlayerDataController.PDM;
            if (player == null || !TalentDataController.TDM.talentData.talentsMap.TryGetValue(id, out var node))
                return false;
            return player.getCurrentTalentMasteryLevel(id) >= node.maxLevel &&
                player.getTalentCurrentLevel(id) >= node.maxLevel;
        }

        private static TalentMasteryAttribute Bonus(Stat stat, int amount, string perk = null) =>
            new TalentMasteryAttribute { attriubteType = stat, number = amount,
                postText = perk == null ? "" : ". " + perk };

        internal static TalentMasteryAttribute[] For(string key)
        {
            const Stat power = Stat.INCREASE_HEALPOWER_FLAT, mana = Stat.INCREASE_MANA_FLAT,
                regen = Stat.INCREASE_MANA_REGEN_PERCENT, life = Stat.INCREASE_ALL_HP_FLAT,
                stone = Stat.INCREASE_HEALER_HP_FLAT, speed = Stat.INCREASE_HEALER_ATT_SPD_PERCENT,
                spark = Stat.INCREASE_HEALER_LIGHTNING_DAMAGE_FLAT, storm = Stat.INCREASE_ALL_LIGHTNING_DAMAGE_FLAT,
                vitality = Stat.INCREASE_ALL_HP_PERCENT, focus = Stat.INCREASE_HEALPOWER_PERCENT,
                pool = Stat.INCREASE_MANA_PERCENT, fortitude = Stat.INCREASE_HEALER_HP_PERCENT;
            switch (key)
            {
                case "WAVE": return new[] { Bonus(power, 5), Bonus(mana, 4), Bonus(power, 4, "Wave splashes 20% to another injured ally.") };
                case "CARVING": return new[] { Bonus(mana, 4), Bonus(life, 25), Bonus(focus, 1) };
                case "SPARK": return new[] { Bonus(spark, 12), Bonus(speed, 2), Bonus(spark, 24) };
                case "WELL": return new[] { Bonus(mana, 6), Bonus(regen, 2), Bonus(pool, 2) };
                case "CHAIN": return new[] { Bonus(mana, 4), Bonus(power, 8), Bonus(mana, 3, "Chain returns 25% of its last bounce to its first target.") };
                case "STREAM": return new[] { Bonus(power, 6), Bonus(regen, 2), Bonus(power, 4, "First Stream pulse heals twice as much.") };
                case "STONE": return new[] { Bonus(stone, 80), Bonus(life, 25), Bonus(fortitude, 2) };
                case "RIPTIDE": return new[] { Bonus(power, 5), Bonus(mana, 5), Bonus(regen, 1, "Recasting Riptide triggers a tick immediately.") };
                case "EARTH": return new[] { Bonus(stone, 60), Bonus(power, 6), Bonus(life, 15, "Last shield charge heals other allies for 20% heal power.") };
                case "RAIN": return new[] { Bonus(power, 6), Bonus(power, 10), Bonus(focus, 2) };
                case "TEMPEST": return new[] { Bonus(speed, 2), Bonus(spark, 20), Bonus(speed, 3) };
                case "PULSE": return new[] { Bonus(regen, 2), Bonus(mana, 6), Bonus(speed, 2) };
                case "SHELTER": return new[] { Bonus(life, 30), Bonus(stone, 80), Bonus(vitality, 1) };
                case "AFTER": return new[] { Bonus(regen, 2), Bonus(power, 7), Bonus(focus, 1) };
                case "STORM": return new[] { Bonus(storm, 10), Bonus(speed, 2), Bonus(spark, 10, "Every fourth Stormlash hit deals double damage.") };
                case "CHARGES": return new[] { Bonus(stone, 80), Bonus(life, 30) };
                case "RECALL": return new[] { Bonus(mana, 5), Bonus(regen, 2), Bonus(mana, 4, "Replacing a totem heals the weakest ally for 30% heal power.") };
                case "BOUNCE": return new[] { Bonus(power, 5), Bonus(mana, 6), Bonus(focus, 1) };
                case "ROD": return new[] { Bonus(spark, 16), Bonus(storm, 14), Bonus(storm, 22) };
                case "TIDE": return new[] { Bonus(pool, 1), Bonus(regen, 3), Bonus(mana, 5, "Each Tide pulse heals the weakest ally for 15% heal power.") };
                case "LINK": return new[] { Bonus(life, 30), Bonus(power, 8), Bonus(life, 20, "Link heals twice as much below 35% shared health.") };
                case "MIST": return new[] { Bonus(regen, 2), Bonus(mana, 8), Bonus(regen, 4) };
                case "FLOW": return new[] { Bonus(mana, 6), Bonus(power, 6, "Last Riptide tick also heals another injured ally.") };
                case "RESCUE": return new[] { Bonus(life, 25), Bonus(focus, 1), Bonus(vitality, 1) };
                case "ECHO": return new[] { Bonus(power, 7), Bonus(regen, 2), Bonus(mana, 8) };
                case "CORE": return new[] { Bonus(fortitude, 1), Bonus(stone, 120), Bonus(fortitude, 3) };
                case "BOLT": return new[] { Bonus(spark, 20), Bonus(speed, 2), Bonus(storm, 18) };
                case "REACH": return new[] { Bonus(power, 8, "First Chain bounce keeps full strength.") };
                case "TIDAL": return new[] { Bonus(power, 8), Bonus(regen, 3), Bonus(focus, 1) };
                case "SURGE": return new[] { Bonus(mana, 6), Bonus(focus, 1), Bonus(regen, 4) };
                case "FLOOD": return new[] { Bonus(mana, 8), Bonus(pool, 1), Bonus(pool, 3) };
                case "ROCK": return new[] { Bonus(life, 35), Bonus(fortitude, 2), Bonus(vitality, 1) };
                case "RAINSTORM": return new[] { Bonus(storm, 14), Bonus(power, 10), Bonus(speed, 3) };
                case "SPIRIT": return new[] { Bonus(focus, 1), Bonus(regen, 3), Bonus(pool, 2) };
                case "LIFE": return new[] { Bonus(life, 40), Bonus(vitality, 1), Bonus(life, 80) };
                case "TRANCE": return new[] { Bonus(pool, 1), Bonus(power, 12), Bonus(regen, 4) };
                case "VISION": return new[] { Bonus(focus, 1), Bonus(power, 14), Bonus(focus, 2) };
                case "ANCESTORS": return new[] { Bonus(vitality, 1), Bonus(focus, 2), Bonus(power, 10, "Totem placement repeats Awakening on the weakest ally.") };
                default: throw new ArgumentException("Missing Shaman mastery: " + key);
            }
        }
    }
}
