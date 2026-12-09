using UnityEngine;

namespace Kickback.Level
{
    /// <summary>Metadata & star thresholds for one of the 30 campaign levels.</summary>
    [CreateAssetMenu(menuName = "Kickback/Level Definition", fileName = "L01_LevelDefinition")]
    public class LevelDefinition : ScriptableObject
    {
        public string id = "L01";
        public int levelNumber = 1;
        public string displayName = "First Kick";
        public int worldIndex = 1;
        public string sceneName = "L01";
        public float developerTime = 6.0f;
        public float goldTime = 7.0f;
        public float silverTime = 11.5f;
        public AudioClip musicTrack;
        public bool isFinale;
        [TextArea] public string newIdeaNote;
    }
}
