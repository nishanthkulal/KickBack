using Kickback.Level;
using Kickback.Save;
using Portfolio.Core.Audio;
using Portfolio.Core.Scenes;
using Portfolio.Core.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kickback.UI
{
    /// <summary>Level Select screen with 3 World tabs, banner art, 10 level tiles per world, stars, best time, and total stars.</summary>
    public class LevelSelectController : MonoBehaviour
    {
        [SerializeField] private UiTheme theme;
        [SerializeField] private SfxCue clickCue;
        [SerializeField] private Sprite starFullSprite;
        [SerializeField] private Sprite starEmptySprite;
        [SerializeField] private Sprite lockSprite;

        private GameCatalog _catalog;
        private ProgressService _progress;
        private GameStateMachine _gsm;
        private int _selectedWorld = 1;

        private Image _bannerImage;
        private TMP_Text _worldTitleText;
        private TMP_Text _totalStarsText;
        private Transform _gridRoot;
        private TinButton _gauntletWorldBtn;

        public void Configure(UiTheme uiTheme, SfxCue uiClick, Sprite starFull, Sprite starEmpty, Sprite lockSpr)
        {
            theme = uiTheme;
            clickCue = uiClick;
            starFullSprite = starFull;
            starEmptySprite = starEmpty;
            lockSprite = lockSpr;
        }

        private void Awake()
        {
            ServiceLocator.TryGet(out _catalog);
            ServiceLocator.TryGet(out _progress);
            ServiceLocator.TryGet(out _gsm);
            BuildUi();
        }

        private void Start()
        {
            _gsm?.SetState(GameState.LevelSelect);
            SelectWorld(1);
        }

        private void BuildUi()
        {
            var rt = GetComponent<RectTransform>() ?? gameObject.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var bg = new GameObject("Bg", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(transform, false);
            var bgrt = (RectTransform)bg.transform;
            bgrt.anchorMin = Vector2.zero;
            bgrt.anchorMax = Vector2.one;
            bgrt.offsetMin = Vector2.zero;
            bgrt.offsetMax = Vector2.zero;
            bg.GetComponent<Image>().color = theme.ink;

            var panel = UiFactory.CreatePanel(transform, "LevelSelectPanel", theme, new Vector2(1680f, 940f), Vector2.zero);

            var hdr = UiFactory.CreateText(panel, "Heading", "SELECT LEVEL", theme.headingFont, 56f, theme.ink, TextAlignmentOptions.Left);
            ((RectTransform)hdr.transform).anchoredPosition = new Vector2(-500f, 400f);
            ((RectTransform)hdr.transform).sizeDelta = new Vector2(560f, 70f);

            int stars = _progress != null ? _progress.TotalStars : 0;
            _totalStarsText = UiFactory.CreateText(panel, "TotalStars", $"STARS: {stars} / 90", theme.headingFont, 40f, theme.starGold, TextAlignmentOptions.Right);
            ((RectTransform)_totalStarsText.transform).anchoredPosition = new Vector2(460f, 400f);
            ((RectTransform)_totalStarsText.transform).sizeDelta = new Vector2(520f, 60f);

            // World tabs
            for (int w = 1; w <= 3; w++)
            {
                int captured = w;
                string wName = w == 1 ? "1. SCRAPYARD" : (w == 2 ? "2. FOUNDRY" : "3. SKYWORKS");
                var tab = UiFactory.CreateButton(panel, $"WorldTab_{w}", wName, theme, clickCue, w == 1, new Vector2(340f, 68f), new Vector2(-460f + (w - 1) * 365f, 320f), () => SelectWorld(captured));
                bool unlocked = _progress == null || _progress.IsWorldUnlocked(w);
                tab.SetInteractable(unlocked);
            }

            // World banner
            var banGo = new GameObject("WorldBanner", typeof(RectTransform), typeof(Image));
            banGo.transform.SetParent(panel, false);
            var brt = (RectTransform)banGo.transform;
            brt.anchoredPosition = new Vector2(0f, 200f);
            brt.sizeDelta = new Vector2(1100f, 140f);
            _bannerImage = banGo.GetComponent<Image>();
            _bannerImage.preserveAspect = false;

            _worldTitleText = UiFactory.CreateText(banGo.transform, "WorldTitle", "", theme.headingFont, 42f, theme.cream);
            ((RectTransform)_worldTitleText.transform).sizeDelta = new Vector2(960f, 64f);

            // 10-tile grid (2 rows x 5 cols)
            var gridGo = new GameObject("TileGrid", typeof(RectTransform), typeof(GridLayoutGroup));
            gridGo.transform.SetParent(panel, false);
            var grt = (RectTransform)gridGo.transform;
            grt.anchoredPosition = new Vector2(0f, -95f);
            grt.sizeDelta = new Vector2(1460f, 440f);
            var grid = gridGo.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(268f, 200f);
            grid.spacing = new Vector2(26f, 24f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;
            grid.childAlignment = TextAnchor.MiddleCenter;
            _gridRoot = gridGo.transform;

            UiFactory.CreateButton(panel, "BackBtn", "MAIN MENU", theme, clickCue, false, new Vector2(280f, 70f), new Vector2(-560f, -395f), () =>
            {
                if (ServiceLocator.TryGet<SceneLoader>(out var loader)) loader.LoadScene("MainMenu");
            });

            _gauntletWorldBtn = UiFactory.CreateButton(panel, "GauntletBtn", "WORLD GAUNTLET", theme, clickCue, true, new Vector2(360f, 70f), new Vector2(520f, -395f), () =>
            {
                if (ServiceLocator.TryGet<GauntletRun>(out var g)) g.StartWorldRun(_selectedWorld);
            });
            _gauntletWorldBtn.SetInteractable(_progress != null && _progress.IsGauntletUnlocked);
        }

        private void SelectWorld(int worldIndex)
        {
            _selectedWorld = worldIndex;
            var world = _catalog != null ? _catalog.GetWorld(worldIndex) : null;
            if (world != null)
            {
                if (_bannerImage != null) _bannerImage.sprite = world.bannerSprite;
                if (_worldTitleText != null) _worldTitleText.text = $"{world.worldName.ToUpper()} — {world.subtitle}";
            }

            if (_gridRoot == null || world == null || world.levels == null) return;
            for (int i = _gridRoot.childCount - 1; i >= 0; i--) Destroy(_gridRoot.GetChild(i).gameObject);

            foreach (var lvl in world.levels)
            {
                if (lvl == null) continue;
                CreateLevelTile(lvl);
            }
        }

        private void CreateLevelTile(LevelDefinition lvl)
        {
            bool unlocked = _progress == null || _progress.IsLevelUnlocked(lvl.levelNumber);
            var entry = _progress != null ? _progress.GetEntry(lvl.id) : null;

            var tileGo = new GameObject($"Tile_{lvl.id}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline), typeof(TinButton));
            tileGo.transform.SetParent(_gridRoot, false);
            var img = tileGo.GetComponent<Image>();
            img.sprite = theme.levelTileSprite;
            img.type = Image.Type.Sliced;

            var numTxt = UiFactory.CreateText(tileGo.transform, "Num", $"{lvl.levelNumber:00}", theme.headingFont, 42f, theme.ink);
            ((RectTransform)numTxt.transform).anchoredPosition = new Vector2(0f, 54f);
            ((RectTransform)numTxt.transform).sizeDelta = new Vector2(220f, 52f);

            var nameTxt = UiFactory.CreateText(tileGo.transform, "Name", lvl.displayName, theme.bodyFont, 22f, theme.ink);
            ((RectTransform)nameTxt.transform).anchoredPosition = new Vector2(0f, 12f);
            ((RectTransform)nameTxt.transform).sizeDelta = new Vector2(236f, 34f);

            // 3 stars row
            int earned = entry != null ? entry.stars : 0;
            for (int s = 0; s < 3; s++)
            {
                var sgo = new GameObject($"Star_{s}", typeof(RectTransform), typeof(Image));
                sgo.transform.SetParent(tileGo.transform, false);
                var srt = (RectTransform)sgo.transform;
                srt.sizeDelta = new Vector2(36f, 36f);
                srt.anchoredPosition = new Vector2((s - 1) * 42f, -32f);
                var simg = sgo.GetComponent<Image>();
                simg.sprite = s < earned ? starFullSprite : starEmptySprite;
                simg.preserveAspect = true;
            }

            string bestStr = entry != null && entry.cleared ? UiFactory.FormatTime(entry.bestTime) : (unlocked ? "--:--.--" : $"CLEAR L{lvl.levelNumber - 1:00}");
            var timeTxt = UiFactory.CreateText(tileGo.transform, "Time", bestStr, theme.bodyFont, 20f, unlocked ? theme.teal : theme.hazardRed);
            ((RectTransform)timeTxt.transform).anchoredPosition = new Vector2(0f, -70f);
            ((RectTransform)timeTxt.transform).sizeDelta = new Vector2(236f, 30f);

            GameObject lockGo = null;
            if (!unlocked && lockSprite != null)
            {
                lockGo = new GameObject("Lock", typeof(RectTransform), typeof(Image));
                lockGo.transform.SetParent(tileGo.transform, false);
                ((RectTransform)lockGo.transform).sizeDelta = new Vector2(56f, 56f);
                lockGo.GetComponent<Image>().sprite = lockSprite;
                lockGo.GetComponent<Image>().preserveAspect = true;
            }

            var btn = tileGo.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() =>
            {
                if (ServiceLocator.TryGet<SceneLoader>(out var loader)) loader.LoadScene(lvl.sceneName);
            });

            var tin = tileGo.GetComponent<TinButton>();
            tin.Configure(theme, clickCue, img, tileGo.GetComponent<Outline>(), lockGo);
            tin.SetInteractable(unlocked);
        }
    }
}
