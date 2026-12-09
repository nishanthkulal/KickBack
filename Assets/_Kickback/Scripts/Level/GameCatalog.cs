using UnityEngine;

namespace Kickback.Level
{
    /// <summary>Central registry of all 3 Worlds, 30 Levels, and shared menu music.</summary>
    [CreateAssetMenu(menuName = "Kickback/Game Catalog", fileName = "GameCatalog")]
    public class GameCatalog : ScriptableObject
    {
        public WorldDefinition[] worlds;
        public LevelDefinition[] allLevels;
        public AudioClip menuMusic;

        public LevelDefinition GetLevelByNumber(int levelNumber)
        {
            if (allLevels == null) return null;
            foreach (var lvl in allLevels)
            {
                if (lvl != null && lvl.levelNumber == levelNumber) return lvl;
            }
            return null;
        }

        public WorldDefinition GetWorld(int worldIndex)
        {
            if (worlds == null) return null;
            foreach (var w in worlds)
            {
                if (w != null && w.worldIndex == worldIndex) return w;
            }
            return null;
        }
    }
}
