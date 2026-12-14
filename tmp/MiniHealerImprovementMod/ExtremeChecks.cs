using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MiniHealerImprovementMod
{
    internal static class ExtremeChecks
    {
        private static bool done;
        private static void Require(bool condition, string reason)
        {
            if (!condition) throw new InvalidOperationException(reason);
        }

        internal static void Run()
        {
            if (done) return;
            done = true;
            var log = MiniHealerImprovementModPlugin.LogSource;
            var temp = new GameObject("Extreme diagnostic");
            temp.SetActive(false);
            try
            {
                var quest = new QuestSaveInfo { key = ExtremeMode.FinalQuest };
                var data = new PlayerData { QuestSaveInfos = new List<QuestSaveInfo> { quest } };
                Require(!ExtremeMode.Unlocked(null) && !ExtremeMode.Unlocked(data), "In progress");
                quest.completionStatus = Quest.CompletionStatus.AWAIT_TURN_IN;
                Require(!ExtremeMode.Unlocked(data), "Not turned in");
                quest.completionStatus = Quest.CompletionStatus.FINSIHED;
                Require(ExtremeMode.Unlocked(data), "Final quest");
                quest.key = "QUEST_FINISH_LOWMORE";
                Require(!ExtremeMode.Unlocked(data), "Wrong quest");
                Image Head(float x)
                {
                    var go = new GameObject("Head", typeof(RectTransform), typeof(Image), typeof(Button));
                    go.transform.SetParent(temp.transform, false);
                    var head = go.GetComponent<Image>();
                    head.rectTransform.anchoredPosition = new Vector2(x, 54);
                    ExtremeMode.Label(head, null);
                    return head;
                }
                var button = ExtremeMode.CloneButton(Head(182.6f), Head(.2f));
                Require(Math.Abs(button.image.rectTransform.anchoredPosition.x - 365) < .01f &&
                    button.GetComponentInChildren<TMPro.TextMeshProUGUI>(true).text == "Extreme", "Fourth skull");
                var body = temp.AddComponent<Character>();
                body.isEnemy = true;
                var count = 0;
                foreach (var level in LevelDataController.LDM.levelData.Levels)
                {
                    var spec = ExtremeEncounter.Find(level);
                    Require((spec != null) == (level.Id >= 1 && level.Id <= 15), "Eligibility " + level.Id);
                    if (spec == null) continue;
                    var bosses = level.Difficulties[2].BossesObj;
                    Require(bosses.Count == spec.Keys.Length, "Boss count " + level.Id);
                    var total = bosses.Sum(b => b.Difficulties[2].BaseHealth);
                    long actual = 0;
                    foreach (var boss in bosses)
                    {
                        var stats = boss.Difficulties[2];
                        body.maxHealth = stats.BaseHealth;
                        body.baseSpellPower = stats.BaseSpellPower;
                        body.baseDamage = stats.PhysicalDmg;
                        body.baseFireDamage = stats.FireDmg;
                        body.baseIceDamage = stats.IceDmg;
                        body.baseLightningDamage = stats.LightningDmg;
                        body.baseNemesisDamage = stats.NemesisDmg;
                        spec.Scale(body, stats, total);
                        Require(body.currentHealth == body.maxHealth && body.maxHealth > stats.BaseHealth &&
                            body.baseSpellPower > stats.BaseSpellPower && body.baseDamage + body.baseFireDamage +
                            body.baseIceDamage + body.baseLightningDamage + body.baseNemesisDamage >
                            stats.PhysicalDmg + stats.FireDmg + stats.IceDmg + stats.LightningDmg + stats.NemesisDmg, boss.Key);
                        actual += body.maxHealth;
                    }
                    Require(Math.Abs(actual - spec.Health) <= 2, spec.Name);
                    CheckRewards(level.Id);
                    Simulate(temp, spec, bosses[0]);
                    log.LogInfo($"Extreme check: {level.Id} {spec.Name} {actual} HP");
                    count++;
                }
                Require(count == 15 && ExtremeEncounter.Campaign.Count == count, "Roster");
                if (Application.isBatchMode) VerifyHandoff(temp);
                log.LogInfo("Extreme checks passed: quest gate, fourth skull, 15 encounters and 30 reward outcomes");
            }
            catch (Exception ex) { log.LogError("Extreme checks failed: " + ex); }
            finally { UnityEngine.Object.Destroy(temp); }
        }

        // Synchronous batch-only transaction: restore all references before the next Unity frame.
        private static void VerifyHandoff(GameObject temp)
        {
            var levels = LevelDataController.LDM;
            var players = PlayerDataController.PDM;
            var originalPlayer = players.currentPlayerData;
            var originalLevel = levels.CurrentLevel;
            var originalDifficulty = levels.currentSelectedDifficulty;
            var originalDungeon = levels.CurrentDungeon;
            var originalMats = OtherGameDataController.materialAcquired;
            var rng = UnityEngine.Random.state;
            try
            {
                var quest = new QuestSaveInfo { key = ExtremeMode.FinalQuest };
                players.currentPlayerData = new PlayerData { QuestSaveInfos = new List<QuestSaveInfo> { quest } };
                levels.CurrentDungeon = null;
                var battle = temp.AddComponent<BattleManager>();
                var lootMethod = HarmonyLib.AccessTools.Method(typeof(BattleManager), "determineArtifactLoot");
                foreach (var level in levels.levelData.Levels.Where(l => ExtremeEncounter.Find(l) != null))
                {
                    levels.CurrentLevel = level;
                    levels.currentSelectedDifficulty = Level.DifficultyData.Insane;
                    var original = level.Difficulties[2].Loot;
                    var saved = original.ToArray();
                    var pool = ExtremeLoot.Pools[level.Id];
                    OtherGameDataController.materialAcquired = new List<OtherGameDataController.MaterialAcquiredData>();
                    quest.completionStatus = Quest.CompletionStatus.AWAIT_TURN_IN;
                    ExtremeMode.Choose(ExtremeEncounter.Find(level));
                    Require(!ExtremeMode.Arm() && !ExtremeMode.Preview, "Locked selection");
                    quest.completionStatus = Quest.CompletionStatus.FINSIHED;
                    Require(ExtremeMode.Arm() && ExtremeLoot.VisibleLoot(original).SequenceEqual(pool), "Preview");
                    var actual = (List<string>)lootMethod.Invoke(battle, null);
                    Require(pool.Contains(actual.Single()) && OtherGameDataController.materialAcquired.Single().num ==
                        ExtremeLoot.Shards(level.Id), "Native victory handoff");
                    ExtremeMode.NativeDifficulty();
                    Require(ExtremeMode.ForBattle(battle) == null && ExtremeLoot.VisibleLoot(original) == original &&
                        original.SequenceEqual(saved), "Insane loot restoration");
                }
                MiniHealerImprovementModPlugin.LogSource.LogInfo("Extreme preview and victory handoff passed for all 15");
            }
            finally
            {
                ExtremeMode.NativeDifficulty();
                ExtremeMode.Choose(null);
                players.currentPlayerData = originalPlayer;
                levels.CurrentLevel = originalLevel;
                levels.currentSelectedDifficulty = originalDifficulty;
                levels.CurrentDungeon = originalDungeon;
                OtherGameDataController.materialAcquired = originalMats;
                UnityEngine.Random.state = rng;
            }
        }

        private static void CheckRewards(int id)
        {
            var pair = ExtremeLoot.Pools[id];
            Require(pair.Length == 2 && pair[0] != pair[1], "Duplicate reward");
            for (int i = 0; i < pair.Length; i++)
            {
                var grants = new List<OtherGameDataController.MaterialAcquiredData>();
                var key = ExtremeLoot.Reward(id, i, grants.Add).Single();
                var gear = ArtifactDataController.ADM.getArtifactByKey(key);
                Require(gear != null && gear.Key == pair[i] && gear.HiddenItemLevel >= 85 && gear.Icon != null, key);
                var mat = grants.Single();
                Require(mat.num == (id + 4) / 5 && mat.key == "GR_ALCHEMY_SHARD" &&
                    MaterialDataController.MATDM.getMaterialByKey(mat.key) != null, "Shard reward");
            }
        }

        private static void Simulate(GameObject root, ExtremeEncounter spec, Boss boss)
        {
            var go = new GameObject(spec.Name);
            go.SetActive(false);
            go.transform.SetParent(root.transform, false);
            var battle = go.AddComponent<BattleManager>();
            Character Actor(bool enemy)
            {
                var actor = new GameObject("Actor");
                actor.transform.SetParent(go.transform, false);
                var c = actor.AddComponent<Character>();
                c.isEnemy = enemy;
                c.maxHealth = c.currentHealth = 100000;
                return c;
            }
            var body = Actor(true);
            body.BossObj = boss;
            body.maxHealth = body.currentHealth = spec.Health;
            battle.allEnemiesContainers = new List<EnemyContainer> { new EnemyContainer { BossCharacterObj = body } };
            var party = Enumerable.Range(0,4).Select(_ => Actor(false)).ToList();
            battle.currentCharacters = party;
            battle.Healer = party[2];
            party[1].currentHealth = 60000;
            var state = new ExtremeBattle(spec);
            var hits = new List<Character>();
            void Hit(Character c, DamageData damage)
            {
                Require(damage.Amount > 0 && damage.Amount <= 70000 && damage.DamageSource == body, spec.Name);
                hits.Add(c);
            }
            battle.engaged = false;
            state.Advance(battle, 10, Hit);
            battle.engaged = true;
            state.Advance(battle, 5, Hit);
            Require(hits.Count == 0, "Early " + spec.Name);
            state.Advance(battle, 1, Hit);
            switch (spec.Pattern)
            {
                case Pattern.Triage:
                case Pattern.Hunt: Require(hits.Single() == party[1], spec.Name); break;
                case Pattern.Mark: Require(hits.Single() == party[0], spec.Name); break;
                case Pattern.Healer: Require(hits.Single() == party[2], spec.Name); break;
                case Pattern.Twins: Require(hits.SequenceEqual(new[] {party[0], party[2]}), spec.Name); break;
                default: Require(hits.Count == 4, spec.Name); break;
            }
            if (spec.Pattern == Pattern.Cascade)
            {
                state.Advance(battle, 1.25f, Hit);
                state.Advance(battle, 1.25f, Hit);
                Require(hits.Count == 12, "Cascade");
            }
            hits.Clear();
            body.currentHealth = spec.Health / 3;
            state.Advance(battle, spec.Interval, Hit);
            Require(hits.Count > 0, "Repeat");
            hits.Clear();
            state.Advance(battle, spec.Interval * .75f, Hit);
            Require(hits.Count > 0, "Fury");
            battle.playerDefeated = true;
            hits.Clear();
            state.Advance(battle, 20, Hit);
            Require(hits.Count == 0, "After defeat");
        }
    }
}
