using System;
using Portfolio.Core.Events;
using Portfolio.Core.Save;
using Portfolio.Core.Scenes;
using UnityEngine;

namespace Kickback.Player
{
    /// <summary>MonoBehaviour wrapper around AmmoMagazine raising event channels for HUD & feedback.</summary>
    public class PlayerAmmo : MonoBehaviour
    {
        [SerializeField] private PlayerTuning tuning;
        [SerializeField] private IntEventChannel ammoChangedChannel;
        [SerializeField] private VoidEventChannel reloadChannel;

        private AmmoMagazine _magazine;
        private ISettingsService _settings;

        public int CurrentShells => _magazine != null ? _magazine.CurrentShells : 0;
        public int MaxShells => _magazine != null ? _magazine.MaxShells : 2;

        public event Action<int, int> AmmoChanged;
        public event Action Reloaded;
        public event Action EmptyFireAttempted;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            if (ServiceLocator.TryGet<ISettingsService>(out _settings))
            {
                _settings.Changed += OnSettingsChanged;
                OnSettingsChanged();
            }
        }

        private void OnDisable()
        {
            if (_settings != null)
            {
                _settings.Changed -= OnSettingsChanged;
            }
        }

        public void Configure(PlayerTuning playerTuning, IntEventChannel ammoEv, VoidEventChannel reloadEv)
        {
            tuning = playerTuning;
            ammoChangedChannel = ammoEv;
            reloadChannel = reloadEv;
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (_magazine != null) return;
            bool extra = ServiceLocator.TryGet<ISettingsService>(out var s) && s.Current.assistExtraShell;
            _magazine = new AmmoMagazine(
                baseCapacity: tuning != null ? tuning.shellCapacity : 2,
                assistCapacity: tuning != null ? tuning.assistShellCapacity : 3,
                fireCooldown: tuning != null ? tuning.fireCooldown : 0.15f,
                fireBufferDuration: tuning != null ? tuning.fireBuffer : 0.10f,
                reloadDelay: tuning != null ? tuning.reloadGroundedDelay : 0.05f,
                assistExtraShell: extra
            );
            _magazine.AmmoChanged += HandleAmmoChanged;
            _magazine.Reloaded += HandleReloaded;
            HandleAmmoChanged(_magazine.CurrentShells, _magazine.MaxShells);
        }

        private void OnSettingsChanged()
        {
            if (_magazine != null && _settings != null)
            {
                _magazine.SetAssistExtraShell(_settings.Current.assistExtraShell);
            }
        }

        public void RequestFireBuffer()
        {
            EnsureInitialized();
            _magazine.RequestFire();
        }

        public bool TryConsumeBufferedFire()
        {
            EnsureInitialized();
            return _magazine.TryConsumeBufferedFire();
        }

        public void Tick(float deltaTime, bool isReloadEligibleGround)
        {
            EnsureInitialized();
            bool hadBuffer = _magazine.HasBufferedFire;
            _magazine.Tick(deltaTime, isReloadEligibleGround);
            // A press made with no shells that expired without firing: flash the HUD once.
            if (hadBuffer && !_magazine.HasBufferedFire && _magazine.CurrentShells <= 0)
            {
                EmptyFireAttempted?.Invoke();
            }
        }

        public void ResetGroundedTimer()
        {
            EnsureInitialized();
            _magazine.ResetGroundedTimer();
        }

        public bool AddOrbShell()
        {
            EnsureInitialized();
            return _magazine.AddShell(1);
        }

        public void RefillFull()
        {
            EnsureInitialized();
            _magazine.RefillAll();
        }

        private void HandleAmmoChanged(int current, int max)
        {
            AmmoChanged?.Invoke(current, max);
            if (ammoChangedChannel != null) ammoChangedChannel.Raise(current);
        }

        private void HandleReloaded()
        {
            Reloaded?.Invoke();
            if (reloadChannel != null) reloadChannel.Raise();
        }
    }
}
