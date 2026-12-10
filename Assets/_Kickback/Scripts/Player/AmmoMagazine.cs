using System;

namespace Kickback.Player
{
    /// <summary>Pure C# shell magazine managing capacity, cooldown, fire buffer, and grounded reload.</summary>
    public class AmmoMagazine
    {
        private readonly int _baseCapacity;
        private readonly int _assistCapacity;
        private readonly float _fireCooldown;
        private readonly float _fireBufferDuration;
        private readonly float _reloadDelay;

        private bool _assistExtraShell;
        private float _cooldownTimer;
        private float _fireBufferTimer;
        private float _groundedTimer;
        public int CurrentShells { get; private set; }
        public int MaxShells => _assistExtraShell ? _assistCapacity : _baseCapacity;
        public bool HasBufferedFire => _fireBufferTimer > 0f;

        public event Action<int, int> AmmoChanged;
        public event Action Reloaded;

        public AmmoMagazine(
            int baseCapacity = 2,
            int assistCapacity = 3,
            float fireCooldown = 0.15f,
            float fireBufferDuration = 0.10f,
            float reloadDelay = 0.05f,
            bool assistExtraShell = false)
        {
            _baseCapacity = baseCapacity;
            _assistCapacity = assistCapacity;
            _fireCooldown = fireCooldown;
            _fireBufferDuration = fireBufferDuration;
            _reloadDelay = reloadDelay;
            _assistExtraShell = assistExtraShell;
            CurrentShells = MaxShells;
        }

        public void SetAssistExtraShell(bool enabled)
        {
            if (_assistExtraShell == enabled) return;
            _assistExtraShell = enabled;
            if (CurrentShells > MaxShells) CurrentShells = MaxShells;
            AmmoChanged?.Invoke(CurrentShells, MaxShells);
        }

        public void RequestFire()
        {
            _fireBufferTimer = _fireBufferDuration;
        }

        public void ClearFireBuffer()
        {
            _fireBufferTimer = 0f;
        }

        public bool TryConsumeBufferedFire()
        {
            if (_fireBufferTimer <= 0f) return false;
            if (_cooldownTimer > 0f) return false;
            // Out of shells: keep the press buffered so it fires on landing once shells refill (GDD fire buffer).
            if (CurrentShells <= 0) return false;

            CurrentShells--;
            _cooldownTimer = _fireCooldown;
            _fireBufferTimer = 0f;
            AmmoChanged?.Invoke(CurrentShells, MaxShells);
            return true;
        }

        public bool TryFireImmediate()
        {
            if (_cooldownTimer > 0f || CurrentShells <= 0) return false;
            CurrentShells--;
            _cooldownTimer = _fireCooldown;
            _fireBufferTimer = 0f;
            AmmoChanged?.Invoke(CurrentShells, MaxShells);
            return true;
        }

        public void Tick(float deltaTime, bool isGroundedEligible)
        {
            if (_cooldownTimer > 0f)
            {
                _cooldownTimer = Math.Max(0f, _cooldownTimer - deltaTime);
            }

            if (_fireBufferTimer > 0f)
            {
                _fireBufferTimer = Math.Max(0f, _fireBufferTimer - deltaTime);
            }

            if (isGroundedEligible)
            {
                _groundedTimer += deltaTime;
                if (_groundedTimer >= _reloadDelay && CurrentShells < MaxShells)
                {
                    RefillAll();
                }
            }
            else
            {
                _groundedTimer = 0f;
            }
        }

        /// <summary>Restarts the grounded-time count; called when a shot leaves the ground so it cannot be instantly refilled.</summary>
        public void ResetGroundedTimer()
        {
            _groundedTimer = 0f;
        }

        public void RefillAll()
        {
            bool changed = CurrentShells != MaxShells;
            CurrentShells = MaxShells;
            if (changed)
            {
                AmmoChanged?.Invoke(CurrentShells, MaxShells);
                Reloaded?.Invoke();
            }
        }

        public bool AddShell(int amount = 1)
        {
            if (amount <= 0 || CurrentShells >= MaxShells) return false;
            CurrentShells = Math.Min(MaxShells, CurrentShells + amount);
            AmmoChanged?.Invoke(CurrentShells, MaxShells);
            return true;
        }
    }
}
