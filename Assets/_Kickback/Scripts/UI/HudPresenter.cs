using System.Collections;
using System.Collections.Generic;
using Kickback.Level;
using Kickback.Player;
using Portfolio.Core.Events;
using Portfolio.Core.Juice;
using Portfolio.Core.Scenes;
using Portfolio.Core.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kickback.UI
{
    /// <summary>Gameplay HUD: top-left shells, top-center deaths (+ gauntlet lives), top-right timer, sliding level banner.</summary>
    public class HudPresenter : MonoBehaviour
    {
        [SerializeField] private UiTheme theme;
        [SerializeField] private Sprite shellFullSprite;
        [SerializeField] private Sprite shellEmptySprite;
        [SerializeField] private IntEventChannel ammoChangedChannel;
        [SerializeField] private IntEventChannel deathCountChannel;
        [SerializeField] private VoidEventChannel reloadChannel;

        [SerializeField] private RectTransform shellsContainer;
        [SerializeField] private TMP_Text deathsText;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text gauntletLivesText;
        [SerializeField] private RectTransform levelBanner;
        [SerializeField] private TMP_Text levelBannerText;

        private readonly List<Image> _shellIcons = new List<Image>();
        private LevelSession _session;
        private PlayerAmmo _ammo;
        private GauntletRun _gauntlet;
        private int _lastShellCount = -1;

        public void Configure(
            UiTheme uiTheme,
            Sprite shellFull,
            Sprite shellEmpty,
            IntEventChannel ammoEv,
            IntEventChannel deathEv,
            VoidEventChannel reloadEv,
            RectTransform shellsRoot,
            TMP_Text deaths,
            TMP_Text timer,
            TMP_Text lives,
            RectTransform banner,
            TMP_Text bannerText)
        {
            theme = uiTheme;
            shellFullSprite = shellFull;
            shellEmptySprite = shellEmpty;
            ammoChangedChannel = ammoEv;
            deathCountChannel = deathEv;
            reloadChannel = reloadEv;
            shellsContainer = shellsRoot;
            deathsText = deaths;
            timerText = timer;
            gauntletLivesText = lives;
            levelBanner = banner;
            levelBannerText = bannerText;
        }

        private void OnEnable()
        {
            if (ammoChangedChannel != null) ammoChangedChannel.Raised += OnAmmoChannelChanged;
            if (deathCountChannel != null) deathCountChannel.Raised += OnDeathChannelChanged;
            if (reloadChannel != null) reloadChannel.Raised += OnReloaded;
        }

        private void OnDisable()
        {
            if (ammoChangedChannel != null) ammoChangedChannel.Raised -= OnAmmoChannelChanged;
            if (deathCountChannel != null) deathCountChannel.Raised -= OnDeathChannelChanged;
            if (reloadChannel != null) reloadChannel.Raised -= OnReloaded;
            if (_ammo != null) _ammo.EmptyFireAttempted -= OnEmptyFire;
            if (_gauntlet != null) _gauntlet.LivesChanged -= OnGauntletLivesChanged;
        }

        private void Start()
        {
            _session = FindFirstObjectByType<LevelSession>();
            _ammo = FindFirstObjectByType<PlayerAmmo>();
            if (_ammo != null)
            {
                _ammo.EmptyFireAttempted += OnEmptyFire;
                RebuildShellIcons(_ammo.MaxShells);
                UpdateShellVisuals(_ammo.CurrentShells);
            }

            if (ServiceLocator.TryGet(out _gauntlet) && _gauntlet.IsActive)
            {
                _gauntlet.LivesChanged += OnGauntletLivesChanged;
                if (gauntletLivesText != null)
                {
                    gauntletLivesText.gameObject.SetActive(true);
                    gauntletLivesText.text = $"LIVES: {_gauntlet.LivesRemaining}";
                }
            }
            else if (gauntletLivesText != null)
            {
                gauntletLivesText.gameObject.SetActive(false);
            }

            OnDeathChannelChanged(_session != null ? _session.Deaths : 0);

            if (_session != null && _session.Root != null && _session.Root.Definition != null && levelBanner != null)
            {
                var def = _session.Root.Definition;
                if (levelBannerText != null) levelBannerText.text = $"{def.levelNumber:00} · {def.displayName}";
                StartCoroutine(LevelBannerRoutine());
            }
        }

        private void Update()
        {
            if (_session != null && timerText != null)
            {
                timerText.text = UiFactory.FormatTime(_session.ElapsedTime);
            }
        }

        private void OnAmmoChannelChanged(int current)
        {
            int max = _ammo != null ? _ammo.MaxShells : 2;
            if (_shellIcons.Count != max) RebuildShellIcons(max);
            UpdateShellVisuals(current);
        }

        private void RebuildShellIcons(int max)
        {
            if (shellsContainer == null) return;
            for (int i = shellsContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(shellsContainer.GetChild(i).gameObject);
            }
            _shellIcons.Clear();
            for (int i = 0; i < max; i++)
            {
                var go = new GameObject($"Shell_{i}", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(shellsContainer, false);
                var rt = (RectTransform)go.transform;
                rt.sizeDelta = new Vector2(54f, 54f);
                rt.anchoredPosition = new Vector2(i * 62f, 0f);
                var img = go.GetComponent<Image>();
                img.preserveAspect = true;
                _shellIcons.Add(img);
            }
        }

        private void UpdateShellVisuals(int current)
        {
            for (int i = 0; i < _shellIcons.Count; i++)
            {
                bool full = i < current;
                _shellIcons[i].sprite = full ? shellFullSprite : shellEmptySprite;
                _shellIcons[i].color = Color.white;
                if (_lastShellCount >= 0 && full != (i < _lastShellCount))
                {
                    StartCoroutine(PopIcon(_shellIcons[i].transform));
                }
            }
            _lastShellCount = current;
        }

        private void OnReloaded()
        {
            foreach (var icon in _shellIcons)
            {
                if (icon != null) StartCoroutine(PopIcon(icon.transform));
            }
        }

        private void OnEmptyFire()
        {
            StartCoroutine(FlashEmptyRed());
        }

        private void OnDeathChannelChanged(int deaths)
        {
            if (deathsText != null) deathsText.text = $"WRECKS: {deaths}";
        }

        private void OnGauntletLivesChanged(int lives)
        {
            if (gauntletLivesText != null) gauntletLivesText.text = $"LIVES: {lives}";
        }

        private IEnumerator PopIcon(Transform t)
        {
            yield return Tween.ScaleTo(t, Vector3.one * 1.25f, 0.06f, true);
            yield return Tween.ScaleTo(t, Vector3.one, 0.09f, true);
        }

        private IEnumerator FlashEmptyRed()
        {
            Color red = theme != null ? theme.hazardRed : new Color32(0xE5, 0x48, 0x4D, 0xFF);
            foreach (var ic in _shellIcons) if (ic != null) ic.color = red;
            yield return new WaitForSecondsRealtime(0.14f);
            foreach (var ic in _shellIcons) if (ic != null) ic.color = Color.white;
        }

        private IEnumerator LevelBannerRoutine()
        {
            levelBanner.gameObject.SetActive(true);
            levelBanner.anchoredPosition = new Vector2(0f, 140f);
            yield return Tween.AnchoredMoveTo(levelBanner, new Vector2(0f, -110f), 0.25f, true, Tween.EaseOutCubic);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Tween.AnchoredMoveTo(levelBanner, new Vector2(0f, 140f), 0.25f, true, Tween.EaseOutCubic);
            levelBanner.gameObject.SetActive(false);
        }
    }
}
