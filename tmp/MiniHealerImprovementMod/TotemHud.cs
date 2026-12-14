using UnityEngine;
using UnityEngine.UI;

namespace MiniHealerImprovementMod
{
    internal sealed class TotemHud
    {
        private GameObject root;
        private RectTransform carving;
        private RectTransform mana;
        private Texture2D texture;
        private Color32[] pixels;
        private double nextFrame;
        private double flashUntil;
        private bool flash;

        internal void Show(BattleManager battle, TotemRules rules)
        {
            var text = battle.ManaManager?.healerCurrentManaText;
            mana = text != null ? text.rectTransform : null;
            Show(battle.transform, rules);
        }

        internal void Show(Transform parent, TotemRules rules)
        {
            if (root == null)
            {
                root = new GameObject("Shaman Totem", typeof(Canvas), typeof(CanvasScaler));
                root.transform.SetParent(parent, false);
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 5;
                var scaler = root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 1;
                var image = new GameObject("Carving", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                image.raycastTarget = false;
                carving = image.rectTransform;
                carving.SetParent(root.transform, false);
                carving.anchorMin = carving.anchorMax = new Vector2(.5f, 0);
                carving.sizeDelta = new Vector2(TotemArt.Width * 1.5f, TotemArt.Height * 1.5f);
                texture = new Texture2D(TotemArt.Width, TotemArt.Height, TextureFormat.RGBA32, false)
                    { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                image.texture = texture;
                pixels = new Color32[TotemArt.Width * TotemArt.Height];
            }
            Flash();
            Refresh(rules);
        }

        internal void Flash() => flash = true;

        internal void Refresh(TotemRules rules)
        {
            if (texture == null) return;
            if (rules.Active == Totem.None || root == null) { Hide(); return; }
            // Use combat time, including pauses and speed changes.
            var elapsed = TotemRules.Duration(rules.Active) - rules.Remaining;
            if (flash) flashUntil = elapsed + .32;
            else if (elapsed < nextFrame) return;
            flash = false;
            nextFrame = elapsed + 1.0 / 15;
            TotemArt.Draw(pixels, rules.Active, elapsed, flashUntil - elapsed);
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            Position();
        }

        private void Position()
        {
            // Follow the mana orb, not the battlefield or the edge of a letterboxed screen.
            carving.anchoredPosition = new Vector2(144, 96);
            if (mana == null || !mana.gameObject.activeInHierarchy) return;
            var canvas = mana.GetComponentInParent<Canvas>()?.rootCanvas;
            if (canvas == null) return;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var point = RectTransformUtility.WorldToScreenPoint(camera, mana.TransformPoint(mana.rect.center));
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)root.transform,
                point, null, out var local))
            {
                var bounds = ((RectTransform)root.transform).rect;
                carving.anchoredPosition = new Vector2(local.x - 120, Mathf.Max(49, local.y - bounds.yMin - 14));
            }
        }

        internal void Hide()
        {
            if (root != null) Object.Destroy(root);
            if (texture != null) Object.Destroy(texture);
            root = null;
            carving = mana = null;
            texture = null;
            pixels = null;
        }
    }
}
