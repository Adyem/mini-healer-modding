using System;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MiniHealerImprovementMod
{
    [HarmonyPatch]
    internal sealed class ExtremeBattle
    {
        private static readonly ConditionalWeakTable<BattleManager, ExtremeBattle> Runs =
            new ConditionalWeakTable<BattleManager, ExtremeBattle>();
        private ExtremeEncounter spec;
        private GameObject canvas;
        private TextMeshProUGUI label;
        private float remaining;
        private int round, echoes, shown;
        private Character mark;
        private bool furious;
        private int healsLogged;

        // Enemy heals bypass BattleLogManager. Trace a short sample for Eclipse only.
        [HarmonyPatch(typeof(Character), "heal")]
        private static class EclipseHealTrace
        {
            private static void Prefix(Character __instance, out long __state)
            {
                __state = __instance.isEnemy ? __instance.currentHealth : -1;
            }

            private static void Postfix(Character __instance, HealData __0, long __state)
            {
                if (__state < 0 || !__0.showTextPopUp || __0.Amount <= 0 ||
                    __instance.BattleManager == null ||
                    !Runs.TryGetValue(__instance.BattleManager, out var run) ||
                    run.spec.Pattern != Pattern.Twins || run.healsLogged >= 12 ||
                    !run.spec.Keys.Contains(__instance.BossObj?.Key)) return;

                run.healsLogged++;
                var source = __0.HealingSource;
                var caller = source == null ? "unknown" : source.BossObj?.Key ?? source.name;
                MiniHealerImprovementModPlugin.LogSource.LogInfo(
                    $"Eclipse heal: {__instance.BossObj.Key} +{__0.Amount}, HP {__state}->{__instance.currentHealth}, " +
                    $"source={caller}, skill={__0.associatedSkill?.Key}, artifact={__0.associatedArtifactKey}, " +
                    $"talent={__0.associatedTalentKey}, reversed={__0.reverseAlreadyConverted}, " +
                    $"stack={new System.Diagnostics.StackTrace(1, false)}");
            }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(BattleManager), "spawnBoss")]
        private static void Begin(BattleManager __instance)
        {
            End(__instance);
            var encounter = ExtremeMode.ForBattle(__instance);
            if (encounter == null) return;
            var state = new ExtremeBattle(encounter);
            Runs.Add(__instance, state);
            __instance.OnBattleManagerUpdate += state.Tick;
            MiniHealerImprovementModPlugin.LogSource.LogInfo("Extreme: " + encounter.Name);
        }

        [HarmonyPostfix, HarmonyPatch(typeof(UtilsManager), "getBossCharacterByBoss")]
        private static void Scale(BattleManager __0, Boss __2, int __3, bool __4, Character __result)
        {
            if (__0 == null || __4 || __3 != 2 || __result == null || !Runs.TryGetValue(__0, out var state)
                || !state.spec.Keys.Contains(__2.Key)) return;
            var total = LevelDataController.LDM.CurrentLevel.Difficulties[2].BossesObj
                .Where(b => state.spec.Keys.Contains(b.Key)).Sum(b => b.Difficulties[2].BaseHealth);
            if (total <= 0) return;
            state.spec.Scale(__result, __2.Difficulties[2], total);
            MiniHealerImprovementModPlugin.LogSource.LogInfo($"Extreme {__2.Key}: {__result.maxHealth} HP, {__result.baseSpellPower} SP");
        }

        [HarmonyPrefix, HarmonyPatch(typeof(BattleManager), "stopAllActions")]
        private static void End(BattleManager __instance)
        {
            if (!Runs.TryGetValue(__instance, out var state)) return;
            __instance.OnBattleManagerUpdate -= state.Tick;
            Runs.Remove(__instance);
            if (state.canvas != null) UnityEngine.Object.Destroy(state.canvas);
        }

        private void CreateBanner(BattleManager battle)
        {
            canvas = new GameObject("Extreme mechanic", typeof(Canvas), typeof(CanvasScaler));
            canvas.transform.SetParent(battle.transform, false);
            var overlay = canvas.GetComponent<Canvas>();
            overlay.renderMode = RenderMode.ScreenSpaceOverlay;
            overlay.sortingOrder = 4;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1;
            var panel = ExtremeMode.Panel(canvas.transform, "Warning", 408, 52, -139);
            panel.raycastTarget = false;
            label = ExtremeMode.Label(panel, battle.currentEnemyModsText);
        }

        internal static bool Targeted(Pattern pattern, int index, int round, double hp, bool marked, bool healer)
        {
            switch (pattern)
            {
                case Pattern.Mark:
                case Pattern.Hunt: return marked;
                case Pattern.Healer: return healer;
                case Pattern.Twins: return index % 2 == round % 2;
                case Pattern.Triage: return hp < .70;
                default: return true;
            }
        }

        private static bool Alive(Character c) => c != null && !c.isDead && c.currentHealth > 0;
        private static double Ratio(Character c) => (double)c.currentHealth / c.maxHealth;

        internal ExtremeBattle(ExtremeEncounter encounter)
        {
            spec = encounter;
            remaining = 6;
            shown = -1;
        }

        private static void Hit(Character target, DamageData damage) => target.damage(damage);
        private void Tick(BattleManager battle) => Advance(battle, Time.deltaTime, Hit);

        internal void Advance(BattleManager battle, float delta, Action<Character, DamageData> hit)
        {
            if (!battle.engaged || battle.playerDefeated || battle.allBossAlreadyDefeated || delta <= 0) return;
            remaining -= delta;
            var seconds = (int)Math.Ceiling(remaining);
            if (seconds == shown && remaining > 0) return;
            shown = seconds;
            Character source = null;
            long hp = 0, max = 0;
            foreach (var container in battle.allEnemiesContainers)
            {
                var body = container?.BossCharacterObj;
                if (body == null || !spec.Keys.Contains(body.BossObj?.Key)) continue;
                max += body.maxHealth;
                if (!Alive(body)) continue;
                hp += body.currentHealth;
                if (source == null) source = body;
            }
            if (source == null) { remaining = Math.Max(1, remaining); return; }
            if (hp < max * .4) furious = true;
            var party = battle.currentCharacters.Where(c => Alive(c) && !c.isEnemy).Distinct().ToArray();
            if (party.Length == 0) return;
            if (spec.Pattern == Pattern.Mark && !Alive(mark)) mark = party[round % party.Length];
            if (spec.Pattern == Pattern.Hunt) mark = party.OrderBy(Ratio).First();
            if (label == null) CreateBanner(battle);
            if (remaining <= 0)
            {
                var fraction = spec.Percent * .01;
                if (spec.Pattern == Pattern.Split) fraction = Math.Min(.70, fraction * 4 / party.Length);
                var element = spec.Pattern == Pattern.Twins && round % 2 == 1
                    ? (spec.Element == DamageData.DamageElement.Fire ? DamageData.DamageElement.Ice : DamageData.DamageElement.Fire)
                    : spec.Element;
                for (int i = 0; i < party.Length; i++)
                {
                    var c = party[i];
                    if (!Targeted(spec.Pattern, i, round, Ratio(c), c == mark, c == battle.Healer)) continue;
                    hit(c, new DamageData { DamageSource = source, DamageSourceName = spec.Name,
                        Type = DamageData.DamageType.Skill, element = element, isDodgeable = false, isBlockable = false,
                        canCriticallyStrike = false, Amount = (int)Math.Round(c.maxHealth * fraction) });
                    if (battle.playerDefeated || battle.allBossAlreadyDefeated || canvas == null) return;
                }
                if (spec.Pattern == Pattern.Cascade && ++echoes < 3) remaining = 1.25f;
                else
                {
                    echoes = 0;
                    round++;
                    mark = null;
                    remaining = spec.Interval * (furious ? .75f : 1);
                }
                shown = -1;
                return;
            }
            var hint = spec.Hint;
            if (mark != null) hint += ": " + mark.characterName;
            if (spec.Pattern == Pattern.Twins)
                hint = "Shield " + string.Join(" + ", party.Where((c,i) => i % 2 == round % 2).Select(c => c.characterName));
            label.color = seconds <= 3 ? new Color32(255, 116, 95, 255) : new Color32(255, 215, 149, 255);
            label.text = (furious ? "EXTREME  /  FURY" : "EXTREME") + "   " + spec.Name + "   " + seconds +
                "s\n<size=80%>" + hint + "</size>";
        }
    }
}
