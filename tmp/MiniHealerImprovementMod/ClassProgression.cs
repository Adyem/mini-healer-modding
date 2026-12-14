using System;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace MiniHealerImprovementMod
{
    [HarmonyPatch]
    internal static class ClassProgression
    {
        [HarmonyPostfix, HarmonyPatch(typeof(TalentDataController), "LoadTalentData")]
        private static void RegisterTrees(TalentDataController __instance)
        {
            var data = __instance.talentData;
            foreach (var pair in ContentRegistry.Classes)
            {
                if (pair.Value.CreateTalents == null) continue;
                var talents = pair.Value.CreateTalents(data).ToDictionary(t => t.Key);
                var existing = data.Talents.Where(t => t.Type != pair.Key).ToArray();
                if (existing.Any(t => talents.ContainsKey(t.Key)))
                    throw new InvalidOperationException("Duplicate talent for " + pair.Value.Name);
                foreach (var talent in talents.Values)
                {
                    talent.Type = pair.Key;
                    data.talentsMap[talent.Key] = talent;
                }
                data.Talents = existing.Concat(talents.Values).ToArray();
                foreach (var talent in talents.Values) __instance.generateSearchStringMap(talent);
                MiniHealerImprovementModPlugin.LogSource?.LogInfo($"{pair.Value.Name}: registered {talents.Count} talents.");
            }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(TalentDataController), "getTalentDescriptionByTalent")]
        private static bool Description(Talent __0, int __1, ref string __result)
        {
            if (__0 == null || !ContentRegistry.Classes.ContainsKey(__0.Type)) return true;
            __result = string.Format(__0.TalentDesc, __1) + "/" + __0.maxLevel;
            return false;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(TooltipUIManager), "displayTalentDescriptionTooltip")]
        private static void ClassTooltip(Talent.ClassType __1)
        {
            if (!ContentRegistry.Classes.TryGetValue(__1, out var spec)) return;
            var id = (int)__1;
            foreach (var map in new[] { LocalizationManager.localizedText, LocalizationManager.USLocalizedText })
            {
                if (map == null) continue;
                map["CONTEXT_TALENT_CLASS_" + id] = new LocalizationData { data = spec.Name };
                map["TALENT_CLASS_" + id + "_DESC"] = new LocalizationData { data = spec.Description };
            }
        }

        [HarmonyPostfix, HarmonyPatch(typeof(SkillTreeViewUIManager), "refreshPointsInvested")]
        private static void ShowInvestment(SkillTreeViewUIManager __instance)
        {
            var player = PlayerDataController.PDM;
            EnsureMasteries();
            foreach (var pair in ContentRegistry.Classes)
            {
                var label = "<br>" + pair.Value.Name + ": ";
                __instance.InvestedTalentPointText.text += label + player.getTotalPointsInvested(pair.Key, null);
                __instance.InvestedMasteryPointText.text += label + player.getCurrentMasterySpentPointsByClassType(pair.Key);
            }
        }

        [HarmonyPostfix, HarmonyPatch(typeof(PlayerDataController), "LoadPlayerData")]
        private static void Load() => EnsureMasteries();

        [HarmonyPostfix, HarmonyPatch(typeof(PlayerDataController), "loadSkillTreeLoadOutByIndex")]
        private static void LoadPreset() => EnsureMasteries();

        private static void EnsureMasteries()
        {
            var records = PlayerDataController.PDM?.currentPlayerData?.masteryInfo;
            if (records == null) return;
            foreach (var type in ContentRegistry.Classes.Keys)
                if (!records.Any(m => m.classType == type)) records.Add(new MasterySaveInfo(type));
        }

        // The rewards screen calls gainMasteryExp once per original class, ending with Paladin.
        [HarmonyPrefix, HarmonyPatch(typeof(TalentDataController), "gainMasteryExp")]
        private static bool ShareExperience(long __0, Talent.ClassType __1, ref long __result)
        {
            var player = PlayerDataController.PDM;
            if (!player.isMasteryUnlocked()) return true;
            var extra = ContentRegistry.Classes.Keys.ToDictionary(k => k, k => player.getTotalPointsInvested(k, null));
            if (extra.Values.Sum() == 0) return true;
            EnsureMasteries();
            var total = extra.Values.Sum() + new[] { Talent.ClassType.Druid, Talent.ClassType.Priest,
                Talent.ClassType.Occultist, Talent.ClassType.Paladin }.Sum(k => player.getTotalPointsInvested(k, null));
            var amount = Convert.ToInt64(__0 * TalentDataController.MASTERY_PERCENTAGE);
            long Grant(Talent.ClassType type, int points)
            {
                if (points <= 0) return 0;
                var share = Convert.ToInt64(amount * ((float)points / total));
                player.rewardMasteryExperience(type, share);
                return share;
            }
            __result = Grant(__1, player.getTotalPointsInvested(__1, null));
            if (__1 == Talent.ClassType.Paladin)
                foreach (var pair in extra) Grant(pair.Key, pair.Value);
            return false;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(SkillTreeViewUIManager), "ChangeTextDisplay")]
        private static void Bonus(SkillTreeViewUIManager __instance, Talent.ClassType __0)
        {
            if (ContentRegistry.Classes.TryGetValue(__0, out var spec))
                __instance.ClassMasteryBonusText.text = spec.MasteryBonus;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(SkillTreeViewUIManager), "initTalentTree")]
        private static void Tabs(SkillTreeViewUIManager __instance)
        {
            EnsureMasteries();
            var tabs = Resources.FindObjectsOfTypeAll<TalentUIClassSelect>()
                .Where(tab => tab.SkillTreeViewUIManager == __instance).ToList();
            var template = tabs.FirstOrDefault(tab => tab.associatedClass == Talent.ClassType.Paladin);
            if (template == null) return;
            var parent = template.transform.parent;
            foreach (var pair in ContentRegistry.Classes)
            {
                if (tabs.Any(tab => tab.associatedClass == pair.Key)) continue;
                var tab = UnityEngine.Object.Instantiate(template, parent, false);
                tab.gameObject.SetActive(false);
                tab.name = pair.Value.Name;
                tab.associatedClass = pair.Key;
                if (!parent.GetComponent<LayoutGroup>())
                {
                    var rect = (RectTransform)tab.transform;
                    var step = tabs.Where(t => t.transform.parent == parent)
                        .Select(t => rect.anchoredPosition - ((RectTransform)t.transform).anchoredPosition)
                        .Where(v => v.sqrMagnitude > 1).OrderBy(v => v.sqrMagnitude).FirstOrDefault();
                    rect.anchoredPosition += step == Vector2.zero ? Vector2.right * rect.rect.width : step;
                }
                tabs.Add(tab);
                tab.gameObject.SetActive(true);
            }
        }
    }
}
