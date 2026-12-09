using System;
using System.Collections;
using Kickback.Player;
using Portfolio.Core.Audio;
using Portfolio.Core.Juice;
using Portfolio.Core.Scenes;
using Unity.Cinemachine;
using UnityEngine;

namespace Kickback.Hazards
{
    /// <summary>Level goal trigger: stops timer on contact, opens hatch, sucks Pip in, and launches confetti.</summary>
    public class ExitHatch : MonoBehaviour
    {
        [SerializeField] private Sprite closedSprite;
        [SerializeField] private Sprite openSprite;
        [SerializeField] private SfxCue sfxComplete;
        [SerializeField] private Sprite confettiNutSprite;
        [SerializeField] private Sprite confettiBoltSprite;

        private SpriteRenderer _sr;
        private bool _triggered;
        private Rigidbody2D[] _confetti;
        private Transform _confettiRoot;

        public event Action Touched;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            BuildConfettiPool();
        }

        public void Configure(Sprite closedSpr, Sprite openSpr, SfxCue completeCue, Sprite nutSpr, Sprite boltSpr)
        {
            closedSprite = closedSpr;
            openSprite = openSpr;
            sfxComplete = completeCue;
            confettiNutSprite = nutSpr;
            confettiBoltSprite = boltSpr;
            BuildConfettiPool();
        }

        private void BuildConfettiPool()
        {
            if (_confetti != null || (confettiNutSprite == null && confettiBoltSprite == null)) return;
            _confettiRoot = new GameObject("HatchConfettiPool").transform;
            _confettiRoot.SetParent(transform.parent, false);
            _confetti = new Rigidbody2D[16];
            for (int i = 0; i < 16; i++)
            {
                var go = new GameObject($"Confetti_{i}");
                go.transform.SetParent(_confettiRoot, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = (i % 2 == 0 && confettiNutSprite != null) ? confettiNutSprite : confettiBoltSprite;
                sr.sortingLayerName = "VFX";
                var rb = go.AddComponent<Rigidbody2D>();
                rb.gravityScale = 1.6f;
                go.SetActive(false);
                _confetti[i] = rb;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_triggered) return;
            var health = other.GetComponent<PlayerHealth>() ?? other.GetComponentInParent<PlayerHealth>();
            if (health == null || health.IsDead) return;

            _triggered = true;
            health.SetLevelFinished(true);

            // Stop timer immediately on contact before hatch animation (GDD rule p.10)
            Touched?.Invoke();

            var motor = health.GetComponent<RecoilMotor>();
            var anim = health.GetComponent<PipAnimator>();
            motor?.SetFrozen(true);
            motor?.SetControlsLocked(true);
            anim?.SetCelebrating(true);

            StartCoroutine(CompletionSequence(health.transform));
        }

        public void ResetHatch()
        {
            _triggered = false;
            if (_sr != null && closedSprite != null) _sr.sprite = closedSprite;
            if (_confetti != null)
            {
                foreach (var rb in _confetti)
                {
                    if (rb != null) rb.gameObject.SetActive(false);
                }
            }
        }

        private IEnumerator CompletionSequence(Transform playerTransform)
        {
            if (_sr != null && openSprite != null) _sr.sprite = openSprite;

            if (ServiceLocator.TryGet<IAudioService>(out var audio))
            {
                if (sfxComplete != null) audio.PlaySfx(sfxComplete);
                audio.DuckMusic(0.35f, 1.0f);
            }

            // Spawn pooled nut & bolt confetti
            if (_confetti != null)
            {
                for (int i = 0; i < _confetti.Length; i++)
                {
                    var rb = _confetti[i];
                    rb.gameObject.SetActive(true);
                    rb.transform.position = transform.position;
                    rb.linearVelocity = new Vector2(UnityEngine.Random.Range(-5f, 5f), UnityEngine.Random.Range(4f, 9f));
                    rb.angularVelocity = UnityEngine.Random.Range(-400f, 400f);
                }
            }

            // Zoom Cinemachine camera in 10% over 0.4s & suck Pip into hatch
            var vcam = FindFirstObjectByType<CinemachineCamera>();
            float startOrtho = vcam != null ? vcam.Lens.OrthographicSize : 7f;
            float targetOrtho = startOrtho * 0.90f;

            Vector3 startPos = playerTransform.position;
            Vector3 startScale = playerTransform.localScale;
            float elapsed = 0f;
            const float animDur = 0.4f;
            while (elapsed < animDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Tween.EaseOutCubic(elapsed / animDur);
                playerTransform.position = Vector3.Lerp(startPos, transform.position, u);
                playerTransform.localScale = Vector3.Lerp(startScale, Vector3.zero, u);
                if (vcam != null)
                {
                    var lens = vcam.Lens;
                    lens.OrthographicSize = Mathf.Lerp(startOrtho, targetOrtho, u);
                    vcam.Lens = lens;
                }
                yield return null;
            }
        }
    }
}
