using System;
using Portfolio.Core.Save;
using Portfolio.Core.Scenes;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Kickback.Player
{
    public enum ActiveInputDeviceKind
    {
        KeyboardMouse,
        Gamepad
    }

    /// <summary>Reads the Unity Input System Gameplay map in Update and exposes clean events & state.</summary>
    public class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private InputActionAsset inputActions;

        private InputAction _aimStickAction;
        private InputAction _aimPointerAction;
        private InputAction _fireAction;
        private InputAction _walkAction;
        private InputAction _quickRestartAction;
        private InputAction _pauseAction;

        private bool _usingGamepad;

        public Vector2 PointerScreenPosition { get; private set; }
        public Vector2 StickAim { get; private set; }
        public float WalkAxis { get; private set; }
        public bool UsingGamepad => _usingGamepad;
        public ActiveInputDeviceKind CurrentDevice => _usingGamepad ? ActiveInputDeviceKind.Gamepad : ActiveInputDeviceKind.KeyboardMouse;

        public event Action FirePressed;
        public event Action QuickRestartPressed;
        public event Action PausePressed;
        public event Action<ActiveInputDeviceKind> DeviceChanged;

        private void Awake()
        {
            BindActions();
        }

        private void OnEnable()
        {
            ApplySavedRebinds();
            SubscribeCallbacks(true);
        }

        private void OnDisable()
        {
            SubscribeCallbacks(false);
        }

        public void SetInputActions(InputActionAsset asset)
        {
            SubscribeCallbacks(false);
            inputActions = asset;
            BindActions();
            ApplySavedRebinds();
            SubscribeCallbacks(true);
        }

        public void ApplySavedRebinds()
        {
            if (inputActions == null) return;
            if (ServiceLocator.TryGet<ISettingsService>(out var settings) &&
                !string.IsNullOrEmpty(settings.Current.inputRebindsJson))
            {
                inputActions.LoadBindingOverridesFromJson(settings.Current.inputRebindsJson);
            }
        }

        /// <summary>Keeps the Pause action (Esc / Start) listening while the Gameplay map is off, so the pause menu can be closed with the same button.</summary>
        public void SetPauseActionEnabled(bool enabled)
        {
            if (_pauseAction == null) return;
            if (enabled) _pauseAction.Enable();
            else if (!_pauseAction.actionMap.enabled) _pauseAction.Disable();
        }

        private void BindActions()
        {
            if (inputActions == null) return;
            var map = inputActions.FindActionMap("Gameplay", false);
            if (map == null) return;
            _aimStickAction = map.FindAction("AimStick", false);
            _aimPointerAction = map.FindAction("AimPointer", false);
            _fireAction = map.FindAction("Fire", false);
            _walkAction = map.FindAction("Walk", false);
            _quickRestartAction = map.FindAction("QuickRestart", false);
            _pauseAction = map.FindAction("Pause", false);
        }

        private void SubscribeCallbacks(bool subscribe)
        {
            if (_fireAction != null)
            {
                if (subscribe) _fireAction.performed += OnFirePerformed;
                else _fireAction.performed -= OnFirePerformed;
            }
            if (_quickRestartAction != null)
            {
                if (subscribe) _quickRestartAction.performed += OnRestartPerformed;
                else _quickRestartAction.performed -= OnRestartPerformed;
            }
            if (_pauseAction != null)
            {
                if (subscribe) _pauseAction.performed += OnPausePerformed;
                else _pauseAction.performed -= OnPausePerformed;
            }
        }

        private void Update()
        {
            if (_aimPointerAction != null)
            {
                Vector2 ptr = _aimPointerAction.ReadValue<Vector2>();
                if ((ptr - PointerScreenPosition).sqrMagnitude > 2f && _aimPointerAction.activeControl != null)
                {
                    SetDevice(false);
                }
                PointerScreenPosition = ptr;
            }

            if (_aimStickAction != null)
            {
                Vector2 stick = _aimStickAction.ReadValue<Vector2>();
                StickAim = stick;
                if (stick.sqrMagnitude > 0.04f)
                {
                    SetDevice(true);
                }
            }

            if (_walkAction != null)
            {
                WalkAxis = _walkAction.ReadValue<float>();
                if (Mathf.Abs(WalkAxis) > 0.1f && _walkAction.activeControl != null)
                {
                    SetDevice(_walkAction.activeControl.device is Gamepad);
                }
            }
        }

        private void OnFirePerformed(InputAction.CallbackContext ctx)
        {
            if (ctx.control != null)
            {
                SetDevice(ctx.control.device is Gamepad);
            }
            FirePressed?.Invoke();
        }

        private void OnRestartPerformed(InputAction.CallbackContext ctx)
        {
            QuickRestartPressed?.Invoke();
        }

        private void OnPausePerformed(InputAction.CallbackContext ctx)
        {
            PausePressed?.Invoke();
        }

        private void SetDevice(bool gamepad)
        {
            if (_usingGamepad == gamepad) return;
            _usingGamepad = gamepad;
            DeviceChanged?.Invoke(CurrentDevice);
        }
    }
}
