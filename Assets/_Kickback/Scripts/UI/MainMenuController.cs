using System.Collections;
using System.Text;
using Kickback.Level;
using Kickback.Save;
using Portfolio.Core.Audio;
using Portfolio.Core.Juice;
using Portfolio.Core.Pooling;
using Portfolio.Core.Scenes;
using Portfolio.Core.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Kickback.UI
{
    /// <summary>Drives Title screen ("Press any key", Pip idling on crate), Main Menu, Credits, and Gauntlet launch.</summary>
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private UiTheme theme;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private SfxCue clickCue;
        [SerializeField] private Sprite titleBgSprite;
        [SerializeField] private Sprite emblemSprite;
        [SerializeField] private Sprite pipIdleSprite;
        [SerializeField] private Sprite crateSprite;
        [SerializeField] private Sprite smokeSprite;

        private GameStateMachine _gsm;
        private GameCatalog _catalog;
        private ProgressService _progress;

        private GameObject _titleGroup;
        private RectTransform _mainMenuPanel;
        private GameObject _creditsGroup;
        private RectTransform _creditsContent;
        private SettingsPanelController _settingsPanel;
        private TinButton _gauntletBtn;
        private TMP_Text _pressAnyKeyText;

        private bool _inTitle = true;

        public void Configure(
            UiTheme uiTheme,
            InputActionAsset actions,
            SfxCue uiClick,
            Sprite titleBg,
            Sprite emblem,
            Sprite pipSprite,
            Sprite crateSpr,
            Sprite smokeSpr)
        {
            theme = uiTheme;
            inputActions = actions;
            clickCue = uiClick;
            titleBgSprite = titleBg;
            emblemSprite = emblem;
            pipIdleSprite = pipSprite;
            crateSprite = crateSpr;
            smokeSprite = smokeSpr;
        }

        private void Awake()
        {
            ServiceLocator.TryGet(out _gsm);
            ServiceLocator.TryGet(out _catalog);
            ServiceLocator.TryGet(out _progress);
            BuildUi();
        }

        private void Start()
        {
            _gsm?.SetState(GameState.Title);
            if (_catalog != null && _catalog.menuMusic != null && ServiceLocator.TryGet<IAudioService>(out var audio))
            {
                audio.PlayMusic(_catalog.menuMusic);
            }
            StartCoroutine(TitleSmokeLoop());
        }

        private void Update()
        {
            if (_inTitle)
            {
                if (_pressAnyKeyText != null)
                {
                    var c = _pressAnyKeyText.color;
                    c.a = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3.5f);
                    _pressAnyKeyText.color = c;
                }

                bool pressed = (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) ||
                               (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
                               (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);
                if (pressed)
                {
                    EnterMainMenu();
                }
            }
            else if (_creditsGroup != null && _creditsGroup.activeSelf)
            {
                if (_creditsContent != null)
                {
                    _creditsContent.anchoredPosition += Vector2.up * (55f * Time.unscaledDeltaTime);
                }
                if ((Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) ||
                    (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
                    (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame))
                {
                    _creditsGroup.SetActive(false);
                    _mainMenuPanel.gameObject.SetActive(true);
                }
            }
        }

        private void EnterMainMenu()
        {
            _inTitle = false;
            if (clickCue != null && ServiceLocator.TryGet<IAudioService>(out var audio)) audio.PlaySfx(clickCue);
            _titleGroup.SetActive(false);
            _mainMenuPanel.gameObject.SetActive(true);
            _gsm?.SetState(GameState.MainMenu);

            _mainMenuPanel.anchoredPosition = new Vector2(560f, 0f);
            StartCoroutine(Tween.AnchoredMoveTo(_mainMenuPanel, new Vector2(-460f, 0f), 0.20f, true));
        }

        private void BuildUi()
        {
            var rt = GetComponent<RectTransform>() ?? gameObject.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var bg = new GameObject("TitleBg", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(transform, false);
            var bgrt = (RectTransform)bg.transform;
            bgrt.anchorMin = Vector2.zero;
            bgrt.anchorMax = Vector2.one;
            bgrt.offsetMin = Vector2.zero;
            bgrt.offsetMax = Vector2.zero;
            var bgImg = bg.GetComponent<Image>();
            bgImg.sprite = titleBgSprite;
            bgImg.preserveAspect = false;

            // Title screen group
            _titleGroup = new GameObject("TitleGroup", typeof(RectTransform));
            _titleGroup.transform.SetParent(transform, false);
            var trt = (RectTransform)_titleGroup.transform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            if (emblemSprite != null)
            {
                var emb = new GameObject("Emblem", typeof(RectTransform), typeof(Image));
                emb.transform.SetParent(_titleGroup.transform, false);
                var ert = (RectTransform)emb.transform;
                ert.sizeDelta = new Vector2(220f, 220f);
                ert.anchoredPosition = new Vector2(-440f, 220f);
                emb.GetComponent<Image>().sprite = emblemSprite;
                emb.GetComponent<Image>().preserveAspect = true;
            }

            var titleTxt = UiFactory.CreateText(_titleGroup.transform, "GameTitle", "KICKBACK", theme.headingFont, 96f, theme.cream);
            ((RectTransform)titleTxt.transform).anchoredPosition = new Vector2(-440f, 40f);
            ((RectTransform)titleTxt.transform).sizeDelta = new Vector2(720f, 120f);

            _pressAnyKeyText = UiFactory.CreateText(_titleGroup.transform, "PressAnyKey", "PRESS ANY KEY", theme.headingFont, 36f, theme.kickOrange);
            ((RectTransform)_pressAnyKeyText.transform).anchoredPosition = new Vector2(-440f, -90f);
            ((RectTransform)_pressAnyKeyText.transform).sizeDelta = new Vector2(560f, 60f);

            // Pip idling on a crate (bottom left-center)
            if (crateSprite != null && pipIdleSprite != null)
            {
                var crateGo = new GameObject("IdleCrate", typeof(RectTransform), typeof(Image));
                crateGo.transform.SetParent(_titleGroup.transform, false);
                var crt = (RectTransform)crateGo.transform;
                crt.sizeDelta = new Vector2(128f, 128f);
                crt.anchoredPosition = new Vector2(-440f, -340f);
                crateGo.GetComponent<Image>().sprite = crateSprite;

                var pipGo = new GameObject("IdlePip", typeof(RectTransform), typeof(Image));
                pipGo.transform.SetParent(_titleGroup.transform, false);
                var prt = (RectTransform)pipGo.transform;
                prt.sizeDelta = new Vector2(128f, 128f);
                prt.anchoredPosition = new Vector2(-440f, -214f);
                pipGo.GetComponent<Image>().sprite = pipIdleSprite;
            }

            // Main Menu Panel (hidden until key press)
            _mainMenuPanel = UiFactory.CreatePanel(transform, "MainMenuPanel", theme, new Vector2(560f, 660f), new Vector2(-460f, 0f));
            var menuHdr = UiFactory.CreateText(_mainMenuPanel, "Header", "KICKBACK", theme.headingFont, 56f, theme.ink);
            ((RectTransform)menuHdr.transform).anchoredPosition = new Vector2(0f, 250f);
            ((RectTransform)menuHdr.transform).sizeDelta = new Vector2(460f, 70f);

            UiFactory.CreateButton(_mainMenuPanel, "PlayBtn", "PLAY", theme, clickCue, true, new Vector2(380f, 78f), new Vector2(0f, 140f), () =>
            {
                if (ServiceLocator.TryGet<SceneLoader>(out var loader)) loader.LoadScene("LevelSelect");
            });

            bool gauntletUnlocked = _progress != null && _progress.IsGauntletUnlocked;
            _gauntletBtn = UiFactory.CreateButton(_mainMenuPanel, "GauntletBtn", "GAUNTLET", theme, clickCue, false, new Vector2(380f, 78f), new Vector2(0f, 45f), () =>
            {
                if (ServiceLocator.TryGet<GauntletRun>(out var g)) g.StartWorldRun(1);
            });
            _gauntletBtn.SetInteractable(gauntletUnlocked);

            UiFactory.CreateButton(_mainMenuPanel, "SettingsBtn", "SETTINGS", theme, clickCue, false, new Vector2(380f, 78f), new Vector2(0f, -50f), () =>
            {
                _mainMenuPanel.gameObject.SetActive(false);
                _gsm?.SetState(GameState.Settings);
                _settingsPanel.Open();
            });

            UiFactory.CreateButton(_mainMenuPanel, "CreditsBtn", "CREDITS", theme, clickCue, false, new Vector2(380f, 78f), new Vector2(0f, -145f), OpenCredits);

#if !UNITY_WEBGL
            UiFactory.CreateButton(_mainMenuPanel, "QuitBtn", "QUIT", theme, clickCue, false, new Vector2(380f, 78f), new Vector2(0f, -240f), () =>
            {
                Application.Quit();
            });
#endif
            _mainMenuPanel.gameObject.SetActive(false);

            // Settings overlay
            var settingsGo = new GameObject("SettingsOverlay", typeof(RectTransform), typeof(SettingsPanelController));
            settingsGo.transform.SetParent(transform, false);
            _settingsPanel = settingsGo.GetComponent<SettingsPanelController>();
            _settingsPanel.Initialize(theme, inputActions, clickCue, () =>
            {
                _gsm?.SetState(GameState.MainMenu);
                _mainMenuPanel.gameObject.SetActive(true);
            });
            settingsGo.SetActive(false);

            BuildCreditsOverlay();
        }

        private void BuildCreditsOverlay()
        {
            _creditsGroup = new GameObject("CreditsOverlay", typeof(RectTransform), typeof(Image));
            _creditsGroup.transform.SetParent(transform, false);
            var rt = (RectTransform)_creditsGroup.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            _creditsGroup.GetComponent<Image>().color = new Color(0.118f, 0.141f, 0.188f, 0.92f);

            var sb = new StringBuilder();
            sb.AppendLine("KICKBACK\n");
            sb.AppendLine("DESIGN & ENGINEERING\ntechin\n");
            sb.AppendLine("ENGINE & PACKAGES\nUnity 6 LTS · 2D URP · Cinemachine 3 · Input System · TextMeshPro\n");
            sb.AppendLine("FONTS (SIL Open Font License)\nRusso One · Nunito\n");
            sb.AppendLine("AUDIO\nProcedural CC0 Synthesized SFX & Loops\n");

            if (_progress != null && _progress.IsFullCreditsUnlocked && _catalog != null && _catalog.allLevels != null)
            {
                sb.AppendLine("--- DEVELOPER GOLD TIMES (90/90 STARS!) ---\n");
                foreach (var lvl in _catalog.allLevels)
                {
                    if (lvl != null) sb.AppendLine($"{lvl.id} {lvl.displayName}: {UiFactory.FormatTime(lvl.developerTime)}");
                }
            }
            sb.AppendLine("\n\nPRESS ANY KEY TO RETURN");

            var txt = UiFactory.CreateText(_creditsGroup.transform, "CreditsText", sb.ToString(), theme.bodyFont, 30f, theme.cream);
            _creditsContent = (RectTransform)txt.transform;
            _creditsContent.sizeDelta = new Vector2(1100f, 1800f);
            _creditsContent.anchoredPosition = new Vector2(0f, -620f);
            _creditsGroup.SetActive(false);
        }

        private void OpenCredits()
        {
            _mainMenuPanel.gameObject.SetActive(false);
            _creditsGroup.SetActive(true);
            if (_creditsContent != null) _creditsContent.anchoredPosition = new Vector2(0f, -620f);
        }

        private IEnumerator TitleSmokeLoop()
        {
            while (_inTitle)
            {
                yield return new WaitForSecondsRealtime(3.0f);
                if (!_inTitle || smokeSprite == null || _titleGroup == null) continue;
                var puff = new GameObject("TitleSmoke", typeof(RectTransform), typeof(Image));
                puff.transform.SetParent(_titleGroup.transform, false);
                var prt = (RectTransform)puff.transform;
                prt.sizeDelta = new Vector2(48f, 48f);
                prt.anchoredPosition = new Vector2(-385f, -205f);
                var pimg = puff.GetComponent<Image>();
                pimg.sprite = smokeSprite;
                StartCoroutine(AnimateTitlePuff(prt, pimg));
            }
        }

        private IEnumerator AnimateTitlePuff(RectTransform rt, Image img)
        {
            float t = 0f;
            while (t < 0.8f && rt != null)
            {
                t += Time.unscaledDeltaTime;
                rt.anchoredPosition += new Vector2(45f * Time.unscaledDeltaTime, 35f * Time.unscaledDeltaTime);
                float u = t / 0.8f;
                rt.localScale = Vector3.one * (0.7f + u * 0.9f);
                var c = img.color;
                c.a = 1f - u;
                img.color = c;
                yield return null;
            }
            if (rt != null) Destroy(rt.gameObject);
        }
    }
}
