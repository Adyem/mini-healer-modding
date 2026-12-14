using System.Collections.Generic;
using System.Linq;
using Stat = ArtifactAttribute.AttriubteType;

namespace MiniHealerImprovementMod
{
    internal static class ShamanTalents
    {
        private const string Prefix = "MH_SHAMAN_TALENT_";
        internal static int Rank(string key) =>
            TalentDataController.TDM?.talentData?.talentsMap?.TryGetValue(Prefix + key, out var node) == true
                ? node.currentLevel : 0;

        internal static IEnumerable<Talent> Create(TalentData data)
        {
            var slots = data.Talents.Where(t => t.Type == Talent.ClassType.Priest)
                .OrderBy(t => t.tier).ThenBy(t => t.Position).ToArray();
            int index = 0;
            Talent Node(string key, string name, string effect, int ranks = 3)
            {
                var slot = slots[index++];
                return new Talent
                {
                    Key = Prefix + key, TalentName = name, TalentDesc = effect + " per rank. Rank: {0}",
                    tier = slot.tier, Position = slot.Position, maxLevel = ranks,
                    Icon = ShamanIcons.Talent(key, index - 1), useImgResourcePath = false,
                    masteryAttributes = ShamanMasteries.For(key)
                };
            }

            Talent Passive(string key, string name, string effect, Stat type, int value)
            {
                var node = Node(key, name, "+" + value + " " + effect);
                node.OnLearn += (characters, talent, level, mastery) =>
                {
                    if (level <= 0) return;
                    var manager = AttributesManager.ATRM;
                    manager.applyAttributBonustoChar(manager.getBaseAttributByType(type), 10, 1, true,
                        false, null, null, null, ArtifactAttribute.AddedType.STAND_ALONE, value * level, null);
                };
                return node;
            }

            yield return Node("WAVE", "Rolling Waves", "+10% Healing Wave healing");
            yield return Node("CARVING", "Runic Carving", "+3% Totem Effect");
            yield return Passive("SPARK", "First Spark", "healer lightning damage", Stat.INCREASE_HEALER_LIGHTNING_DAMAGE_FLAT, 12);

            yield return Passive("WELL", "Deep Wells", "maximum mana", Stat.INCREASE_MANA_FLAT, 12);
            yield return Node("CHAIN", "River Forks", "+8% Chain Heal healing");
            yield return Node("STREAM", "Mountain Spring", "+10% Healing Stream healing");
            yield return Passive("STONE", "Stone Skin", "healer health", Stat.INCREASE_HEALER_HP_FLAT, 80);

            yield return Node("RIPTIDE", "Whitewater", "+10% Riptide initial healing");
            yield return Node("EARTH", "Living Clay", "+10% Earth Shield healing");
            yield return Passive("RAIN", "Rain Dance", "heal power", Stat.INCREASE_HEALPOWER_FLAT, 10);
            yield return Passive("TEMPEST", "Gathering Tempest", "% healer attack speed", Stat.INCREASE_HEALER_ATT_SPD_PERCENT, 3);

            yield return Node("PULSE", "Ritual Drums", "+5% pulse frequency for Healing Stream and Mana Tide");
            yield return Passive("SHELTER", "Rock Shelter", "party health", Stat.INCREASE_ALL_HP_FLAT, 55);
            yield return Node("AFTER", "Undertow", "+15% Riptide periodic healing");
            yield return Node("STORM", "Cloudburst", "+12% Stormlash damage");

            yield return Node("CHARGES", "Layered Earth", "+1 Earth Shield charge", 2);
            yield return Node("RECALL", "Totemic Recall", "Recover 1% maximum mana when replacing a live totem");
            yield return Node("BOUNCE", "Branching Waters", "+5 percentage points of healing retained per bounce");
            yield return Passive("ROD", "Lightning Rod", "party lightning damage", Stat.INCREASE_ALL_LIGHTNING_DAMAGE_FLAT, 16);

            yield return Node("TIDE", "High Tide", "+5% Mana Tide restoration");
            yield return Node("LINK", "Kindred Spirits", "+20% initial and recurring Spirit Link healing");
            yield return Passive("MIST", "Morning Mist", "% mana regeneration", Stat.INCREASE_MANA_REGEN_PERCENT, 4);
            yield return Node("FLOW", "Steady Flow", "+1 Riptide tick", 2);

            yield return Node("RESCUE", "Rescue Current", "+15% Shaman healing on allies below 30% health");
            yield return Node("ECHO", "Echoing Stream", "Healing Stream also heals a second ally for 10% of its pulse");
            yield return Passive("CORE", "Molten Core", "% healer health", Stat.INCREASE_HEALER_HP_PERCENT, 3);
            yield return Node("BOLT", "Forked Lightning", "+10% Stormlash damage on healer attacks");

            yield return Node("REACH", "Far Shores", "+1 Chain Heal bounce", 1);
            yield return Node("TIDAL", "Tidal Focus", "+10% Healing Wave healing while Healing Stream is active");
            yield return Node("SURGE", "Totemic Surge", "+25% effect on every fifth pulse");
            yield return Passive("FLOOD", "Floodplain", "% maximum mana", Stat.INCREASE_MANA_PERCENT, 3);
            yield return Node("ROCK", "Bedrock", "+10% Earth Shield healing while Spirit Link is active");

            yield return Node("RAINSTORM", "Summer Storm", "+10% Riptide healing during Stormlash");
            yield return Node("SPIRIT", "Spirit Walker", "+4% Totem Effect");
            yield return Passive("LIFE", "Breath of Life", "% party health", Stat.INCREASE_ALL_HP_PERCENT, 2);
            yield return Node("TRANCE", "Water Trance", "+10% Chain Heal healing during Mana Tide");
            yield return Passive("VISION", "Far Sight", "% heal power", Stat.INCREASE_HEALPOWER_PERCENT, 3);

            yield return Node("ANCESTORS", "Ancestral Awakening", "Placing a totem heals all allies for 20% of heal power");
        }
    }
}
