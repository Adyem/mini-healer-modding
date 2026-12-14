using System;
using System.Collections.Generic;
using UnityEngine.UI;

namespace MiniHealerImprovementMod
{
    internal sealed class TotemBuff
    {
        private Character owner;
        private EffectData effect;
        private int seconds;

        internal void Show(Character healer, Skill skill, TotemRules rules)
        {
            Clear();
            owner = healer;
            effect = Create(skill, rules.Active);
            effect.afflictedSource = healer;
            Refresh(rules);
            healer.AddOngoingEffect(effect);
        }

        internal static EffectData Create(Skill skill, Totem kind)
        {
            var effect = UtilsManager.getGenericSkillEffect(skill, EffectData.EffectType.Buff, false);
            effect.nameOverride = skill.SkillName;
            effect.currentDuration = effect.maxDuration = TotemRules.Duration(kind);
            effect.descriptionOverride = new List<string> { skill.ShortDescription, "" };
            // The generic timer would count down independently and emit extra skill ticks.
            effect.OnUpdate = (target, delta, icon, battle, buff) =>
            {
                if (icon == null) return;
                var overlay = icon.transform.Find("RemainingTimeOverlay")?.GetComponent<Image>();
                if (overlay != null) overlay.fillAmount = 1 - buff.currentDuration / buff.maxDuration;
            };
            return effect;
        }

        internal void Refresh(TotemRules rules)
        {
            if (effect == null) return;
            if (rules.Active == Totem.None) { Clear(); return; }
            effect.currentDuration = (float)rules.Remaining;
            var left = (int)Math.Ceiling(rules.Remaining);
            if (seconds == left) return;
            seconds = left;
            var line = "Time remaining: " + left + "s";
            effect.descriptionOverride[1] = line;
            var lines = effect.Tooltip?.icon_descOverride;
            if (lines != null && lines.Count >= 2) lines[1] = line;
        }

        internal void Clear()
        {
            if (effect == null) return;
            if (owner != null && owner.getOngoingEffects()?.Contains(effect) == true)
                owner.RemoveOngoingEffect(effect);
            owner = null;
            effect = null;
            seconds = 0;
        }
    }
}
