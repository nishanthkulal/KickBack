using System.Collections;
using Portfolio.Core.Save;
using UnityEngine;

namespace Portfolio.Core.Audio
{
    /// <summary>Pooled SFX & persistent looping Music player (never restarts identical music tracks on death/retry).</summary>
    public class AudioService : MonoBehaviour, IAudioService
    {
        private const int SfxPoolSize = 16;

        private AudioSource[] _sfxPool;
        private int _sfxIndex;
        private AudioSource _musicA;
        private AudioSource _musicB;
        private bool _usingA = true;
        private AudioClip _currentTrack;
        private ISettingsService _settings;
        private float _musicDuckMultiplier = 1f;
        private Coroutine _fadeCoroutine;
        private Coroutine _duckCoroutine;

        public void Initialize(ISettingsService settings)
        {
            _settings = settings;
            _settings.Changed += RefreshVolumes;

            _sfxPool = new AudioSource[SfxPoolSize];
            for (int i = 0; i < SfxPoolSize; i++)
            {
                var go = new GameObject($"SFX_Voice_{i}");
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                _sfxPool[i] = src;
            }

            _musicA = CreateMusicSource("Music_A");
            _musicB = CreateMusicSource("Music_B");
            RefreshVolumes();
        }

        private void OnDestroy()
        {
            if (_settings != null)
            {
                _settings.Changed -= RefreshVolumes;
            }
        }

        private AudioSource CreateMusicSource(string objName)
        {
            var go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = 0f;
            return src;
        }

        public void PlaySfx(SfxCue cue, float volumeScale = 1f, float pitchOverride = -1f)
        {
            if (cue == null) return;
            float now = Time.unscaledTime;
            if (now - cue.LastPlayTime < cue.cooldown) return;
            var clip = cue.PickClip();
            if (clip == null) return;
            cue.LastPlayTime = now;

            float pitch = pitchOverride > 0f ? pitchOverride : Random.Range(cue.pitchMin, cue.pitchMax);
            PlayClip(clip, cue.volume * volumeScale, pitch);
        }

        public void PlayClip(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (clip == null || _sfxPool == null) return;
            var src = _sfxPool[_sfxIndex];
            _sfxIndex = (_sfxIndex + 1) % _sfxPool.Length;

            float master = _settings != null ? _settings.Current.masterVolume : 1f;
            float sfx = _settings != null ? _settings.Current.sfxVolume : 1f;
            src.clip = clip;
            src.volume = Mathf.Clamp01(volume * master * sfx);
            src.pitch = pitch;
            src.Play();
        }

        public void PlayMusic(AudioClip track, float fadeSeconds = 0.5f)
        {
            if (track == null || track == _currentTrack)
            {
                return;
            }
            _currentTrack = track;
            if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
            _fadeCoroutine = StartCoroutine(CrossfadeMusicRoutine(track, Mathf.Max(0.05f, fadeSeconds)));
        }

        public void DuckMusic(float targetScale, float durationSeconds)
        {
            if (_duckCoroutine != null) StopCoroutine(_duckCoroutine);
            _duckCoroutine = StartCoroutine(DuckRoutine(Mathf.Clamp01(targetScale), durationSeconds));
        }

        public void RefreshVolumes()
        {
            float target = GetTargetMusicVolume();
            var active = _usingA ? _musicA : _musicB;
            if (active != null && active.isPlaying)
            {
                active.volume = target;
            }
        }

        private float GetTargetMusicVolume()
        {
            float master = _settings != null ? _settings.Current.masterVolume : 1f;
            float music = _settings != null ? _settings.Current.musicVolume : 0.7f;
            return master * music * _musicDuckMultiplier;
        }

        private IEnumerator CrossfadeMusicRoutine(AudioClip nextClip, float duration)
        {
            var outgoing = _usingA ? _musicA : _musicB;
            var incoming = _usingA ? _musicB : _musicA;
            _usingA = !_usingA;

            incoming.clip = nextClip;
            incoming.volume = 0f;
            incoming.Play();

            float startOutVol = outgoing.volume;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / duration);
                float target = GetTargetMusicVolume();
                incoming.volume = Mathf.Lerp(0f, target, u);
                outgoing.volume = Mathf.Lerp(startOutVol, 0f, u);
                yield return null;
            }

            outgoing.Stop();
            outgoing.volume = 0f;
            incoming.volume = GetTargetMusicVolume();
        }

        private IEnumerator DuckRoutine(float targetScale, float duration)
        {
            _musicDuckMultiplier = targetScale;
            RefreshVolumes();
            yield return new WaitForSecondsRealtime(duration);
            float t = 0f;
            while (t < 0.4f)
            {
                t += Time.unscaledDeltaTime;
                _musicDuckMultiplier = Mathf.Lerp(targetScale, 1f, t / 0.4f);
                RefreshVolumes();
                yield return null;
            }
            _musicDuckMultiplier = 1f;
            RefreshVolumes();
        }
    }
}
