using System;
using System.Collections.Generic;
using System.Linq;
using Slot = Artifact.ArtifactSlotType;
using Kind = Artifact.ArtifactType;
using Stat = ArtifactAttribute.AttriubteType;

namespace MiniHealerImprovementMod
{
    internal static class ShamanGear
    {
        internal const string Staff = "MH_TIDECALLER";
        internal const string Wand = "MH_THUNDERHEART";
        internal const string Shield = "MH_ANCESTRAL_BULWARK";
        internal const string Helm = "MH_TEMPEST_CROWN";
        internal const string Chest = "MH_TIDES_RAIMENT";
        internal const string Gloves = "MH_SPIRITWALKER";
        internal const string Ring = "MH_ECHO_RING";
        internal const string Amulet = "MH_MAELSTROM_EYE";
        internal const string Material = "GR_ALCHEMY_SHARD";
        internal const string Reed = "MH_REEDSONG";
        internal const string Bell = "MH_SPRINGBELL";
        internal const string Foam = "MH_SEAFOAM";
        internal const string Delta = "MH_DELTA";
        internal const string Divine = "_DIVINE";

        internal sealed class Item
        {
            internal readonly string Key, Name, Label, Effect;
            internal readonly Slot SlotType;
            internal readonly Kind Type;
            internal readonly CustomBaseAttributeSpec[] Stats;
            internal readonly Stat[] Types;
            internal string Boss;
            internal int Level;
            internal float Rate;
            internal bool IsDivine => Key.EndsWith(Divine, StringComparison.Ordinal);
            internal string PurchaseKey => Boss == null ? Material : IsDivine ? "DIVINATION_SPHERE" : "CURSED_SOUL";
            internal int Price => Boss != null && !IsDivine ? 3 : 1;

            internal Item(string key, string name, Slot slot, Kind type, string label, string effect,
                params CustomBaseAttributeSpec[] stats)
            {
                Key = key;
                Name = name;
                SlotType = slot;
                Type = type;
                Label = label;
                Effect = effect;
                Stats = stats;
                Types = stats.Select(s => s.AttributeType).ToArray();
            }
        }

        private static readonly CustomBaseAttributeSpec Health = new CustomBaseAttributeSpec(Stat.INCREASE_ALL_HP_FLAT, 4400, 5200);
        private static readonly CustomBaseAttributeSpec Power = new CustomBaseAttributeSpec(Stat.INCREASE_HEALPOWER_FLAT, 420, 540);
        private static readonly CustomBaseAttributeSpec Mana = new CustomBaseAttributeSpec(Stat.INCREASE_MANA_FLAT, 100, 150);
        internal static readonly Dictionary<string, Item> Items = new[]
        {
            new Item(Staff, "Tidecaller's Reach", Slot.WEAPON, Kind.STAFF, "Staff",
                "Chain Heal bounces to one additional ally.", Power, Mana,
                new CustomBaseAttributeSpec(Stat.INCREASE_HEALER_PHYSICAL_DAMAGE_FLAT, 4800, 5500)),
            new Item(Wand, "Thunderheart", Slot.WEAPON, Kind.WAND, "Wand",
                "Healer attacks have a 25% chance to add lightning damage equal to heal power.", Power,
                new CustomBaseAttributeSpec(Stat.INCREASE_HEALER_LIGHTNING_DAMAGE_FLAT, 4200, 5000),
                new CustomBaseAttributeSpec(Stat.INCREASE_HEALER_ATT_SPD_PERCENT, 18, 24)),
            new Item(Shield, "Ancestral Bulwark", Slot.ARMOR, Kind.SHIELD, "Shield",
                "Earth Shield reduces incoming damage by 10% while it has charges.", Health,
                new CustomBaseAttributeSpec(Stat.DECREASE_ALL_DAMAGE_TAKEN, 2, 4)),
            new Item(Helm, "Crown of the Tempest", Slot.ARMOR, Kind.HELM, "Helmet",
                "Healing Stream and Mana Tide pulse 20% faster.", Health, Power),
            new Item(Chest, "Raiment of the Tides", Slot.ARMOR, Kind.BODYARMOR, "Body Armor",
                "Riptide ticks heal another injured ally for half the amount.", Health, Mana, Power),
            new Item(Gloves, "Spiritwalker's Grasp", Slot.ARMOR, Kind.GLOVE, "Gloves",
                "Replacing a live totem grants 20% faster Shaman casting for 6s.", Power,
                new CustomBaseAttributeSpec(Stat.INCREASE_HEALER_ATT_SPD_PERCENT, 14, 20)),
            new Item(Ring, "Ring of Echoes", Slot.ACCESSORY, Kind.RING, "Ring",
                "Healing Stream and Mana Tide pulses have a 20% chance to repeat once.", Mana, Power),
            new Item(Amulet, "Eye of the Maelstrom", Slot.ACCESSORY, Kind.AMULET, "Amulet",
                "Healer lightning critical strikes restore 1% maximum mana.", Mana,
                new CustomBaseAttributeSpec(Stat.INCREASE_HEALER_CRIT_CHANCE, 6, 9))
        }.Concat(Progression()).ToDictionary(item => item.Key);

        private static IEnumerable<Item> Progression()
        {
            foreach (var divine in new[] { false, true })
            {
                var suffix = divine ? Divine : "";
                var title = divine ? "Divine " : "";
                var power = divine ? Power : new CustomBaseAttributeSpec(Stat.INCREASE_HEALPOWER_FLAT, 75, 110);
                var mana = divine ? Mana : new CustomBaseAttributeSpec(Stat.INCREASE_MANA_FLAT, 25, 40);
                var life = divine ? Health : new CustomBaseAttributeSpec(Stat.INCREASE_ALL_HP_FLAT, 80, 122);
                yield return new Item(Reed + suffix, title + "Reedsong", Slot.WEAPON, Kind.STAFF, "Staff",
                    divine ? "Every third Healing Wave restores 2% maximum mana and repeats on another injured ally at half strength."
                           : "Every third Healing Wave restores 1% maximum mana.", power,
                    new CustomBaseAttributeSpec(Stat.INCREASE_HEALER_PHYSICAL_DAMAGE_FLAT, divine ? 4800 : 90, divine ? 5500 : 115))
                    { Boss = "GUMP", Level = 1, Rate = .34f };
                yield return new Item(Bell + suffix, title + "Springbell", Slot.ACCESSORY, Kind.AMULET, "Amulet",
                    "Every third Healing Stream pulse also heals the party for " + (divine ? "25%" : "10%") + " of heal power.",
                    mana, life) { Boss = "IQSIOR", Level = 4, Rate = .255f };
                yield return new Item(Foam + suffix, title + "Seafoam Wraps", Slot.ARMOR, Kind.GLOVE, "Gloves",
                    divine ? "Healing Wave on a Riptide target triggers a free tick and extends Riptide by one tick, up to three times per cast."
                           : "Healing Wave on a Riptide target triggers a free tick.", power, life)
                    { Boss = "SEPITUS", Level = 8, Rate = .204f };
                yield return new Item(Delta + suffix, title + "River Delta", Slot.ACCESSORY, Kind.RING, "Ring",
                    "Chain Heal on a Riptide target spreads its remaining ticks to " +
                    (divine ? "up to two" : "one") + " unbuffed bounce target" + (divine ? "s." : "."),
                    power, mana) { Boss = "DESPAIR", Level = 14, Rate = .17f };
            }
        }

        internal static int Tier(string key) => Equipped(key + Divine) ? 2 : Equipped(key) ? 1 : 0;

        internal static bool Equipped(string key) =>
            PlayerDataController.PDM.getEquippedArtifacts(false).Any(a => a?.Key == key);

        internal static bool Inject()
        {
            var controller = ArtifactDataController.ADM;
            var data = controller?.artifactData;
            if (data?.artifactsMap == null || data.Artifacts == null || controller.baseArtifactSearchStringMap == null)
                return false;
            foreach (var group in Items.Values.GroupBy(item => (item.SlotType, item.Boss)))
            {
                var ctx = group.Key.Boss == null
                    ? ModHelpers.GetGuardianContext(data, group.Key.SlotType, Items.Keys, "Shaman equipment")
                    : NormalBoss(group.Key.Boss);
                if (ctx?.Boss == null || ctx.LevelDifficulty == null) return false;
                var weight = group.Key.Boss == null ? ModHelpers.GetAverageDropWeight(ctx, Items.Keys, .1f) / group.Count() : group.First().Rate;
                foreach (var item in group)
                {
                    var template = data.Artifacts.FirstOrDefault(a => a != null && a.SlotType == item.SlotType &&
                        a.Type == item.Type && !CustomArtifactRegistry.IsCustomArtifact(a));
                    if (template == null) return false;
                    var spec = new CustomArtifactSpec
                    {
                        Key = item.Key, Name = item.Name, SlotType = item.SlotType, Type = item.Type,
                        MutationPoolTypes = template.MutationPoolType,
                        Rarity = Artifact.RarityType.Legendary, HiddenItemLevel = item.Boss == null || item.IsDivine ? 85 : item.Level,
                        IsDivine = item.IsDivine, DropRate = item.IsDivine ? 0 : weight,
                        DroppedBossName = item.IsDivine ? "Divination" : ctx.Boss.Key, DroppedLevelName = ctx.Level.Key,
                        PurchaseMaterialFallbackKey = item.PurchaseKey, PurchasePrice = item.Price,
                        FallbackIcon = ShamanIcons.Equipment(item.Key),
                        BaseAttributeTypes = item.Types,
                        SearchText = (item.Name + " " + item.Label + " shaman " + (item.Boss ?? "guardian") + " " + item.Effect).ToLowerInvariant()
                    };
                    ModHelpers.EnsureCustomArtifact(data, item.Key, _ => template,
                        a =>
                        {
                            ModHelpers.ConfigureCustomArtifact(a, controller, spec);
                            if (item.Boss == null) return;
                            a.PurchaseMat = item.PurchaseKey;
                            if (item.IsDivine) a.linkedNormalArtifactKey = item.Key.Substring(0, item.Key.Length - Divine.Length);
                            else a.linkedDivineArtifactKey = item.Key + Divine;
                        }, Wire);
                    if (item.IsDivine) continue;
                    ctx.LevelDifficulty.Loot = ModHelpers.AppendKeyCopy(ctx.LevelDifficulty.Loot, item.Key);
                    if (item.Boss == null) ctx.Boss.depthLoot = ModHelpers.AppendKeyCopy(ctx.Boss.depthLoot, item.Key);
                    MiniHealerImprovementModPlugin.LogSource?.LogInfo($"{item.Name}: registered for {ctx.Boss.Key}.");
                }
            }
            return true;
        }

        private static GuardianDropContext NormalBoss(string key)
        {
            var boss = BossDataController.BDM?.bossData?.Bosses?.FirstOrDefault(b => b?.Key == key);
            var level = LevelDataController.LDM?.levelData?.Levels?.FirstOrDefault(l =>
                l?.Difficulties?.FirstOrDefault()?.Bosses?.Contains(key) == true && !l.isGuardian);
            return level == null ? null : new GuardianDropContext
                { Boss = boss, Level = level, LevelDifficulty = level.Difficulties[0] };
        }

        internal static void Drops(string bossKey, LootTableManager.ArtifactLootDropTable table)
        {
            var map = ArtifactDataController.ADM?.artifactData?.artifactsMap;
            if (map == null || table?.lootDropItems == null) return;
            foreach (var key in Items.Keys)
            {
                if (!map.TryGetValue(key, out var item) || item.isDivine || item.droppedBossName != bossKey ||
                    table.lootDropItems.Any(row => row?.item?.Key == key)) continue;
                table.lootDropItems.Add(new LootTableManager.ArtifactLootDropItem
                    { item = item, probabilityWeight = item.DropRate });
            }
        }

        private static void Wire(Artifact artifact)
        {
            switch (artifact.Key)
            {
                case Wand:
                    artifact.OnGetBaseAttackDamage -= Lightning;
                    artifact.OnGetBaseAttackDamage += Lightning;
                    break;
                case Shield:
                    artifact.OnPreTakeDamageRef -= Guard;
                    artifact.OnPreTakeDamageRef += Guard;
                    break;
                case Amulet:
                    artifact.OnCrit -= Restore;
                    artifact.OnCrit += Restore;
                    break;
            }
        }

        private static int Lightning(Artifact item, Character source, int damage, DamageData.DamageElement element,
            BattleManager battle, ArtifactSaveInfo save)
        {
            if (battle == null || source != battle.Healer || element != DamageData.DamageElement.Lightning ||
                UnityEngine.Random.value >= .25f) return damage;
            return (int)Math.Min(int.MaxValue, damage + (long)OtherGameDataController.getCurrentHealPower(battle));
        }

        private static DamageData Guard(Character target, Artifact item, DamageData damage, BattleManager battle)
        {
            if (damage != null && Shaman.Protected(battle, target))
                damage.Amount = (int)Math.Round(damage.Amount * .9);
            return damage;
        }

        private static void Restore(List<Character> party, Artifact item, Character source, Character target,
            int amount, BattleManager battle, DamageData damage)
        {
            if (battle != null && source == battle.Healer && damage?.element == DamageData.DamageElement.Lightning)
                battle.ManaManager.addMana(Math.Max(1, battle.ManaManager.healerMaxMana / 100), true);
        }
    }
}
