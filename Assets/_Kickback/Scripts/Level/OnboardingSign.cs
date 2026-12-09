using Kickback.Player;
using TMPro;
using UnityEngine;

namespace Kickback.Level
{
    public enum OnboardingActionRule
    {
        FirstShot,
        DoubleShotInAir,
        SidewaysShot,
        LandToReload
    }

    /// <summary>World-space sign on Levels 1-4 swapping mouse/gamepad icon and fading once the player performs the action.</summary>
    public class OnboardingSign : MonoBehaviour
    {
        [SerializeField] private OnboardingActionRule rule;
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private SpriteRenderer iconRenderer;
        [SerializeField] private Sprite mouseIcon;
        [SerializeField] private Sprite gamepadIcon;
        [SerializeField] private CanvasGroup worldCanvasGroup;
        [SerializeField] private SpriteRenderer[] signSprites;

        private PlayerInputReader _input;
        private RecoilMotor _motor;
        private PlayerAmmo _ammo;
        private GroundSensor _ground;
        private bool _completed;
        private float _fade = 1f;

        public void Configure(
            OnboardingActionRule actionRule,
            TMP_Text label,
            SpriteRenderer iconSr,
            Sprite mouseSpr,
            Sprite padSpr,
            SpriteRenderer[] spritesToFade)
        {
            rule = actionRule;
            labelText = label;
            iconRenderer = iconSr;
            mouseIcon = mouseSpr;
            gamepadIcon = padSpr;
            signSprites = spritesToFade;
        }

        private void Start()
        {
            _input = FindFirstObjectByType<PlayerInputReader>();
            _motor = FindFirstObjectByType<RecoilMotor>();
            _ammo = FindFirstObjectByType<PlayerAmmo>();
            _ground = FindFirstObjectByType<GroundSensor>();

            if (_input != null)
            {
                _input.DeviceChanged += OnDeviceChanged;
                OnDeviceChanged(_input.CurrentDevice);
            }
            if (_motor != null) _motor.Fired += OnFired;
            if (_ammo != null) _ammo.Reloaded += OnReloaded;
        }

        private void OnDestroy()
        {
            if (_input != null) _input.DeviceChanged -= OnDeviceChanged;
            if (_motor != null) _motor.Fired -= OnFired;
            if (_ammo != null) _ammo.Reloaded -= OnReloaded;
        }

        private void OnDeviceChanged(ActiveInputDeviceKind kind)
        {
            if (iconRenderer != null)
            {
                iconRenderer.sprite = kind == ActiveInputDeviceKind.Gamepad ? gamepadIcon : mouseIcon;
            }
        }

        private void OnFired(Vector2 dir)
        {
            if (_completed) return;
            switch (rule)
            {
                case OnboardingActionRule.FirstShot:
                    if (dir.y < -0.25f) _completed = true;
                    break;
                case OnboardingActionRule.DoubleShotInAir:
                    if (_ground != null && !_ground.IsGrounded && _ammo != null && _ammo.CurrentShells == 0)
                        _completed = true;
                    break;
                case OnboardingActionRule.SidewaysShot:
                    if (Mathf.Abs(dir.x) > 0.45f) _completed = true;
                    break;
            }
        }

        private void OnReloaded()
        {
            if (!_completed && rule == OnboardingActionRule.LandToReload)
            {
                _completed = true;
            }
        }

        private void Update()
        {
            if (!_completed || _fade <= 0f) return;
            _fade = Mathf.Max(0f, _fade - Time.deltaTime * 1.4f);
            if (labelText != null)
            {
                var c = labelText.color;
                c.a = _fade;
                labelText.color = c;
            }
            if (signSprites != null)
            {
                foreach (var sr in signSprites)
                {
                    if (sr != null)
                    {
                        var c = sr.color;
                        c.a = _fade;
                        sr.color = c;
                    }
                }
            }
            if (_fade <= 0f) gameObject.SetActive(false);
        }
    }
}
