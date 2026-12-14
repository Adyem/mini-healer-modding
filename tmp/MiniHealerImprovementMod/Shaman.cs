using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;
using static MiniHealerImprovementMod.ShamanTalents;
using Mastery = MiniHealerImprovementMod.ShamanMasteries;

namespace MiniHealerImprovementMod
{
    [HarmonyPatch]
    internal sealed class Shaman
    {
        internal const Talent.ClassType Type = (Talent.ClassType)6;
        private const string Prefix = "MH_SHAMAN_";
        private static readonly ConditionalWeakTable<BattleManager, Shaman> Battles =
            new ConditionalWeakTable<BattleManager, Shaman>();

        private readonly BattleManager battle;
        private readonly TotemRules totem = new TotemRules();
        private readonly TotemHud hud = new TotemHud();
        private readonly TotemBuff totemBuff = new TotemBuff();
        private Skill activeSkill;
        private Character shieldTarget;
        private Skill shield;
        private int charges;
        private int pulses;
        private int stormHits;
        private int waves;
        private float quickCast;

        internal static bool Protected(BattleManager battle, Character target) =>
            battle != null && target != null && Battles.TryGetValue(battle, out var state) &&
            state.shieldTarget == target && state.charges > 0;

        [HarmonyPostfix, HarmonyPatch(typeof(Skill), "getTotalCastTime")]
        private static void QuickCast(Skill __instance, BattleManager __1, ref float __result)
        {
            if (__instance.classType == Type && __1 != null && Battles.TryGetValue(__1, out var state)
                && state.quickCast > 0) __result /= 1.2f;
        }
        private readonly Dictionary<Character, Hot> tides = new Dictionary<Character, Hot>();
        private sealed class Hot
        {
            internal Skill Skill;
            internal float Next = 2;
            internal int Ticks = 4;
            internal int Extensions;
        }

        private Shaman(BattleManager manager)
        {
            battle = manager;
            manager.OnBattleManagerUpdate += Update;
            manager.OnPartyMemberPreAttack += Stormlash;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(BattleManager), "stopAllActions")]
        private static void Clear(BattleManager __instance)
        {
            if (!Battles.TryGetValue(__instance, out var state)) return;
            __instance.OnBattleManagerUpdate -= state.Update;
            __instance.OnPartyMemberPreAttack -= state.Stormlash;
            state.RemoveShield();
            state.hud.Hide();
            state.totemBuff.Clear();
            Battles.Remove(__instance);
        }

        internal static IEnumerable<Skill> Skills(SkillData data)
        {
            Skill Make(string key, string name, int mana, float cast, float cd,
                string description, Totem kind = Totem.None)
            {
                var isTotem = kind != Totem.None;
                var source = data.skillsMap[isTotem ? "RESTORATION_TOTEM" : "LESSER_HEAL"];
                var skill = new Skill(source);
                // The native copy constructor includes the original spell's event handlers.
                foreach (var field in AccessTools.GetDeclaredFields(typeof(Skill)))
                    if (!field.IsStatic && typeof(Delegate).IsAssignableFrom(field.FieldType))
                        field.SetValue(skill, null);

                skill.Key = Prefix + key;
                skill.SkillName = name;
                skill.Description = skill.ShortDescription = Summaries[key];
                skill.canCriticallyHeal = false;
                skill.durationMulti = 1;
                skill.duration = key == "RIPTIDE" ? 8 : TotemRules.Duration(kind);
                skill.isHealingspell = kind != Totem.ManaTide && kind != Totem.Stormlash;
                if (kind == Totem.ManaTide)
                    skill.tags = new[] { Tag.SKILL_MANA, Tag.SKILL_DURATION };
                else if (kind == Totem.Stormlash)
                    skill.tags = new[] { Tag.SKILL_BUFF, Tag.SKILL_Lightning, Tag.SKILL_DURATION };
                else if (key == "RIPTIDE")
                    skill.tags = new[] { Tag.SKILL_HEALING, Tag.SKILL_HEAL_OVER_TIME, Tag.SKILL_DURATION };
                else if (key == "EARTH")
                    skill.tags = new[] { Tag.SKILL_HEALING, Tag.SKILL_BUFF };
                else if (key == "CHAIN")
                    skill.tags = new[] { Tag.SKILL_HEALING, Tag.SKILL_AREA_OF_EFFECT };
                skill.useImgResourcePath = false;
                skill.Icon = ShamanIcons.Spell(key);
                skill.isBase = false;
                skill.isLocked = false;
                skill.isCastable = true;
                skill.unlockLevel = 1;
                skill.talentInvestmentPointsNeeded = UnlockPoints[key];
                skill.requiredTalentKeys = new List<string>();
                skill.requiredArtifactKeys = new List<string>();
                skill.manaCost = mana;
                skill.castTime = cast;
                skill.castTimePerLevel = 0;
                skill.initalCooldown = skill.cooldownRemaining = 0;
                skill.baseCooldownWhenUsed = cd;
                skill.minimumCD = cd == TotemRules.EmergencyCooldown ? cd : 0;
                skill.canCooldown = true;
                skill.OnGetDetailedDesc += (s, c, preview) =>
                {
                    var bonus = LevelBonus(s);
                    return description + (isTotem ? "\nOne totem at a time. Totem Effect: +" + TotemEffect + "%" : "") +
                        "\nSkill potency: +" + bonus + "%" + (preview ? " -> +" + (bonus + 2) + "%" : "");
                };
                skill.OnCast += (caster, targets, s, manager, enemy, amount) =>
                {
                    if (manager == null || caster != manager.Healer) return;
                    Battles.GetValue(manager, b => new Shaman(b)).Cast(s, targets, kind);
                };
                return skill;
            }

            yield return Make("WAVE", "Healing Wave", 35, 1.8f, 0,
                "Heal one ally for 140% of heal power.");
            yield return Make("CHAIN", "Chain Heal", 65, 1.5f, 4,
                "Heal an ally for 100% of heal power, bouncing to two injured allies for 70% and 49%.");
            yield return Make("RIPTIDE", "Riptide", 40, 0, 6,
                "Heal for 60% of heal power, then 20% every 2s for 8s.");
            yield return Make("EARTH", "Earth Shield", 45, 0, 8,
                "The next 5 hits on this ally heal them for 35% of heal power. One shield at a time.");
            yield return Make("STREAM", "Healing Stream Totem", 50, 0, 6,
                "Heal the most injured ally for 40% of heal power every 2s for 20s.", Totem.HealingStream);
            yield return Make("TIDE", "Mana Tide Totem", 0, 0, TotemRules.EmergencyCooldown,
                "Restore 4% maximum mana every 2s for 10s.", Totem.ManaTide);
            yield return Make("LINK", "Spirit Link Totem", 35, 0, TotemRules.EmergencyCooldown,
                "Equalize health, then heal each ally for 20% of heal power. Every 1s for 6s, equalize again and heal each for 5% of heal power.", Totem.SpiritLink);
            yield return Make("STORM", "Stormlash Totem", 55, 0, 6,
                "Party attacks deal bonus lightning damage equal to 20% of heal power for 20s.", Totem.Stormlash);
        }

        private static readonly Dictionary<string, string> Summaries = new Dictionary<string, string>
        {
            ["WAVE"] = "A powerful single-target heal.",
            ["CHAIN"] = "Healing jumps between injured allies.",
            ["RIPTIDE"] = "An instant heal followed by periodic healing.",
            ["EARTH"] = "A protective charm that heals when struck.",
            ["STREAM"] = "Summon a totem that tends to wounded allies.",
            ["TIDE"] = "Summon a totem that replenishes mana.",
            ["LINK"] = "Share the party's health, then heal each ally.",
            ["STORM"] = "Infuse party attacks with lightning."
        };

        private static int LevelBonus(Skill skill) => PlayerDataController.PDM?.currentPlayerData == null ? 0 :
            2 * Math.Max(0, PlayerDataController.PDM.getCurrentSkillLevel(skill.Key, true) - 1);

        private static readonly Dictionary<string, int> UnlockPoints = new Dictionary<string, int>
        {
            ["WAVE"] = 4, ["STREAM"] = 4, ["RIPTIDE"] = 8, ["CHAIN"] = 12,
            ["EARTH"] = 16, ["STORM"] = 20, ["TIDE"] = 24, ["LINK"] = 28
        };

        private static int TotemEffect
        {
            get
            {
                var player = PlayerDataController.PDM;
                if (player?.currentPlayerData == null) return 0;
                var mastery = player.currentPlayerData.masteryInfo?.Find(m => m.classType == Type);
                return (mastery?.level ?? 0) + 3 * Rank("CARVING") + 4 * Rank("SPIRIT") +
                    player.getEquippedArtifacts(false).Sum(a => a?.Key == StormheartCarapaceMod.StormheartCarapaceKey
                        ? StormheartCarapaceMod.TotemEffectPercent : 0);
            }
        }

        private double Power => Math.Max(1, OtherGameDataController.getCurrentHealPower(battle));
        private double Effect => (1 + TotemEffect / 100.0) * (1 + LevelBonus(activeSkill) / 100.0);
        private static bool Eligible(Character c) => c != null && !c.isEnemy && !c.isDead &&
            c.currentHealth > 0 && c.maxHealth > 0 && c.canBeHealed;
        private IEnumerable<Character> Party => battle.currentCharacters.Where(Eligible).Distinct();
        private IEnumerable<Character> Injured => Party.Where(c => c.currentHealth < c.maxHealth)
            .OrderBy(c => (double)c.currentHealth / c.maxHealth);

        private void Heal(Character target, Skill skill, double amount)
        {
            if (!Eligible(target)) return;
            if (skill != activeSkill) amount *= 1 + LevelBonus(skill) / 100.0;
            if (target.currentHealth < target.maxHealth * .3) amount *= 1 + .15 * Rank("RESCUE");
            if (skill.Key == Prefix + "RIPTIDE" && totem.Active == Totem.Stormlash)
                amount *= 1 + .1 * Rank("RAINSTORM");
            target.heal(new HealData { Amount = Math.Max(1L, (long)Math.Round(amount)),
                associatedSkill = skill, HealingSource = battle.Healer, canCrit = false });
        }

        private void SpiritLink(bool initial)
        {
            var allies = Party.ToArray();
            if (allies.Length == 0) return;
            var shares = TotemRules.Share(allies.Select(c => c.currentHealth).ToArray(),
                allies.Select(c => c.maxHealth).ToArray());
            for (int i = 0; i < allies.Length; i++) allies[i].currentHealth = shares[i];
            var amount = Power * (initial ? .20 : .05) * Effect * (1 + .2 * Rank("LINK"));
            if (Mastery.Active("LINK") && shares.Sum(h => (double)h) < .35 * allies.Sum(c => (double)c.maxHealth))
                amount *= 2;
            foreach (var ally in allies) Heal(ally, activeSkill, amount);
        }

        private void Cast(Skill skill, List<Character> targets, Totem kind)
        {
            if (kind != Totem.None)
            {
                activeSkill = skill;
                var replacing = totem.Active != Totem.None;
                stormHits = 0;
                if (totem.Active != Totem.None && Rank("RECALL") > 0)
                    battle.ManaManager.addMana((int)(battle.ManaManager.healerMaxMana * .01 * Rank("RECALL")), true);
                pulses = 0;
                if (totem.Active != Totem.None && ShamanGear.Equipped(ShamanGear.Gloves)) quickCast = 6;
                totem.Place(kind, 5 * Rank("PULSE") + (ShamanGear.Equipped(ShamanGear.Helm) ? 20 : 0));
                hud.Show(battle, totem);
                totemBuff.Show(battle.Healer, skill, totem);
                if (kind == Totem.SpiritLink) SpiritLink(initial: true);
                if (replacing && Mastery.Active("RECALL"))
                    Heal(Injured.FirstOrDefault(), skill, Power * .3);
                var awakening = Rank("ANCESTORS");
                if (awakening > 0)
                {
                    foreach (var ally in Party.ToArray()) Heal(ally, skill, Power * .2 * awakening);
                    if (Mastery.Active("ANCESTORS"))
                        Heal(Injured.FirstOrDefault(), skill, Power * .2 * awakening);
                }
                return;
            }
            var target = targets?.FirstOrDefault(Eligible);
            if (target == null) return;
            switch (skill.Key)
            {
                case Prefix + "WAVE":
                    var wave = Power * 1.4 * (1 + .1 * Rank("WAVE") +
                        (totem.Active == Totem.HealingStream ? .1 * Rank("TIDAL") : 0));
                    Heal(target, skill, wave);
                    if (Mastery.Active("WAVE"))
                        Heal(Injured.FirstOrDefault(c => c != target), skill, wave * .2);
                    var reed = ShamanGear.Tier(ShamanGear.Reed);
                    if (reed > 0 && ++waves % 3 == 0)
                    {
                        battle.ManaManager.addMana(Math.Max(1, battle.ManaManager.healerMaxMana * reed / 100), true);
                        if (reed == 2) Heal(Injured.FirstOrDefault(c => c != target), skill, wave * .5);
                    }
                    if (tides.TryGetValue(target, out var tide))
                    {
                        var foam = ShamanGear.Tier(ShamanGear.Foam);
                        if (foam > 0) Heal(target, tide.Skill, RiptideTick);
                        if (foam == 2 && tide.Extensions < 3)
                        {
                            tide.Extensions++;
                            tide.Ticks++;
                        }
                    }
                    break;
                case Prefix + "CHAIN":
                    var chain = Power * (1 + .08 * Rank("CHAIN") +
                        (totem.Active == Totem.ManaTide ? .1 * Rank("TRANCE") : 0));
                    Heal(target, skill, chain);
                    var bounces = 2 + Rank("REACH") + (ShamanGear.Equipped(ShamanGear.Staff) ? 1 : 0);
                    var bounced = false;
                    var spreads = tides.TryGetValue(target, out var source) ? ShamanGear.Tier(ShamanGear.Delta) : 0;
                    foreach (var ally in Injured.Where(c => c != target).Take(bounces).ToArray())
                    {
                        if (bounced || !Mastery.Active("REACH"))
                            chain *= Math.Min(1, .7 + .05 * Rank("BOUNCE"));
                        Heal(ally, skill, chain);
                        if (spreads > 0 && !tides.ContainsKey(ally))
                        {
                            // Copy the schedule without granting a fresh extension budget.
                            tides[ally] = new Hot { Skill = source.Skill, Next = source.Next,
                                Ticks = source.Ticks, Extensions = source.Extensions };
                            spreads--;
                        }
                        bounced = true;
                    }
                    if (bounced && Mastery.Active("CHAIN")) Heal(target, skill, chain * .25);
                    break;
                case Prefix + "RIPTIDE":
                    if (tides.ContainsKey(target) && Mastery.Active("RIPTIDE"))
                        Heal(target, skill, RiptideTick);
                    Heal(target, skill, Power * .6 * (1 + .1 * Rank("RIPTIDE")));
                    tides[target] = new Hot { Skill = skill, Ticks = 4 + Rank("FLOW") };
                    break;
                case Prefix + "EARTH":
                    RemoveShield();
                    shieldTarget = target;
                    shield = skill;
                    charges = 5 + Rank("CHARGES");
                    target.OnPartyMemberPostTakeDmg += OnHit;
                    break;
            }
        }

        private void RemoveShield()
        {
            if (shieldTarget != null) shieldTarget.OnPartyMemberPostTakeDmg -= OnHit;
            shieldTarget = null;
        }

        private void OnHit(Character ally, DamageData damage)
        {
            if (damage.Amount <= 0 || !Eligible(ally)) return;
            if (--charges == 0) RemoveShield();
            Heal(ally, shield, Power * .35 * (1 + .1 * Rank("EARTH") +
                (totem.Active == Totem.SpiritLink ? .1 * Rank("ROCK") : 0)));
            if (charges == 0 && Mastery.Active("EARTH"))
                foreach (var other in Party.Where(c => c != ally).ToArray()) Heal(other, shield, Power * .2);
        }

        private void Stormlash(Character source, Character target, List<DamageData> hits)
        {
            if (totem.Active != Totem.Stormlash || source == null || source.isEnemy || hits == null) return;
            var bonus = 1 + .12 * Rank("STORM") + (source == battle.Healer ? .1 * Rank("BOLT") : 0);
            if (++stormHits % 4 == 0 && Mastery.Active("STORM")) bonus *= 2;
            hud.Flash();
            hits.Add(new DamageData { DamageSource = source, Amount = (int)(Power * .2 * Effect * bonus),
                element = DamageData.DamageElement.Lightning });
        }

        private void TotemTick(Totem kind)
        {
            hud.Flash();
            if (kind == Totem.SpiritLink)
            {
                SpiritLink(initial: false);
                return;
            }
            var strength = Effect * (++pulses % 5 == 0 ? 1 + .25 * Rank("SURGE") : 1);
            ApplyPulse(kind, strength);
            if (ShamanGear.Equipped(ShamanGear.Ring) && UnityEngine.Random.value < .2f)
                ApplyPulse(kind, strength);
        }

        private void ApplyPulse(Totem kind, double strength)
        {
            if (kind == Totem.HealingStream)
            {
                var targets = Injured.Take(2).ToArray();
                var amount = Power * .4 * strength * (1 + .1 * Rank("STREAM"));
                if (pulses == 1 && Mastery.Active("STREAM")) amount *= 2;
                Heal(targets.FirstOrDefault(), activeSkill, amount);
                if (targets.Length == 2 && Rank("ECHO") > 0)
                    Heal(targets[1], activeSkill, amount * .1 * Rank("ECHO"));
                if (pulses % 3 == 0)
                {
                    var bell = ShamanGear.Tier(ShamanGear.Bell);
                    if (bell > 0)
                        foreach (var ally in Party.ToArray())
                            Heal(ally, activeSkill, Power * strength * (bell == 2 ? .25 : .1));
                }
            }
            if (kind == Totem.ManaTide)
            {
                battle.ManaManager.addMana((int)Math.Round(battle.ManaManager.healerMaxMana * .04 *
                    strength * (1 + .05 * Rank("TIDE"))), true);
                if (Mastery.Active("TIDE")) Heal(Injured.FirstOrDefault(), activeSkill, Power * .15 * strength);
            }
        }

        private double RiptideTick => Power * .2 * (1 + .15 * Rank("AFTER"));

        private void Update(BattleManager manager)
        {
            var elapsed = Time.deltaTime;
            if (elapsed <= 0) return;
            if (quickCast > 0) quickCast -= elapsed;
            totem.Advance(elapsed, TotemTick);
            hud.Refresh(totem);
            totemBuff.Refresh(totem);
            if (shieldTarget != null && shieldTarget.isDead) RemoveShield();
            if (tides.Count == 0) return;
            foreach (var pair in tides.ToArray())
            {
                var hot = pair.Value;
                hot.Next -= elapsed;
                while (hot.Next <= 0 && hot.Ticks > 0)
                {
                    hot.Next += 2;
                    hot.Ticks--;
                    var amount = RiptideTick;
                    Heal(pair.Key, hot.Skill, amount);
                    if (hot.Ticks == 0 && Mastery.Active("FLOW"))
                        Heal(Injured.FirstOrDefault(c => c != pair.Key), hot.Skill, amount);
                    if (ShamanGear.Equipped(ShamanGear.Chest))
                        Heal(Injured.FirstOrDefault(c => c != pair.Key), hot.Skill, amount * .5);
                }
                if (hot.Ticks == 0 || !Eligible(pair.Key)) tides.Remove(pair.Key);
            }
        }
    }
}
