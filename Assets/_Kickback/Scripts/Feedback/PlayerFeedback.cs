using System.Collections;
using Kickback.Hazards;
using Kickback.Player;
using Portfolio.Core.Audio;
using Portfolio.Core.Juice;
using Portfolio.Core.Pooling;
using Portfolio.Core.Save;
using Portfolio.Core.Scenes;
using Unity.Cinemachine;
using UnityEngine;

namespace Kickback.Feedback
{
    /// <summary>Listens to player/world events only and drives squash-stretch, pooled VFX, camera impulse, and SFX.</summary>
    public class PlayerFeedback : MonoBehaviour
    {
        [Header("Player References")]
        [SerializeField] private RecoilMotor motor;
        [SerializeField] private AimController aimController;
        [SerializeField] private GroundSensor groundSensor;
        [SerializeField] private PlayerAmmo playerAmmo;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private SquashStretch squashStretch;
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private SpriteRenderer cannonRenderer;

        [Header("Camera Impulse")]
        [SerializeField] private CinemachineImpulseSource impulseSource;

        [Header("SFX Cues")]
        [SerializeField] private SfxCue sfxFire;
        [SerializeField] private SfxCue sfxEmptyClick;
        [SerializeField] private SfxCue sfxLandSoft;
        [SerializeField] private SfxCue sfxLandHard;
        [SerializeField] private SfxCue sfxReload;
        [SerializeField] private SfxCue sfxWreck;

        [Header("VFX Prefabs (Pooled)")]
        [SerializeField] private PooledEffect muzzleBlastPrefab;
        [SerializeField] private PooledEffect smokePuffPrefab;
        [SerializeField] private PooledEffect dustPuffPrefab;
        [SerializeField] private PooledEffect sparkPrefab;
        [SerializeField] private Sprite[] wreckPartSprites;

        private GameObjectPool<PooledEffect> _muzzlePool;
        private GameObjectPool<PooledEffect> _smokePool;
        private GameObjectPool<PooledEffect> _dustPool;
        private GameObjectPool<PooledEffect> _sparkPool;
        private Rigidbody2D[] _wreckBodies;
        private Transform _poolRoot;

        public void Configure(
            RecoilMotor m, AimController aim, GroundSensor ground, PlayerAmmo ammo, PlayerHealth health,
            SquashStretch squash, SpriteRenderer bodySr, SpriteRenderer cannonSr, CinemachineImpulseSource impulse,
            SfxCue fireCue, SfxCue emptyCue, SfxCue landSoftCue, SfxCue landHardCue, SfxCue reloadCue, SfxCue wreckCue,
            PooledEffect muzzlePrefab, PooledEffect smokePrefab, PooledEffect dustPrefab, PooledEffect sparkPfb,
            Sprite[] wreckSprites)
        {
            motor = m;
            aimController = aim;
            groundSensor = ground;
            playerAmmo = ammo;
            playerHealth = health;
            squashStretch = squash;
            bodyRenderer = bodySr;
            cannonRenderer = cannonSr;
            impulseSource = impulse;
            sfxFire = fireCue;
            sfxEmptyClick = emptyCue;
            sfxLandSoft = landSoftCue;
            sfxLandHard = landHardCue;
            sfxReload = reloadCue;
            sfxWreck = wreckCue;
            muzzleBlastPrefab = muzzlePrefab;
            smokePuffPrefab = smokePrefab;
            dustPuffPrefab = dustPrefab;
            sparkPrefab = sparkPfb;
            wreckPartSprites = wreckSprites;
            InitPools();
        }

        private void Awake()
        {
            InitPools();
        }

        private void InitPools()
        {
            if (_poolRoot != null) return;
            _poolRoot = new GameObject("PlayerVFXPool").transform;
            if (muzzleBlastPrefab != null) _muzzlePool = new GameObjectPool<PooledEffect>(muzzleBlastPrefab, _poolRoot, 4, 16);
            if (smokePuffPrefab != null) _smokePool = new GameObjectPool<PooledEffect>(smokePuffPrefab, _poolRoot, 8, 24);
            if (dustPuffPrefab != null) _dustPool = new GameObjectPool<PooledEffect>(dustPuffPrefab, _poolRoot, 4, 16);
            if (sparkPrefab != null) _sparkPool = new GameObjectPool<PooledEffect>(sparkPrefab, _poolRoot, 8, 32);

            // Pre-build 5 pooled wreck pieces so death never instantiates
            if (wreckPartSprites != null && wreckPartSprites.Length > 0)
            {
                _wreckBodies = new Rigidbody2D[wreckPartSprites.Length];
                for (int i = 0; i < wreckPartSprites.Length; i++)
                {
                    var go = new GameObject($"WreckPart_{i}");
                    go.transform.SetParent(_poolRoot, false);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = wreckPartSprites[i];
                    sr.sortingLayerName = "VFX";
                    var rb = go.AddComponent<Rigidbody2D>();
                    rb.gravityScale = 2.5f;
                    go.SetActive(false);
                    _wreckBodies[i] = rb;
                }
            }
        }

        private void OnDestroy()
        {
            if (_poolRoot != null) Destroy(_poolRoot.gameObject);
        }

        private void OnEnable()
        {
            if (motor != null) motor.Fired += OnFired;
            if (groundSensor != null) groundSensor.Landed += OnLanded;
            if (playerAmmo != null)
            {
                playerAmmo.Reloaded += OnReloaded;
                playerAmmo.EmptyFireAttempted += OnEmptyFire;
                playerAmmo.AmmoChanged += OnAmmoChanged;
            }
            if (playerHealth != null)
            {
                playerHealth.PlayerDied += OnPlayerDied;
                playerHealth.PlayerRespawned += OnPlayerRespawned;
            }
        }

        private void OnDisable()
        {
            if (motor != null) motor.Fired -= OnFired;
            if (groundSensor != null) groundSensor.Landed -= OnLanded;
            if (playerAmmo != null)
            {
                playerAmmo.Reloaded -= OnReloaded;
                playerAmmo.EmptyFireAttempted -= OnEmptyFire;
                playerAmmo.AmmoChanged -= OnAmmoChanged;
            }
            if (playerHealth != null)
            {
                playerHealth.PlayerDied -= OnPlayerDied;
                playerHealth.PlayerRespawned -= OnPlayerRespawned;
            }
        }

        private void OnFired(Vector2 aimDir)
        {
            Vector2 muzzlePos = aimController != null ? aimController.MuzzleWorldPosition : (Vector2)transform.position;
            float angle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;

            if (_muzzlePool != null)
            {
                var fx = _muzzlePool.Get(muzzlePos, Quaternion.Euler(0f, 0f, angle));
                fx.Play(0.20f, item => _muzzlePool.Release(item));
            }
            if (_smokePool != null)
            {
                var smoke = _smokePool.Get(muzzlePos, Quaternion.identity);
                smoke.Play(0.35f, item => _smokePool.Release(item));
            }

            squashStretch?.Trigger(new Vector2(0.85f, 1.2f), 0.08f);
            GenerateImpulse(aimDir * 0.15f);
            PlaySfx(sfxFire);
        }

        private void OnAmmoChanged(int current, int max)
        {
            if (current == 0 && _smokePool != null && aimController != null)
            {
                // Cannon vents a small smoke wisp on last shell used
                var smoke = _smokePool.Get(aimController.MuzzleWorldPosition, Quaternion.identity);
                smoke.transform.localScale = Vector3.one * 0.6f;
                smoke.Play(0.3f, item => _smokePool.Release(item));
            }
        }

        private void OnEmptyFire()
        {
            PlaySfx(sfxEmptyClick);
        }

        private void OnLanded(float impactSpeed)
        {
            if (_dustPool != null)
            {
                var dust = _dustPool.Get(transform.position + new Vector3(0f, -0.35f, 0f), Quaternion.identity);
                dust.Play(0.28f, item => _dustPool.Release(item));
            }

            float scaleFactor = Mathf.Clamp(impactSpeed / 14f, 0.5f, 1.2f);
            squashStretch?.Trigger(new Vector2(1f + 0.25f * scaleFactor, 1f - 0.20f * scaleFactor), 0.10f);

            if (impactSpeed > 15f)
            {
                GenerateImpulse(Vector2.down * 0.20f);
                PlaySfx(sfxLandHard != null ? sfxLandHard : sfxLandSoft);
            }
            else
            {
                PlaySfx(sfxLandSoft);
            }
        }

        private void OnReloaded()
        {
            PlaySfx(sfxReload);
            if (_sparkPool != null && cannonRenderer != null)
            {
                var glint = _sparkPool.Get(cannonRenderer.transform.position, Quaternion.identity);
                glint.Play(0.22f, item => _sparkPool.Release(item));
            }
        }

        private void OnPlayerDied()
        {
            GenerateImpulse(Random.insideUnitCircle.normalized * 0.30f);
            PlaySfx(sfxWreck);

            if (bodyRenderer != null) StartCoroutine(WhiteFlashRoutine());

            if (_wreckBodies != null)
            {
                Vector3 origin = transform.position;
                for (int i = 0; i < _wreckBodies.Length; i++)
                {
                    var rb = _wreckBodies[i];
                    rb.gameObject.SetActive(true);
                    rb.transform.position = origin + new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(-0.1f, 0.25f), 0f);
                    rb.linearVelocity = new Vector2(Random.Range(-6f, 6f), Random.Range(4f, 10f));
                    rb.angularVelocity = Random.Range(-360f, 360f);
                }
            }
        }

        private void OnPlayerRespawned()
        {
            if (_wreckBodies != null)
            {
                foreach (var rb in _wreckBodies)
                {
                    if (rb != null) rb.gameObject.SetActive(false);
                }
            }
            if (bodyRenderer != null) bodyRenderer.color = Color.white;
            squashStretch?.ResetImmediate();
        }

        private IEnumerator WhiteFlashRoutine()
        {
            bodyRenderer.color = new Color(3f, 3f, 3f, 1f);
            yield return new WaitForSecondsRealtime(0.12f);
            if (bodyRenderer != null) bodyRenderer.color = Color.white;
        }

        private void GenerateImpulse(Vector2 velocity)
        {
            if (impulseSource == null) return;
            float shakeScale = ServiceLocator.TryGet<ISettingsService>(out var s) ? s.Current.screenShake : 1f;
            if (shakeScale <= 0.001f) return;
            impulseSource.GenerateImpulse(velocity * shakeScale);
        }

        private void PlaySfx(SfxCue cue)
        {
            if (cue != null && ServiceLocator.TryGet<IAudioService>(out var audio))
            {
                audio.PlaySfx(cue);
            }
        }
    }
}
