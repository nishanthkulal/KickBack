using Portfolio.Core.Save;
using Portfolio.Core.Scenes;
using UnityEngine;

namespace Kickback.Player
{
    /// <summary>Assist option: renders predicted recoil trajectory dots when enabled in Settings.</summary>
    [RequireComponent(typeof(LineRenderer))]
    public class TrajectoryPreview : MonoBehaviour
    {
        [SerializeField] private PlayerTuning tuning;
        [SerializeField] private AimController aimController;
        [SerializeField] private RecoilMotor motor;
        [SerializeField] private PlayerAmmo ammo;
        [SerializeField] private int stepCount = 18;
        [SerializeField] private float timeStep = 0.045f;

        private LineRenderer _line;
        private ISettingsService _settings;

        private void Awake()
        {
            _line = GetComponent<LineRenderer>();
            _line.positionCount = stepCount;
            _line.useWorldSpace = true;
            _line.startWidth = 0.06f;
            _line.endWidth = 0.02f;
        }

        public void Configure(PlayerTuning t, AimController aim, RecoilMotor m, PlayerAmmo a)
        {
            tuning = t;
            aimController = aim;
            motor = m;
            ammo = a;
        }

        private void LateUpdate()
        {
            if (_settings == null) ServiceLocator.TryGet(out _settings);
            bool enabledAssist = _settings != null && _settings.Current.assistTrajectory && ammo != null && ammo.CurrentShells > 0;
            _line.enabled = enabledAssist;
            if (!enabledAssist || aimController == null || motor == null) return;

            Vector2 pos = motor.transform.position;
            float carry = tuning != null ? tuning.velocityCarryOver : 0.3f;
            float recoil = tuning != null ? tuning.recoilSpeed : 14f;
            float maxSpd = tuning != null ? tuning.maxSpeed : 22f;
            float grav = Physics2D.gravity.y * (tuning != null ? tuning.playerGravityScale : 3f);

            Vector2 vel = RecoilMath.ComputeRecoilVelocity(motor.Velocity, aimController.AimDirection, carry, recoil, maxSpd);
            for (int i = 0; i < stepCount; i++)
            {
                float t = i * timeStep;
                Vector2 p = pos + vel * t + 0.5f * new Vector2(0f, grav) * (t * t);
                _line.SetPosition(i, new Vector3(p.x, p.y, -0.1f));
            }
        }
    }
}
