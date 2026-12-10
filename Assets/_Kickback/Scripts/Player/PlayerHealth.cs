using System;
using System.Collections;
using Kickback.Hazards;
using Portfolio.Core.Events;
using Portfolio.Core.Juice;
using Portfolio.Core.Save;
using Portfolio.Core.Scenes;
using UnityEngine;

namespace Kickback.Player
{
    /// <summary>Detects IKillsPlayer hazards and kill line height; emits PlayerDied and respawns Pip in 0.5s.</summary>
    public class PlayerHealth : MonoBehaviour
    {
        [SerializeField] private PlayerTuning tuning;
        [SerializeField] private RecoilMotor motor;
        [SerializeField] private VoidEventChannel playerDiedChannel;
        [SerializeField] private GameObject visualRoot;

        private float _killLineY = -20f;
        private Vector2 _respawnPoint;
        private bool _isDead;
        private bool _levelFinished;
        private Coroutine _deathRoutine;
        private bool _freezeActive;
        private float _freezePrevScale = 1f;

        public bool IsDead => _isDead;

        public event Action PlayerDied;
        public event Action PlayerRespawned;

        public void Configure(PlayerTuning playerTuning, RecoilMotor recoilMotor, VoidEventChannel diedChannel, GameObject visual)
        {
            tuning = playerTuning;
            motor = recoilMotor;
            playerDiedChannel = diedChannel;
            visualRoot = visual;
        }

        public void SetSpawnContext(Vector2 spawnPoint, float killLineY)
        {
            _respawnPoint = spawnPoint;
            _killLineY = killLineY;
        }

        public void SetRespawnPoint(Vector2 checkpointPos)
        {
            _respawnPoint = checkpointPos;
        }

        public void SetLevelFinished(bool finished)
        {
            _levelFinished = finished;
        }

        private void Update()
        {
            if (_isDead || _levelFinished) return;
            if (transform.position.y < _killLineY)
            {
                Die();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            CheckHazard(other);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            CheckHazard(collision.collider);
        }

        private void CheckHazard(Collider2D col)
        {
            if (_isDead || _levelFinished || col == null) return;
            if (col.CompareTag("KillZone") ||
                col.GetComponent<IKillsPlayer>() != null ||
                (col.attachedRigidbody != null && col.attachedRigidbody.GetComponent<IKillsPlayer>() != null))
            {
                Die();
            }
        }

        public void Die()
        {
            if (_isDead || _levelFinished) return;
            _deathRoutine = StartCoroutine(DeathRespawnRoutine());
        }

        private void OnDisable()
        {
            // Never leave the game frozen if Pip is disabled or destroyed during the death hit-stop.
            EndFreeze();
        }

        private void EndFreeze()
        {
            if (!_freezeActive) return;
            _freezeActive = false;
            if (Time.timeScale == 0f) Time.timeScale = _freezePrevScale > 0f ? _freezePrevScale : 1f;
        }

        private IEnumerator DeathRespawnRoutine()
        {
            _isDead = true;
            motor?.SetFrozen(true);
            motor?.SetControlsLocked(true);

            PlayerDied?.Invoke();
            if (playerDiedChannel != null) playerDiedChannel.Raise();

            float freeze = tuning != null ? tuning.deathFreezeDuration : 0.12f;
            float totalDelay = tuning != null ? tuning.respawnDelay : 0.50f;
            bool allowFreeze = !ServiceLocator.TryGet<ISettingsService>(out var s) || s.Current.screenShake > 0.001f;

            if (allowFreeze && freeze > 0f && Time.timeScale > 0f)
            {
                _freezePrevScale = Time.timeScale;
                _freezeActive = true;
                Time.timeScale = 0f;
                yield return new WaitForSecondsRealtime(freeze);
                EndFreeze();
            }

            if (visualRoot != null) visualRoot.SetActive(false);

            float remaining = Mathf.Max(0.05f, totalDelay - (allowFreeze ? freeze : 0f));
            yield return new WaitForSecondsRealtime(remaining);

            _deathRoutine = null;
            if (!_levelFinished)
            {
                RespawnNow();
            }
        }

        public void RespawnNow()
        {
            // A quick restart during the death sequence replaces it; stop it so it can't respawn Pip a second time.
            if (_deathRoutine != null)
            {
                StopCoroutine(_deathRoutine);
                _deathRoutine = null;
            }
            EndFreeze();
            _isDead = false;
            if (visualRoot != null) visualRoot.SetActive(true);
            motor?.SetFrozen(false);
            motor?.SetControlsLocked(false);
            motor?.TeleportTo(_respawnPoint);
            PlayerRespawned?.Invoke();
        }
    }
}
