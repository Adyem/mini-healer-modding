using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MiniHealerImprovementMod
{
    // Opt-in check against the live registries. No save slot, inventory or encounter is changed.
    internal static class ShamanChecks
    {
        private static bool checkedOnce;
        internal static void Run()
        {
            if (checkedOnce) return;
            checkedOnce = true;
            Check("animated totem canvas", () =>
            {
                var parent = new GameObject("Totem check");
                var hud = new TotemHud();
                var rules = new TotemRules();
                try
                {
                    foreach (var kind in new[] { Totem.HealingStream, Totem.ManaTide, Totem.SpiritLink, Totem.Stormlash })
                    {
                        rules.Place(kind);
                        hud.Show(parent.transform, rules);
                        rules.Advance(.5f, _ => hud.Flash());
                        hud.Refresh(rules);
                        var image = parent.GetComponentInChildren<UnityEngine.UI.RawImage>();
                        Require(parent.transform.childCount == 1 && image != null && !image.raycastTarget);
                        Require(image.texture.width == TotemArt.Width && image.texture.height == TotemArt.Height);
                    }
                }
                finally
                {
                    hud.Hide();
                    UnityEngine.Object.Destroy(parent);
                }
            });
            Check("healer totem buffs", () =>
            {
                var skills = SkillDataController.SDM.skillData.skillsMap;
                void Verify(string key, Totem kind)
                {
                    var skill = new Skill(skills["MH_SHAMAN_" + key]);
                    var buff = TotemBuff.Create(skill, kind);
                    Require(buff.ParentSkill == skill && buff.EffectIcon == skill.Icon && buff.shouldShowIcon);
                    Require(buff.type == EffectData.EffectType.Buff && !buff.isPermanent && !buff.isDispelable);
                    Require(buff.nameOverride.Contains("Totem") && !string.IsNullOrEmpty(buff.descriptionOverride[0]));
                    Require(buff.currentDuration == skill.duration && buff.maxDuration == skill.duration);
                }
                Verify("STREAM", Totem.HealingStream);
                Verify("TIDE", Totem.ManaTide);
                Verify("LINK", Totem.SpiritLink);
                Verify("STORM", Totem.Stormlash);
            });
            Check("skill copies and cooldowns", () =>
            {
                var controller = SkillDataController.SDM;
                var skills = controller.skillData.Skills.Where(s => s.classType == Shaman.Type).ToArray();
                Require(skills.Length == 8);
                foreach (var skill in skills)
                {
                    var copy = new Skill(skill);
                    Require(copy.Icon != null && copy.Key == skill.Key && copy.classType == Shaman.Type);
                    if (skill.Key == "MH_SHAMAN_TIDE") Require(copy.duration == 10);
                    if (skill.Key == "MH_SHAMAN_LINK") Require(copy.duration == 6);
                    if (skill.Key == "MH_SHAMAN_STREAM" || skill.Key == "MH_SHAMAN_STORM") Require(copy.duration == 20);
                    if (skill.Key == "MH_SHAMAN_LINK" || skill.Key == "MH_SHAMAN_TIDE")
                        Require(copy.getTotalCooldownWhenUsed() == 150 && copy.cooldownRemaining == 0);
                }
            });
            Check("talent tree and mastery round trip", () =>
            {
                var nodes = TalentDataController.TDM.talentData.Talents.Where(t => t.Type == Shaman.Type).ToArray();
                Require(nodes.Length == 38 && nodes.Select(t => t.tier).Distinct().Count() == 10);
                Require(nodes.All(t => t.Icon != null && t.masteryAttributes.Length == t.maxLevel));
                var key = nodes[0].Key;
                var player = new PlayerData
                {
                    SkillTreeSaveData = new List<SkillTreeSaveInfo> { new SkillTreeSaveInfo { skillTreeNodekey = key, currentLevel = 2 } },
                    masteryInfo = new List<MasterySaveInfo> { new MasterySaveInfo(Shaman.Type) { level = 4, currentExp = 34 } },
                    TalentMasterySaveInfo = new List<TalentMasterySaveInfo> { new TalentMasterySaveInfo { talentKey = key, currentLevel = 1 } }
                };
                var saved = DataSaver.Encrypt(player.SaveToString());
                var copy = JsonUtility.FromJson<PlayerData>(DataSaver.Decrypt(saved));
                var mastery = copy.masteryInfo.Single(m => m.classType == Shaman.Type);
                Require(mastery.level == 4 && mastery.currentExp == 34);
                Require(copy.TalentMasterySaveInfo.Single(m => m.talentKey == key).currentLevel == 1);
                Require(copy.SkillTreeSaveData.Single(t => t.skillTreeNodekey == key).currentLevel == 2);
            });
            Check("boss template isolation", () =>
            {
                var source = BossDataController.BDM.getBossByKey("AURDON", false);
                var copy = ContentRegistry.CloneBoss(source, "MH_TEST_ONLY");
                Require(copy.Key != source.Key && !ReferenceEquals(copy.depthLoot, source.depthLoot));
                Require(copy.Difficulties.Length > 0 && copy.Difficulties.Length == source.Difficulties.Length);
                for (int i = 0; i < copy.Difficulties.Length; i++)
                    Require(!ReferenceEquals(copy.Difficulties[i].SkillList, source.Difficulties[i].SkillList));
            });
            Check("equipment registration and rolls", () =>
            {
                var adm = ArtifactDataController.ADM;
                foreach (var item in ShamanGear.Items.Values)
                {
                    var artifact = adm.artifactData.artifactsMap[item.Key];
                    if (artifact.PurchasePrice != item.Price || artifact.Icon == null || !adm.baseArtifactSearchStringMap.ContainsKey(item.Key))
                        throw new InvalidOperationException($"{item.Key}: price={artifact.PurchasePrice}, icon={artifact.Icon != null}, searchable={adm.baseArtifactSearchStringMap.ContainsKey(item.Key)}");
                    if (item.Boss == null)
                        Require(BossDataController.BDM.getBossByKey(artifact.droppedBossName, false).depthLoot.Contains(item.Key));
                    var attrs = AttributesManager.ATRM.getArtifactBaseAttributes(artifact, null, false, false, false);
                    Require(attrs.Count == item.Stats.Length && attrs.All(a => a.isUpgradeAble && a.T3_MIN < a.T3_MAX));
                }
            });
            Check("Normal drops and Divine upgrades", () =>
            {
                var adm = ArtifactDataController.ADM;
                var starters = ShamanGear.Items.Values.Where(i => i.Boss != null && !i.IsDivine).ToArray();
                Require(starters.Length == 4);
                foreach (var item in starters)
                {
                    var artifact = adm.artifactData.artifactsMap[item.Key];
                    var level = LevelDataController.LDM.getLevelContainingArtifact(item.Key);
                    Require(level.Difficulties[0].Bosses.Contains(item.Boss));
                    Require(level.Difficulties[0].Loot.Count(k => k == item.Key) == 1 && artifact.DropRate > 0);
                    var divine = adm.getDivineVersion(artifact);
                    Require(divine.isDivine && divine.Key == item.Key + ShamanGear.Divine && divine.DropRate == 0);
                    Require(adm.getNoneDivineVersion(divine).Key == item.Key);
                    Require(artifact.PurchaseMat == "CURSED_SOUL" && divine.PurchaseMat == "DIVINATION_SPHERE");
                    Require(!level.Difficulties.Any(d => d.Loot.Contains(divine.Key)));
                    foreach (var gear in new[] { artifact, divine })
                        Require(MaterialDataController.MATDM.getMaterialByKey(gear.PurchaseMat) != null);
                }
            });
        }

        private static void Require(bool value)
        {
            if (!value) throw new InvalidOperationException("Unexpected game data");
        }

        private static void Check(string name, Action test)
        {
            try
            {
                test();
                MiniHealerImprovementModPlugin.LogSource.LogInfo("Shaman check passed: " + name);
            }
            catch (Exception ex)
            {
                MiniHealerImprovementModPlugin.LogSource.LogError("Shaman check failed: " + name + " " + ex);
            }
        }
    }
}
