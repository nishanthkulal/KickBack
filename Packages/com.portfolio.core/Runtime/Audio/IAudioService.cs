using UnityEngine;

namespace Portfolio.Core.Audio
{
    public interface IAudioService
    {
        void PlaySfx(SfxCue cue, float volumeScale = 1f, float pitchOverride = -1f);
        void PlayClip(AudioClip clip, float volume = 1f, float pitch = 1f);
        void PlayMusic(AudioClip track, float fadeSeconds = 0.5f);
        void DuckMusic(float targetScale, float durationSeconds);
        void RefreshVolumes();
    }
}
