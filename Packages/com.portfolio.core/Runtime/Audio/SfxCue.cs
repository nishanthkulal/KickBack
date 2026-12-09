using UnityEngine;

namespace Portfolio.Core.Audio
{
    /// <summary>ScriptableObject describing a sound effect cue with randomized pitch and cooldown.</summary>
    [CreateAssetMenu(menuName = "Portfolio/Audio/SFX Cue", fileName = "Sfx_")]
    public class SfxCue : ScriptableObject
    {
        public AudioClip[] clips;
        [Range(0f, 1.5f)] public float volume = 1f;
        [Range(0.5f, 1.5f)] public float pitchMin = 0.95f;
        [Range(0.5f, 1.5f)] public float pitchMax = 1.05f;
        [Min(0f)] public float cooldown = 0.03f;

        [System.NonSerialized] public float LastPlayTime = -10f;

        public AudioClip PickClip()
        {
            if (clips == null || clips.Length == 0) return null;
            return clips.Length == 1 ? clips[0] : clips[Random.Range(0, clips.Length)];
        }
    }
}
