using System.Collections;
using Kickback.Level;
using Kickback.Save;
using Portfolio.Core.Audio;
using Portfolio.Core.Events;
using Portfolio.Core.Juice;
using Portfolio.Core.Scenes;
using Portfolio.Core.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Kickback.UI
{
    /// <summary>Manages in-level Pause, Death Card ("Wrecked" 0.5s), Level Complete, and Gauntlet Game Over overlays.</summary>
    public class PauseAndOverlaysController : MonoBehaviour
    {
        [SerializeField] private UiTheme theme;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private LevelResultEventChannel levelCompletedChannel;
        [SerializeField] private Sprite starFullSprite;
        [SerializeField] private Sprite starEmptySprite;
        [SerializeField] private Sprite assistIconSprite;
        [SerializeField] private Sprite stampFrameSprite;
        [SerializeField] private Portfolio.Core.Audio.SfxCue clickCue;
        [SerializeField] private Portfolio.Core.Audio.SfxCue[] starCues;

        private GameStateMachine _gsm;
        private LevelSession _session;
        private GameCatalog _catalog;

        private GameObject _pauseRoot;
        private GameObject _deathCardRoot;
        private TMP_Text _deathCardCountText;
        private GameObject _completeRoot;
        private GameObject _gameOverRoot;
        private SettingsPanelController _settingsPanel;

        private TMP_Text _compTimeText;
        private TMP_Text _compBestText;
        private GameObject _newBestStamp;
        private GameObject _assistBadge;
        private Image[] _compStars;
        private Button _nextBtn;
        private LevelCompletionResult _lastResult;

        private TMP_Text _goClearedText;
        private TMP_Text _goTotalTimeText;
        private TMP_Text _goBestText;

        public void Configure(
            UiTheme uiTheme,
            InputActionAsset actions,
            LevelResultEventChannel completedEv,
            Sprite starFull,
            Sprite starEmpty,
            Sprite assistIcon,
            Sprite stampFrame,
            Portfolio.Core.Audio.SfxCue uiClick,
            Portfolio.Core.Audio.SfxCue[] starSounds)
        {
            theme = uiTheme;
            inputActions = actions;
            levelCompletedChannel = completedEv;
            starFullSprite = starFull;
            starEmptySprite = starEmpty;
            assistIconSprite = assistIcon;
            stampFrameSprite = stampFrame;
            clickCue = uiClick;
            starCues = starSounds;
        }

        private void Awake()
        {
            ServiceLocator.TryGet(out _gsm);
            ServiceLocator.TryGet(out _catalog);
            _session = FindFirstObjectByType<LevelSession>();
            BuildAllOverlays();
        }

        private void OnEnable()
        {
            if (_gsm == null) ServiceLocator.TryGet(out _gsm);
            if (_gsm != null) _gsm.StateChanged += OnStateChanged;
            if (levelCompletedChannel != null) levelCompletedChannel.Raised += OnLevelCompleted;
            if (ServiceLocator.TryGet<GauntletRun>(out var gauntlet)) gauntlet.RunOver += OnGauntletOver;
        }

        private void OnDisable()
        {
            if (_gsm != null) _gsm.StateChanged -= OnStateChanged;
            if (levelCompletedChannel != null) levelCompletedChannel.Raised -= OnLevelCompleted;
            if (ServiceLocator.TryGet<GauntletRun>(out var gauntlet)) gauntlet.RunOver -= OnGauntletOver;
        }

        private void BuildAllOverlays()
        {
            BuildPauseOverlay();
            BuildDeathCard();
            BuildCompleteOverlay();
            BuildGameOverOverlay();

            var settingsGo = new GameObject("SettingsOverlay", typeof(RectTransform), typeof(SettingsPanelController));
            settingsGo.transform.SetParent(transform, false);
            _settingsPanel = settingsGo.GetComponent<SettingsPanelController>();
            _settingsPanel.Initialize(theme, inputActions, clickCue, () =>
            {
                if (_gsm != null) _gsm.SetState(GameState.Paused);
            });
            settingsGo.SetActive(false);
        }

        private void BuildPauseOverlay()
        {
            _pauseRoot = CreateFullscreenDim("PauseOverlay", 0.60f);
            var panel = UiFactory.CreatePanel(_pauseRoot.transform, "PausePanel", theme, new Vector2(560f, 640f), Vector2.zero);

            var title = UiFactory.CreateText(panel, "Title", "PAUSED", theme.headingFont, 56f, theme.ink);
            ((RectTransform)title.transform).anchoredPosition = new Vector2(0f, 240f);
            ((RectTransform)title.transform).sizeDelta = new Vector2(460f, 70f);

            UiFactory.CreateButton(panel, "ResumeBtn", "RESUME", theme, clickCue, true, new Vector2(360f, 74f), new Vector2(0f, 130f), () => _gsm?.SetState(GameState.Playing));
            UiFactory.CreateButton(panel, "RestartBtn", "RESTART", theme, clickCue, false, new Vector2(360f, 74f), new Vector2(0f, 40f), () => { _gsm?.SetState(GameState.Playing); _session?.QuickRestart(); });
            UiFactory.CreateButton(panel, "SettingsBtn", "SETTINGS", theme, clickCue, false, new Vector2(360f, 74f), new Vector2(0f, -50f), () => _gsm?.SetState(GameState.Settings));
            UiFactory.CreateButton(panel, "LevelSelectBtn", "LEVEL SELECT", theme, clickCue, false, new Vector2(360f, 74f), new Vector2(0f, -140f), () => LoadMenuScene("LevelSelect"));
            UiFactory.CreateButton(panel, "MainMenuBtn", "MAIN MENU", theme, clickCue, false, new Vector2(360f, 74f), new Vector2(0f, -230f), () => LoadMenuScene("MainMenu"));
            _pauseRoot.SetActive(false);
        }

        private void BuildDeathCard()
        {
            _deathCardRoot = new GameObject("DeathCard", typeof(RectTransform));
            _deathCardRoot.transform.SetParent(transform, false);
            var rt = (RectTransform)_deathCardRoot.transform;
            rt.sizeDelta = new Vector2(420f, 170f);
            rt.anchoredPosition = new Vector2(0f, 160f);

            var stamp = new GameObject("Stamp", typeof(RectTransform), typeof(Image));
            stamp.transform.SetParent(rt, false);
            var srt = (RectTransform)stamp.transform;
            srt.anchorMin = Vector2.zero;
            srt.anchorMax = Vector2.one;
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = Vector2.zero;
            var simg = stamp.GetComponent<Image>();
            simg.sprite = stampFrameSprite != null ? stampFrameSprite : (theme != null ? theme.stampFrameSprite : null);
            simg.type = Image.Type.Sliced;

            var wrecked = UiFactory.CreateText(rt, "WreckedText", "WRECKED", theme.headingFont, 48f, theme.hazardRed);
            ((RectTransform)wrecked.transform).anchoredPosition = new Vector2(0f, 20f);
            ((RectTransform)wrecked.transform).sizeDelta = new Vector2(380f, 60f);

            _deathCardCountText = UiFactory.CreateText(rt, "Deaths", "WRECKS: 1", theme.bodyFont, 26f, theme.ink);
            ((RectTransform)_deathCardCountText.transform).anchoredPosition = new Vector2(0f, -35f);
            ((RectTransform)_deathCardCountText.transform).sizeDelta = new Vector2(360f, 40f);
            _deathCardRoot.SetActive(false);
        }

        private void BuildCompleteOverlay()
        {
            _completeRoot = CreateFullscreenDim("CompleteOverlay", 0.55f);
            var panel = UiFactory.CreatePanel(_completeRoot.transform, "CompletePanel", theme, new Vector2(700f, 680f), Vector2.zero);

            var title = UiFactory.CreateText(panel, "Title", "LEVEL CLEAR!", theme.headingFont, 56f, theme.ink);
            ((RectTransform)title.transform).anchoredPosition = new Vector2(0f, 260f);
            ((RectTransform)title.transform).sizeDelta = new Vector2(600f, 70f);

            _compStars = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var sgo = new GameObject($"Star_{i}", typeof(RectTransform), typeof(Image));
                sgo.transform.SetParent(panel, false);
                var srt = (RectTransform)sgo.transform;
                srt.sizeDelta = new Vector2(96f, 96f);
                srt.anchoredPosition = new Vector2((i - 1) * 120f, 150f);
                var simg = sgo.GetComponent<Image>();
                simg.sprite = starEmptySprite;
                simg.preserveAspect = true;
                _compStars[i] = simg;
            }

            _compTimeText = UiFactory.CreateText(panel, "Time", "TIME: 00:00.00", theme.headingFont, 40f, theme.ink);
            ((RectTransform)_compTimeText.transform).anchoredPosition = new Vector2(0f, 40f);
            ((RectTransform)_compTimeText.transform).sizeDelta = new Vector2(560f, 52f);

            _compBestText = UiFactory.CreateText(panel, "Best", "BEST: 00:00.00", theme.bodyFont, 28f, theme.ink);
            ((RectTransform)_compBestText.transform).anchoredPosition = new Vector2(0f, -15f);
            ((RectTransform)_compBestText.transform).sizeDelta = new Vector2(560f, 42f);

            _newBestStamp = new GameObject("NewBest", typeof(RectTransform));
            _newBestStamp.transform.SetParent(panel, false);
            var nbrt = (RectTransform)_newBestStamp.transform;
            nbrt.anchoredPosition = new Vector2(215f, 45f);
            nbrt.sizeDelta = new Vector2(180f, 56f);
            var nbTxt = UiFactory.CreateText(nbrt, "Lbl", "NEW BEST!", theme.headingFont, 24f, theme.successGreen);
            ((RectTransform)nbTxt.transform).sizeDelta = new Vector2(180f, 48f);
            _newBestStamp.SetActive(false);

            _assistBadge = new GameObject("AssistBadge", typeof(RectTransform), typeof(Image));
            _assistBadge.transform.SetParent(panel, false);
            var abrt = (RectTransform)_assistBadge.transform;
            abrt.anchoredPosition = new Vector2(-240f, 260f);
            abrt.sizeDelta = new Vector2(54f, 54f);
            var abimg = _assistBadge.GetComponent<Image>();
            abimg.sprite = assistIconSprite;
            abimg.preserveAspect = true;
            _assistBadge.SetActive(false);

            var nextTin = UiFactory.CreateButton(panel, "NextBtn", "NEXT LEVEL", theme, clickCue, true, new Vector2(400f, 76f), new Vector2(0f, -100f), LoadNextLevel);
            _nextBtn = nextTin.GetComponent<Button>();
            UiFactory.CreateButton(panel, "RetryBtn", "RETRY", theme, clickCue, false, new Vector2(190f, 68f), new Vector2(-105f, -195f), () => { _completeRoot.SetActive(false); _session?.QuickRestart(); });
            UiFactory.CreateButton(panel, "SelectBtn", "LEVELS", theme, clickCue, false, new Vector2(190f, 68f), new Vector2(105f, -195f), () => LoadMenuScene("LevelSelect"));
            _completeRoot.SetActive(false);
        }

        private void BuildGameOverOverlay()
        {
            _gameOverRoot = CreateFullscreenDim("GameOverOverlay", 0.65f);
            var panel = UiFactory.CreatePanel(_gameOverRoot.transform, "GameOverPanel", theme, new Vector2(680f, 600f), Vector2.zero);

            var title = UiFactory.CreateText(panel, "Title", "GAUNTLET OVER", theme.headingFont, 56f, theme.hazardRed);
            ((RectTransform)title.transform).anchoredPosition = new Vector2(0f, 210f);
            ((RectTransform)title.transform).sizeDelta = new Vector2(580f, 70f);

            _goClearedText = UiFactory.CreateText(panel, "Cleared", "LEVELS CLEARED: 0 / 10", theme.headingFont, 34f, theme.ink);
            ((RectTransform)_goClearedText.transform).anchoredPosition = new Vector2(0f, 95f);
            ((RectTransform)_goClearedText.transform).sizeDelta = new Vector2(560f, 48f);

            _goTotalTimeText = UiFactory.CreateText(panel, "TotalTime", "TOTAL TIME: 00:00.00", theme.bodyFont, 28f, theme.ink);
            ((RectTransform)_goTotalTimeText.transform).anchoredPosition = new Vector2(0f, 30f);
            ((RectTransform)_goTotalTimeText.transform).sizeDelta = new Vector2(560f, 42f);

            _goBestText = UiFactory.CreateText(panel, "BestRun", "BEST RUN: --", theme.bodyFont, 28f, theme.teal);
            ((RectTransform)_goBestText.transform).anchoredPosition = new Vector2(0f, -25f);
            ((RectTransform)_goBestText.transform).sizeDelta = new Vector2(560f, 42f);

            UiFactory.CreateButton(panel, "RetryRunBtn", "RETRY RUN", theme, clickCue, true, new Vector2(360f, 74f), new Vector2(0f, -125f), () =>
            {
                if (ServiceLocator.TryGet<GauntletRun>(out var g)) g.RetryRun();
            });
            UiFactory.CreateButton(panel, "MainMenuBtn", "MAIN MENU", theme, clickCue, false, new Vector2(360f, 74f), new Vector2(0f, -215f), () => LoadMenuScene("MainMenu"));
            _gameOverRoot.SetActive(false);
        }

        private GameObject CreateFullscreenDim(string name, float alpha)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = new Color(0.118f, 0.141f, 0.188f, alpha);
            return go;
        }

        private void OnStateChanged(GameState prev, GameState next)
        {
            if (_pauseRoot != null) _pauseRoot.SetActive(next == GameState.Paused);
            if (_deathCardRoot != null)
            {
                _deathCardRoot.SetActive(next == GameState.DeathCard);
                if (next == GameState.DeathCard && _deathCardCountText != null && _session != null)
                {
                    _deathCardCountText.text = $"WRECKS: {_session.Deaths}";
                }
            }
            if (_settingsPanel != null)
            {
                if (next == GameState.Settings) _settingsPanel.Open();
                else _settingsPanel.gameObject.SetActive(false);
            }
        }

        private void OnLevelCompleted(LevelCompletionResult result)
        {
            _lastResult = result;
            if (_completeRoot == null) return;
            _completeRoot.SetActive(true);
            _compTimeText.text = $"TIME: {UiFactory.FormatTime(result.ClearTime)}";

            float displayBest = result.IsNewBest || result.PreviousBestTime <= 0f ? result.ClearTime : result.PreviousBestTime;
            _compBestText.text = $"BEST: {UiFactory.FormatTime(displayBest)}";
            _newBestStamp.SetActive(result.IsNewBest);
            _assistBadge.SetActive(result.UsedAssist);

            if (_nextBtn != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(_nextBtn.gameObject);
            }
            StartCoroutine(StampStarsRoutine(result.StarsEarned));
        }

        private IEnumerator StampStarsRoutine(int earned)
        {
            for (int i = 0; i < 3; i++)
            {
                _compStars[i].sprite = starEmptySprite;
                _compStars[i].transform.localScale = Vector3.one;
            }
            for (int i = 0; i < earned && i < 3; i++)
            {
                yield return new WaitForSecondsRealtime(0.22f);
                _compStars[i].sprite = starFullSprite;
                _compStars[i].transform.localScale = Vector3.one * 1.45f;
                if (starCues != null && i < starCues.Length && starCues[i] != null && ServiceLocator.TryGet<Portfolio.Core.Audio.IAudioService>(out var audio))
                {
                    audio.PlaySfx(starCues[i]);
                }
                yield return Tween.ScaleTo(_compStars[i].transform, Vector3.one, 0.18f, true, Tween.EaseOutBack);
            }
        }

        private void OnGauntletOver(bool victory)
        {
            if (_gameOverRoot == null) return;
            _gameOverRoot.SetActive(true);
            if (ServiceLocator.TryGet<GauntletRun>(out var g))
            {
                _goClearedText.text = victory ? $"WORLD {g.WorldIndex} CLEARED! ({g.LevelsCleared}/10)" : $"LEVELS CLEARED: {g.LevelsCleared} / 10";
                _goTotalTimeText.text = $"TOTAL TIME: {UiFactory.FormatTime(g.TotalTime)}";
                if (ServiceLocator.TryGet<ProgressService>(out var p))
                {
                    var best = p.GetGauntletBest(g.WorldIndex);
                    _goBestText.text = best != null ? $"BEST RUN: {best.bestLevelsCleared}/10 · {UiFactory.FormatTime(best.bestTotalTime)}" : "BEST RUN: --";
                }
            }
        }

        private void LoadNextLevel()
        {
            if (!ServiceLocator.TryGet(out SceneLoader loader)) return;
            int nextNum = _lastResult.LevelNumber + 1;
            var nextDef = _catalog != null ? _catalog.GetLevelByNumber(nextNum) : null;
            if (nextDef != null)
            {
                loader.LoadScene(nextDef.sceneName);
            }
            else
            {
                LoadMenuScene("LevelSelect");
            }
        }

        private void LoadMenuScene(string sceneName)
        {
            if (ServiceLocator.TryGet<GauntletRun>(out var g)) g.AbortRun();
            if (_catalog != null && _catalog.menuMusic != null && ServiceLocator.TryGet<Portfolio.Core.Audio.IAudioService>(out var audio))
            {
                audio.PlayMusic(_catalog.menuMusic);
            }
            if (ServiceLocator.TryGet<SceneLoader>(out var loader))
            {
                loader.LoadScene(sceneName);
            }
        }
    }
}
