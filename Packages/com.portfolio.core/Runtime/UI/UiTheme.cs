using TMPro;
using UnityEngine;

namespace Portfolio.Core.UI
{
    /// <summary>Centralized visual language ScriptableObject for Kickback and future Portfolio games.</summary>
    [CreateAssetMenu(menuName = "Portfolio/UI/UI Theme", fileName = "UiTheme")]
    public class UiTheme : ScriptableObject
    {
        [Header("Palette")]
        public Color ink = new Color32(0x1E, 0x24, 0x30, 0xFF);
        public Color cream = new Color32(0xFF, 0xF4, 0xE0, 0xFF);
        public Color kickOrange = new Color32(0xFF, 0x7A, 0x2F, 0xFF);
        public Color teal = new Color32(0x2E, 0x9C, 0x9C, 0xFF);
        public Color hazardRed = new Color32(0xE5, 0x48, 0x4D, 0xFF);
        public Color successGreen = new Color32(0x4C, 0xC3, 0x8A, 0xFF);
        public Color starGold = new Color32(0xF5, 0xC5, 0x42, 0xFF);

        [Header("Fonts")]
        public TMP_FontAsset headingFont;
        public TMP_FontAsset bodyFont;

        [Header("Sprites")]
        public Sprite panelSprite;
        public Sprite primaryButtonSprite;
        public Sprite secondaryButtonSprite;
        public Sprite levelTileSprite;
        public Sprite stampFrameSprite;
        public Sprite lockIcon;

        [Header("Timings")]
        public float hoverScale = 1.05f;
        public float hoverDuration = 0.08f;
        public float pressScale = 0.95f;
        public float menuSlideDuration = 0.20f;
        public float irisTransitionDuration = 0.35f;
    }
}
