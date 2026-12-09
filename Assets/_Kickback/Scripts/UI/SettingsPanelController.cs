using System.Collections;
using System.Collections.Generic;
using Portfolio.Core.Save;
using Portfolio.Core.Scenes;
using Portfolio.Core.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Kickback.UI
{
    /// <summary>Settings screen: Audio sliders, Display options, Shake & Assist toggles, and Input System rebinding.</summary>
    public class SettingsPanelController : MonoBehaviour
    {
        [SerializeField] private UiTheme theme;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private Portfolio.Core.Audio.SfxCue clickCue;

        private RectTransform _panelRect;
        private ISettingsService _settings;
        private System.Action _onBack;

        private Slider _masterSlider;
        private Slider _musicSlider;
        private Slider _sfxSlider;
        private Slider _shakeSlider;
        private Toggle _fullscreenToggle;
        private Toggle _vsyncToggle;
        private TMP_Dropdown _resDropdown;
        private Toggle _assistTrajToggle;
        private Toggle _assistSlowToggle;
        private Toggle _assistShellToggle;

        private readonly List<(InputAction action, int bindingIndex, TMP_Text label)> _rebindRows = new List<(InputAction, int, TMP_Text)>();
        private InputActionRebindingExtensions.RebindingOperation _activeRebind;

        public void Initialize(UiTheme uiTheme, InputActionAsset actions, Portfolio.Core.Audio.SfxCue uiClick, System.Action onBack)
        {
            theme = uiTheme;
            inputActions = actions;
            clickCue = uiClick;
            _onBack = onBack;
            ServiceLocator.TryGet(out _settings);
            BuildUi();
            SyncFromSettings();
        }

        private void OnDisable()
        {
            _activeRebind?.Dispose();
            _activeRebind = null;
        }

        public void Open()
        {
            gameObject.SetActive(true);
            SyncFromSettings();
            if (_panelRect != null)
            {
                _panelRect.anchoredPosition = new Vector2(600f, 0f);
                StartCoroutine(Portfolio.Core.Juice.Tween.AnchoredMoveTo(_panelRect, Vector2.zero, 0.2f, true));
            }
        }

        public void Close()
        {
            gameObject.SetActive(false);
            _onBack?.Invoke();
        }

        private void BuildUi()
        {
            var rt = GetComponent<RectTransform>() ?? gameObject.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var dim = new GameObject("Dim", typeof(RectTransform), typeof(Image));
            dim.transform.SetParent(transform, false);
            var drt = (RectTransform)dim.transform;
            drt.anchorMin = Vector2.zero;
            drt.anchorMax = Vector2.one;
            drt.offsetMin = Vector2.zero;
            drt.offsetMax = Vector2.zero;
            dim.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);

            _panelRect = UiFactory.CreatePanel(transform, "SettingsPanel", theme, new Vector2(1280f, 860f), Vector2.zero);

            var title = UiFactory.CreateText(_panelRect, "Title", "SETTINGS", theme.headingFont, 56f, theme.ink);
            ((RectTransform)title.transform).anchoredPosition = new Vector2(0f, 365f);
            ((RectTransform)title.transform).sizeDelta = new Vector2(600f, 70f);

            // Left Column: Audio & Display & Gameplay
            float lx = -310f;
            _masterSlider = CreateSliderRow(_panelRect, "Master Volume", new Vector2(lx, 250f), v => { _settings.Current.masterVolume = v; _settings.ApplyAndSave(); });
            _musicSlider = CreateSliderRow(_panelRect, "Music Volume", new Vector2(lx, 185f), v => { _settings.Current.musicVolume = v; _settings.ApplyAndSave(); });
            _sfxSlider = CreateSliderRow(_panelRect, "SFX Volume", new Vector2(lx, 120f), v => { _settings.Current.sfxVolume = v; _settings.ApplyAndSave(); });
            _shakeSlider = CreateSliderRow(_panelRect, "Screen Shake", new Vector2(lx, 55f), v => { _settings.Current.screenShake = v; _settings.ApplyAndSave(); });

            _fullscreenToggle = CreateToggleRow(_panelRect, "Fullscreen", new Vector2(lx, -15f), v => { _settings.Current.fullscreen = v; _settings.ApplyAndSave(); });
            _vsyncToggle = CreateToggleRow(_panelRect, "VSync", new Vector2(lx, -70f), v => { _settings.Current.vsync = v; _settings.ApplyAndSave(); });
            _resDropdown = CreateResolutionDropdown(_panelRect, new Vector2(lx, -135f));

            var assistHdr = UiFactory.CreateText(_panelRect, "AssistHeader", "ASSIST OPTIONS", theme.headingFont, 28f, theme.teal, TextAlignmentOptions.Left);
            ((RectTransform)assistHdr.transform).anchoredPosition = new Vector2(lx, -195f);
            ((RectTransform)assistHdr.transform).sizeDelta = new Vector2(460f, 36f);

            _assistTrajToggle = CreateToggleRow(_panelRect, "Aim Trajectory Preview", new Vector2(lx, -240f), v => { _settings.Current.assistTrajectory = v; _settings.ApplyAndSave(); });
            _assistSlowToggle = CreateToggleRow(_panelRect, "Game Speed 80%", new Vector2(lx, -290f), v => { _settings.Current.assistSlowSpeed = v; _settings.ApplyAndSave(); });
            _assistShellToggle = CreateToggleRow(_panelRect, "Third Shell (Assist)", new Vector2(lx, -340f), v => { _settings.Current.assistExtraShell = v; _settings.ApplyAndSave(); });

            // Right Column: Controls Rebinding
            float rx = 280f;
            var ctrlHdr = UiFactory.CreateText(_panelRect, "ControlsHeader", "CONTROLS (CLICK TO REBIND)", theme.headingFont, 28f, theme.ink, TextAlignmentOptions.Left);
            ((RectTransform)ctrlHdr.transform).anchoredPosition = new Vector2(rx, 260f);
            ((RectTransform)ctrlHdr.transform).sizeDelta = new Vector2(520f, 40f);

            BuildRebindRows(_panelRect, rx, 200f);

            UiFactory.CreateButton(_panelRect, "ResetRebindsBtn", "RESET CONTROLS", theme, clickCue, false, new Vector2(280f, 64f), new Vector2(rx, -210f), ResetControls);
            UiFactory.CreateButton(_panelRect, "BackBtn", "BACK", theme, clickCue, true, new Vector2(260f, 76f), new Vector2(0f, -365f), Close);
        }

        private void BuildRebindRows(Transform parent, float x, float startY)
        {
            if (inputActions == null) return;
            var map = inputActions.FindActionMap("Gameplay", false);
            if (map == null) return;

            var entries = new (string actionName, int bindingIdx, string label)[]
            {
                ("Fire", 0, "Fire (Mouse/KB)"),
                ("Fire", 1, "Fire (Gamepad)"),
                ("Walk", 1, "Walk Left"),
                ("Walk", 2, "Walk Right"),
                ("QuickRestart", 0, "Quick Restart"),
                ("Pause", 0, "Pause")
            };

            float y = startY;
            foreach (var (actionName, idx, title) in entries)
            {
                var action = map.FindAction(actionName, false);
                if (action == null || idx >= action.bindings.Count) continue;

                var lbl = UiFactory.CreateText(parent, $"Lbl_{title}", title, theme.bodyFont, 24f, theme.ink, TextAlignmentOptions.Left);
                ((RectTransform)lbl.transform).anchoredPosition = new Vector2(x - 120f, y);
                ((RectTransform)lbl.transform).sizeDelta = new Vector2(240f, 40f);

                var btn = UiFactory.CreateButton(parent, $"Rebind_{title}", "...", theme, clickCue, false, new Vector2(220f, 50f), new Vector2(x + 130f, y), null);
                var btnLabel = btn.GetComponentInChildren<TMP_Text>();
                btnLabel.fontSize = 22f;
                int capturedIdx = idx;
                btn.GetComponent<Button>().onClick.AddListener(() => StartRebind(action, capturedIdx, btnLabel));
                _rebindRows.Add((action, capturedIdx, btnLabel));
                y -= 62f;
            }
        }

        private void StartRebind(InputAction action, int bindingIndex, TMP_Text label)
        {
            _activeRebind?.Cancel();
            bool wasEnabled = action.enabled;
            action.Disable();
            label.text = "PRESS KEY...";

            _activeRebind = action.PerformInteractiveRebinding(bindingIndex)
                .WithCancelingThrough("<Keyboard>/escape")
                .OnComplete(op =>
                {
                    op.Dispose();
                    _activeRebind = null;
                    if (wasEnabled) action.Enable();
                    if (_settings != null && inputActions != null)
                    {
                        _settings.Current.inputRebindsJson = inputActions.SaveBindingOverridesAsJson();
                        _settings.ApplyAndSave();
                    }
                    RefreshRebindLabels();
                })
                .OnCancel(op =>
                {
                    op.Dispose();
                    _activeRebind = null;
                    if (wasEnabled) action.Enable();
                    RefreshRebindLabels();
                })
                .Start();
        }

        private void ResetControls()
        {
            if (inputActions != null) inputActions.RemoveAllBindingOverrides();
            if (_settings != null)
            {
                _settings.Current.inputRebindsJson = string.Empty;
                _settings.ApplyAndSave();
            }
            RefreshRebindLabels();
        }

        private void RefreshRebindLabels()
        {
            foreach (var (action, idx, label) in _rebindRows)
            {
                if (action != null && label != null && idx < action.bindings.Count)
                {
                    label.text = action.GetBindingDisplayString(idx);
                }
            }
        }

        private void SyncFromSettings()
        {
            if (_settings == null) ServiceLocator.TryGet(out _settings);
            if (_settings == null) return;
            var c = _settings.Current;
            if (_masterSlider != null) _masterSlider.SetValueWithoutNotify(c.masterVolume);
            if (_musicSlider != null) _musicSlider.SetValueWithoutNotify(c.musicVolume);
            if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(c.sfxVolume);
            if (_shakeSlider != null) _shakeSlider.SetValueWithoutNotify(c.screenShake);
            if (_fullscreenToggle != null) _fullscreenToggle.SetIsOnWithoutNotify(c.fullscreen);
            if (_vsyncToggle != null) _vsyncToggle.SetIsOnWithoutNotify(c.vsync);
            if (_assistTrajToggle != null) _assistTrajToggle.SetIsOnWithoutNotify(c.assistTrajectory);
            if (_assistSlowToggle != null) _assistSlowToggle.SetIsOnWithoutNotify(c.assistSlowSpeed);
            if (_assistShellToggle != null) _assistShellToggle.SetIsOnWithoutNotify(c.assistExtraShell);
            if (_resDropdown != null)
            {
                int idx = c.resolutionWidth == 1280 ? 0 : (c.resolutionWidth >= 2560 ? 2 : 1);
                _resDropdown.SetValueWithoutNotify(idx);
            }
            RefreshRebindLabels();
        }

        private Slider CreateSliderRow(Transform parent, string labelText, Vector2 pos, UnityEngine.Events.UnityAction<float> onChanged)
        {
            var lbl = UiFactory.CreateText(parent, $"Lbl_{labelText}", labelText, theme.bodyFont, 26f, theme.ink, TextAlignmentOptions.Left);
            ((RectTransform)lbl.transform).anchoredPosition = pos + new Vector2(-120f, 0f);
            ((RectTransform)lbl.transform).sizeDelta = new Vector2(240f, 38f);

            var go = new GameObject($"Slider_{labelText}", typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos + new Vector2(130f, 0f);
            rt.sizeDelta = new Vector2(240f, 30f);

            var bg = new GameObject("Bg", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(go.transform, false);
            var bgrt = (RectTransform)bg.transform;
            bgrt.anchorMin = new Vector2(0f, 0.35f);
            bgrt.anchorMax = new Vector2(1f, 0.65f);
            bgrt.offsetMin = Vector2.zero;
            bgrt.offsetMax = Vector2.zero;
            bg.GetComponent<Image>().color = theme.ink;

            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            var fart = (RectTransform)fillArea.transform;
            fart.anchorMin = new Vector2(0f, 0.35f);
            fart.anchorMax = new Vector2(1f, 0.65f);
            fart.offsetMin = Vector2.zero;
            fart.offsetMax = Vector2.zero;

            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            fill.GetComponent<Image>().color = theme.kickOrange;

            var handleArea = new GameObject("HandleArea", typeof(RectTransform));
            handleArea.transform.SetParent(go.transform, false);
            var hart = (RectTransform)handleArea.transform;
            hart.anchorMin = Vector2.zero;
            hart.anchorMax = Vector2.one;
            hart.offsetMin = Vector2.zero;
            hart.offsetMax = Vector2.zero;

            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(handleArea.transform, false);
            ((RectTransform)handle.transform).sizeDelta = new Vector2(22f, 32f);
            handle.GetComponent<Image>().color = theme.teal;

            var slider = go.GetComponent<Slider>();
            slider.fillRect = (RectTransform)fill.transform;
            slider.handleRect = (RectTransform)handle.transform;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.onValueChanged.AddListener(onChanged);
            return slider;
        }

        private Toggle CreateToggleRow(Transform parent, string labelText, Vector2 pos, UnityEngine.Events.UnityAction<bool> onChanged)
        {
            var go = new GameObject($"Toggle_{labelText}", typeof(RectTransform), typeof(Toggle));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(460f, 40f);

            var box = new GameObject("Box", typeof(RectTransform), typeof(Image));
            box.transform.SetParent(go.transform, false);
            var brt = (RectTransform)box.transform;
            brt.anchorMin = new Vector2(0f, 0.5f);
            brt.anchorMax = new Vector2(0f, 0.5f);
            brt.anchoredPosition = new Vector2(20f, 0f);
            brt.sizeDelta = new Vector2(32f, 32f);
            box.GetComponent<Image>().color = theme.ink;

            var check = new GameObject("Check", typeof(RectTransform), typeof(Image));
            check.transform.SetParent(box.transform, false);
            var crt = (RectTransform)check.transform;
            crt.anchorMin = new Vector2(0.18f, 0.18f);
            crt.anchorMax = new Vector2(0.82f, 0.82f);
            crt.offsetMin = Vector2.zero;
            crt.offsetMax = Vector2.zero;
            check.GetComponent<Image>().color = theme.kickOrange;

            var lbl = UiFactory.CreateText(go.transform, "Label", labelText, theme.bodyFont, 26f, theme.ink, TextAlignmentOptions.Left);
            var lrt = (RectTransform)lbl.transform;
            lrt.anchorMin = new Vector2(0f, 0f);
            lrt.anchorMax = new Vector2(1f, 1f);
            lrt.offsetMin = new Vector2(52f, 0f);
            lrt.offsetMax = Vector2.zero;

            var toggle = go.GetComponent<Toggle>();
            toggle.targetGraphic = box.GetComponent<Image>();
            toggle.graphic = check.GetComponent<Image>();
            toggle.onValueChanged.AddListener(onChanged);
            return toggle;
        }

        private TMP_Dropdown CreateResolutionDropdown(Transform parent, Vector2 pos)
        {
            var lbl = UiFactory.CreateText(parent, "ResLbl", "Resolution", theme.bodyFont, 26f, theme.ink, TextAlignmentOptions.Left);
            ((RectTransform)lbl.transform).anchoredPosition = pos + new Vector2(-120f, 0f);
            ((RectTransform)lbl.transform).sizeDelta = new Vector2(240f, 38f);

            var go = new GameObject("ResDropdown", typeof(RectTransform), typeof(Image), typeof(TMP_Dropdown));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos + new Vector2(130f, 0f);
            rt.sizeDelta = new Vector2(240f, 44f);
            go.GetComponent<Image>().color = theme.ink;

            var cap = UiFactory.CreateText(go.transform, "Caption", "1920 x 1080", theme.bodyFont, 22f, theme.cream);
            var crt = (RectTransform)cap.transform;
            crt.anchorMin = Vector2.zero;
            crt.anchorMax = Vector2.one;
            crt.offsetMin = Vector2.zero;
            crt.offsetMax = Vector2.zero;

            var dd = go.GetComponent<TMP_Dropdown>();
            dd.captionText = cap;
            dd.options.Add(new TMP_Dropdown.OptionData("1280 x 720"));
            dd.options.Add(new TMP_Dropdown.OptionData("1920 x 1080"));
            dd.options.Add(new TMP_Dropdown.OptionData("2560 x 1440"));
            dd.onValueChanged.AddListener(idx =>
            {
                if (_settings == null) return;
                (_settings.Current.resolutionWidth, _settings.Current.resolutionHeight) = idx switch
                {
                    0 => (1280, 720),
                    2 => (2560, 1440),
                    _ => (1920, 1080)
                };
                _settings.ApplyAndSave();
            });
            return dd;
        }
    }
}
