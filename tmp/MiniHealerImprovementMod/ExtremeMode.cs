using System;
using System.Linq;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MiniHealerImprovementMod
{
    [HarmonyPatch]
    internal static class ExtremeMode
    {
        internal const string FinalQuest = "QUEST_DEFEAT_ALL_GUARDIANS";
        private static ExtremeEncounter selected, armed;
        private static PlayerData player;
        private static Button toggle;
        private static TextMeshProUGUI label;
        internal static bool Preview => selected != null && Valid(selected);

        internal static bool Unlocked(PlayerData data) =>
            data?.QuestSaveInfos?.Any(q => q != null && q.key == FinalQuest &&
                q.completionStatus == Quest.CompletionStatus.FINSIHED) == true;

        private static PlayerData Current => PlayerDataController.PDM?.currentPlayerData;
        private static ExtremeEncounter Encounter
        {
            get
            {
                var levels = LevelDataController.LDM;
                if (levels == null || (levels.CurrentDungeon?.Id ?? 0) != 0) return null;
                return ExtremeEncounter.Find(levels.CurrentLevel);
            }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(LevelDescriptionModalController), "showLevelModal")]
        private static void ResetSelection()
        {
            selected = armed = null;
            player = null;
            if (toggle != null) toggle.gameObject.SetActive(false);
        }

        [HarmonyPrefix, HarmonyPatch(typeof(LevelDescriptionModalController), "showDungeonModal")]
        private static void Dungeon() => ResetSelection();

        [HarmonyPrefix, HarmonyPatch(typeof(PlayerDataController), "LoadPlayerData")]
        private static void Load() => ResetSelection();

        [HarmonyPostfix, HarmonyPatch(typeof(LevelDescriptionModalController), "showLevelModal")]
        private static void Show(LevelDescriptionModalController __instance)
        {
            var spec = Encounter;
            if (spec == null) return;
            var head = __instance.InsaneHead;
            if (toggle == null || toggle.transform.parent != head.transform.parent)
            {
                toggle = CloneButton(head, __instance.BrutalHead);
                toggle.onClick.AddListener(() => Select(__instance));
                label = toggle.GetComponentInChildren<TextMeshProUGUI>(true);
            }
            toggle.gameObject.SetActive(true);
            Render();
        }

        internal static Button CloneButton(Image insane, Image brutal)
        {
            var icon = UnityEngine.Object.Instantiate(insane, insane.transform.parent, false);
            icon.name = "EXTREME";
            var step = insane.rectTransform.anchoredPosition - brutal.rectTransform.anchoredPosition;
            icon.rectTransform.anchoredPosition = insane.rectTransform.anchoredPosition + step;
            icon.transform.Find("Star")?.gameObject.SetActive(false);
            var button = icon.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            button.targetGraphic = icon;
            button.transition = Selectable.Transition.None;
            var caption = icon.GetComponentInChildren<TextMeshProUGUI>(true);
            var localization = caption.GetComponent<LocalizedText>();
            if (localization != null) localization.enabled = false;
            caption.rectTransform.sizeDelta += new Vector2(35, 0);
            caption.text = "Extreme";
            return button;
        }

        private static void Select(LevelDescriptionModalController modal)
        {
            var spec = Encounter;
            if (spec == null || !Unlocked(Current) || selected != null) return;
            modal.ChangeDifficulty(2);
            Choose(spec);
            modal.LevelLockBtn.SetActive(false);
            modal.LevelStartBtn.SetActive(true);
            modal.LevelModalSuggestedLevel.text = "Extreme   Lv. 90   /   " + spec.Health / 1000000 + "M HP";
            modal.updateLootView();
            Render();
        }

        internal static void Choose(ExtremeEncounter spec)
        {
            selected = spec;
            player = Current;
        }

        private static void Render()
        {
            toggle.interactable = Unlocked(Current);
            toggle.image.color = !toggle.interactable ? OtherGameDataController.GreyColor :
                selected == null ? new Color32(196, 123, 108, 255) : new Color32(255, 139, 102, 255);
            toggle.transform.localScale = Vector3.one * (selected == null ? 1.2f : 1.6f);
            label.color = selected == null ? OtherGameDataController.GreyColor : OtherGameDataController.WhiteColor;
            label.text = toggle.interactable ? "Extreme" : "Extreme\n<size=70%>Finish Guardians</size>";
        }

        // Insane is only the backing index. Suppress its selection tween while Extreme is active.
        [HarmonyPostfix, HarmonyPatch(typeof(LevelDescriptionModalController), "LateUpdate")]
        private static void Highlight(LevelDescriptionModalController __instance)
        {
            if (selected == null || toggle == null || !toggle.gameObject.activeInHierarchy) return;
            __instance.InsaneHead.transform.localScale = Vector3.one * 1.2f;
            __instance.InsaneHead.color = __instance.InsaneText.color = OtherGameDataController.GreyColor;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(LevelDescriptionModalController), "ChangeDifficulty")]
        internal static void NativeDifficulty()
        {
            selected = armed = null;
            if (toggle != null && toggle.gameObject.activeSelf && Encounter != null) Render();
        }

        [HarmonyPrefix, HarmonyPatch(typeof(LevelDescriptionModalController), "startLevel")]
        private static bool Start(LevelDescriptionModalController __instance)
        {
            armed = null;
            if (selected == null) return true;
            return __instance.LevelStartBtn.activeInHierarchy && Arm();
        }

        internal static bool Arm()
        {
            if (!Valid(selected)) return false;
            armed = selected;
            return true;
        }

        private static bool Valid(ExtremeEncounter spec) => spec != null && spec == Encounter &&
            ReferenceEquals(player, Current) && Unlocked(Current) &&
            LevelDataController.LDM.getCurrentDifficulty() == Level.DifficultyData.Insane;

        internal static ExtremeEncounter ForBattle(BattleManager battle) =>
            battle != null && !battle.isDungeon && Valid(armed) ? armed : null;

        internal static Image Panel(Transform parent, string name, float width, float height, float y)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            var rect = image.rectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(0, y);
            image.color = new Color32(42, 22, 32, 235);
            return image;
        }

        internal static TextMeshProUGUI Label(Image panel, TextMeshProUGUI source)
        {
            var text = new GameObject("Caption", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            var rect = text.rectTransform;
            rect.SetParent(panel.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(6, 2);
            rect.offsetMax = new Vector2(-6, -2);
            text.raycastTarget = false;
            if (source != null) text.font = source.font;
            text.alignment = TextAlignmentOptions.Center;
            text.enableAutoSizing = true;
            text.fontSizeMin = 10;
            text.fontSizeMax = 23;
            text.color = new Color32(255, 213, 147, 255);
            return text;
        }
    }
}
