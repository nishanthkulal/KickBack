using Portfolio.Core.Audio;
using Portfolio.Core.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kickback.UI
{
    /// <summary>Programmatic UI builder helpers ensuring consistent GDD tin-sign styling across all screens.</summary>
    public static class UiFactory
    {
        public static string FormatTime(float seconds)
        {
            if (seconds < 0f) seconds = 0f;
            int mins = Mathf.FloorToInt(seconds / 60f);
            float rem = seconds - mins * 60f;
            return $"{mins:00}:{rem:00.00}";
        }

        public static RectTransform CreatePanel(Transform parent, string name, UiTheme theme, Vector2 size, Vector2 anchoredPos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;

            var img = go.GetComponent<Image>();
            img.sprite = theme != null ? theme.panelSprite : null;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            return rt;
        }

        public static TMP_Text CreateText(
            Transform parent,
            string name,
            string text,
            TMP_FontAsset font,
            float size,
            Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        public static TinButton CreateButton(
            Transform parent,
            string name,
            string label,
            UiTheme theme,
            SfxCue clickCue,
            bool primary,
            Vector2 size,
            Vector2 anchoredPos,
            System.Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline), typeof(TinButton));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;

            var img = go.GetComponent<Image>();
            img.sprite = theme != null ? (primary ? theme.primaryButtonSprite : theme.secondaryButtonSprite) : null;
            img.type = Image.Type.Sliced;
            img.color = Color.white;

            var outline = go.GetComponent<Outline>();
            outline.effectColor = theme != null ? theme.kickOrange : new Color32(0xFF, 0x7A, 0x2F, 0xFF);
            outline.effectDistance = new Vector2(2f, -2f);
            outline.enabled = false;

            var txt = CreateText(go.transform, "Label", label, theme != null ? theme.headingFont : null, 36f, theme != null ? theme.cream : Color.white);
            var txtRt = (RectTransform)txt.transform;
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(12f, 4f);
            txtRt.offsetMax = new Vector2(-12f, -4f);

            // Lock icon overlay for disabled state
            GameObject lockGo = null;
            if (theme != null && theme.lockIcon != null)
            {
                lockGo = new GameObject("LockIcon", typeof(RectTransform), typeof(Image));
                lockGo.transform.SetParent(go.transform, false);
                var lrt = (RectTransform)lockGo.transform;
                lrt.anchorMin = new Vector2(1f, 0.5f);
                lrt.anchorMax = new Vector2(1f, 0.5f);
                lrt.sizeDelta = new Vector2(36f, 36f);
                lrt.anchoredPosition = new Vector2(-32f, 0f);
                var limg = lockGo.GetComponent<Image>();
                limg.sprite = theme.lockIcon;
                limg.preserveAspect = true;
                lockGo.SetActive(false);
            }

            var btn = go.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            var tin = go.GetComponent<TinButton>();
            tin.Configure(theme, clickCue, img, outline, lockGo);
            return tin;
        }
    }
}
