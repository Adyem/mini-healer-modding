using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace MiniHealerImprovementMod
{
    [HarmonyPatch]
    internal static class ContentRegistry
    {
        internal sealed class ClassSpec
        {
            internal string Name;
            internal string Description;
            internal Func<SkillData, IEnumerable<Skill>> CreateSkills;
            internal Func<Sprite> Icon;
            internal Func<TalentData, IEnumerable<Talent>> CreateTalents;
            internal string MasteryBonus;
        }

        internal static readonly Dictionary<Talent.ClassType, ClassSpec> Classes =
            new Dictionary<Talent.ClassType, ClassSpec>
            {
                [Shaman.Type] = new ClassSpec
                {
                    Name = "Shaman",
                    Description = "Heal with water and earth, or empower attacks with lightning. Only one Shaman totem can be active. Totem Effect increases its power.",
                    CreateSkills = Shaman.Skills,
                    CreateTalents = ShamanTalents.Create,
                    MasteryBonus = "+1% Totem Effect",
                    Icon = ShamanIcons.ClassIcon
                }
            };

        private static readonly Dictionary<string, Func<Boss[], Boss>> BossFactories =
            new Dictionary<string, Func<Boss[], Boss>>();

        // Register at plugin startup. A new encounter still needs its own level and loot bindings.
        internal static void RegisterBoss(string key, string template, Action<Boss> configure)
        {
            if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(template) || key == template)
                throw new ArgumentException("Supply distinct boss and template keys.");
            if (configure == null) throw new ArgumentNullException(nameof(configure));
            BossFactories.Add(key, bosses =>
            {
                var source = bosses.FirstOrDefault(b => b?.Key == template);
                if (source == null) throw new InvalidOperationException("Unknown boss template: " + template);
                var copy = CloneBoss(source, key);
                configure(copy);
                if (copy.Key != key) throw new InvalidOperationException("Boss configuration changed key " + key);
                return copy;
            });
        }

        internal static Boss CloneBoss(Boss source, string key)
        {
            // The game copies difficulty objects but aliases their lists and the boss loot.
            var copy = new Boss(source, false) { Key = key };
            if (string.IsNullOrEmpty(copy.linkedModelBosskey)) copy.linkedModelBosskey = source.Key;
            copy.depthLoot = source.depthLoot?.ToList() ?? new List<string>();
            copy.uniqueMaterialLoot = source.uniqueMaterialLoot?.Select(m => new BossMatLootItemInfo
            {
                matKey = m.matKey, weight = m.weight, MIN_AMOUNT = m.MIN_AMOUNT, MAX_AMOUNT = m.MAX_AMOUNT
            }).ToList() ?? new List<BossMatLootItemInfo>();
            copy.monsterModAttributes = source.monsterModAttributes?.Select(m => new MonsterModSaveAttribute
            {
                modType = m.modType, quality = m.quality, tier = m.tier
            }).ToList() ?? new List<MonsterModSaveAttribute>();
            foreach (var difficulty in copy.Difficulties)
            {
                difficulty.SkillList = difficulty.SkillList?.ToList() ?? new List<string>();
                difficulty.SkillListObj = difficulty.SkillListObj?.Select(s => new Skill(s)).ToList() ?? new List<Skill>();
                difficulty.context = difficulty.context?.ToList() ?? new List<string>();
                difficulty.attributeTierWeight = difficulty.attributeTierWeight?.ToList() ?? new List<int>();
            }
            return copy;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(BossDataController), "FillinBossInfo")]
        private static void AddBosses()
        {
            if (BossFactories.Count == 0) return;
            var data = BossDataController.BDM.bossData;
            foreach (var pair in BossFactories)
            {
                if (data.Bosses.Any(b => b?.Key == pair.Key)) continue;
                try
                {
                    data.Bosses = data.Bosses.Concat(new[] { pair.Value(data.Bosses) }).ToArray();
                }
                catch (Exception ex)
                {
                    MiniHealerImprovementModPlugin.LogSource?.LogError($"Skipping boss {pair.Key}: {ex}");
                }
            }
        }

        [HarmonyPostfix, HarmonyPatch(typeof(SkillDataController), "RefreshSkillData")]
        private static void AddSkills(SkillDataController __instance)
        {
            var data = __instance.skillData;
            foreach (var pair in Classes)
            {
                var additions = pair.Value.CreateSkills(data).ToDictionary(s => s.Key);
                var originals = data.Skills.Where(s => s.classType != pair.Key).ToList();
                if (originals.Any(s => additions.ContainsKey(s.Key)))
                    throw new InvalidOperationException("Duplicate skill key for " + pair.Value.Name);
                foreach (var skill in additions.Values)
                {
                    skill.classType = pair.Key;
                    data.skillsMap[skill.Key] = skill;
                }
                data.Skills = originals.Concat(additions.Values).ToArray();
                MiniHealerImprovementModPlugin.LogSource?.LogInfo($"{pair.Value.Name}: registered {additions.Count} skills.");
            }
        }

        private static Talent.ClassType[] Extend(Talent.ClassType[] original) =>
            original.Union(Classes.Keys).ToArray();

        [HarmonyTranspiler, HarmonyPatch(typeof(SkillSetupUIMananger), "refreshSkillPoolList")]
        private static IEnumerable<CodeInstruction> SkillTabs(IEnumerable<CodeInstruction> instructions)
        {
            var classArray = false;
            foreach (var instruction in instructions)
            {
                yield return instruction;
                if (instruction.opcode == OpCodes.Newarr)
                    classArray = Equals(instruction.operand, typeof(Talent.ClassType));
                if (classArray && instruction.Calls(AccessTools.Method(typeof(System.Runtime.CompilerServices.RuntimeHelpers),
                    "InitializeArray", new[] { typeof(Array), typeof(RuntimeFieldHandle) })))
                {
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(ContentRegistry), nameof(Extend)));
                    classArray = false;
                }
            }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(TalentDataController), "getClassTypeLabel")]
        private static bool Label(Talent.ClassType __0, ref string __result)
        {
            if (!Classes.TryGetValue(__0, out var spec)) return true;
            __result = spec.Name;
            return false;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(TalentDataController), "getClassTextbyClass")]
        private static bool ClassText(Talent.ClassType __0, ref string __result) => Label(__0, ref __result);

        [HarmonyPrefix, HarmonyPatch(typeof(TalentDataController), "getClassIconByClassType")]
        private static bool ClassIcon(Talent.ClassType __0, ref Sprite __result)
        {
            if (!Classes.TryGetValue(__0, out var spec)) return true;
            __result = spec.Icon();
            return false;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(TalentDataController), "getClassIconOutlineByClassType")]
        private static bool Outline(Talent.ClassType __0, ref Sprite __result) => ClassIcon(__0, ref __result);
    }
}
