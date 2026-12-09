using System;
using UnityEngine;

namespace Portfolio.Core.Events
{
    [Serializable]
    public struct LevelCompletionResult
    {
        public string LevelId;
        public int LevelNumber;
        public float ClearTime;
        public int Deaths;
        public bool UsedAssist;
        public int StarsEarned;
        public bool IsNewBest;
        public float PreviousBestTime;
        public float GoldTime;
        public float SilverTime;
        public bool IsGauntlet;
    }

    /// <summary>ScriptableObject event channel emitted when a level is completed.</summary>
    [CreateAssetMenu(menuName = "Portfolio/Events/Level Result Event Channel", fileName = "Ev_LevelResult")]
    public class LevelResultEventChannel : ScriptableObject
    {
        public event Action<LevelCompletionResult> Raised;

        public void Raise(LevelCompletionResult result) => Raised?.Invoke(result);
    }
}
