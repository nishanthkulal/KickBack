using UnityEngine;

namespace Kickback.Level
{
    /// <summary>World theme, palette, banner art, and ordered 10 levels.</summary>
    [CreateAssetMenu(menuName = "Kickback/World Definition", fileName = "World1")]
    public class WorldDefinition : ScriptableObject
    {
        public int worldIndex = 1;
        public string worldName = "Scrapyard";
        public string subtitle = "Teaches the verb";
        public Color primaryColor = new Color32(0xD9, 0x69, 0x3B, 0xFF);
        public Color accentColor = new Color32(0x2E, 0x9C, 0x9C, 0xFF);
        public Sprite bannerSprite;
        public string unlockRuleText = "Unlocked from the start";
        public LevelDefinition[] levels;
    }
}
