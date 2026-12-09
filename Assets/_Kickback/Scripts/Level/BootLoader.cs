using Kickback.Save;
using Portfolio.Core.Audio;
using Portfolio.Core.Save;
using Portfolio.Core.Scenes;
using Portfolio.Core.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Kickback.Level
{
    /// <summary>Runs once in Boot (scene 0), sets up persistent services & iris transition, then opens MainMenu (Title).</summary>
    public class BootLoader : MonoBehaviour
    {
        [SerializeField] private GameCatalog catalog;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private UiTheme uiTheme;
        [SerializeField] private Material irisMaterial;

        private static bool _booted;

        public void Configure(GameCatalog gameCatalog, InputActionAsset actions, UiTheme theme, Material irisMat = null)
        {
            catalog = gameCatalog;
            inputActions = actions;
            uiTheme = theme;
            irisMaterial = irisMat;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _booted = false;
            ServiceLocator.Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureEditorQuickPlayServices()
        {
            if (ServiceLocator.TryGet<ISaveService>(out _)) return;
            var save = new JsonSaveService();
            var settings = new SettingsService(save);
            var progress = new ProgressService(save);
            ServiceLocator.Register<ISaveService>(save);
            ServiceLocator.Register<ISettingsService>(settings);
            ServiceLocator.Register<ProgressService>(progress);
        }

        private void Awake()
        {
            if (_booted)
            {
                Destroy(gameObject);
                return;
            }
            _booted = true;
            DontDestroyOnLoad(gameObject);

            if (Camera.main == null)
            {
                var bootCam = new GameObject("BootCamera", typeof(Camera), typeof(AudioListener));
                var cam = bootCam.GetComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color32(0x1E, 0x24, 0x30, 0xFF);
            }

            var save = ServiceLocator.Get<ISaveService>() ?? new JsonSaveService();
            var settings = ServiceLocator.Get<ISettingsService>() ?? new SettingsService(save);
            var progress = ServiceLocator.Get<ProgressService>() ?? new ProgressService(save);

            var audioGo = new GameObject("AudioService");
            audioGo.transform.SetParent(transform, false);
            var audio = audioGo.AddComponent<AudioService>();
            audio.Initialize(settings);

            var gsm = gameObject.AddComponent<GameStateMachine>();
            gsm.SetInputActions(inputActions);

            var sceneLoader = gameObject.AddComponent<SceneLoader>();
            var iris = BuildIrisOverlay();
            sceneLoader.SetIrisView(iris);

            var gauntlet = gameObject.AddComponent<GauntletRun>();
            gauntlet.Initialize(catalog);

            ServiceLocator.Register<ISaveService>(save);
            ServiceLocator.Register<ISettingsService>(settings);
            ServiceLocator.Register<ProgressService>(progress);
            ServiceLocator.Register<IAudioService>(audio);
            ServiceLocator.Register(gsm);
            ServiceLocator.Register(sceneLoader);
            ServiceLocator.Register(gauntlet);
            if (catalog != null) ServiceLocator.Register(catalog);
            if (uiTheme != null) ServiceLocator.Register(uiTheme);

            if (!string.IsNullOrEmpty(settings.Current.inputRebindsJson) && inputActions != null)
            {
                inputActions.LoadBindingOverridesFromJson(settings.Current.inputRebindsJson);
            }
        }

        private void Start()
        {
            if (catalog != null && catalog.menuMusic != null && ServiceLocator.TryGet<IAudioService>(out var audio))
            {
                audio.PlayMusic(catalog.menuMusic, 0.2f);
            }
            if (ServiceLocator.TryGet<SceneLoader>(out var loader))
            {
                loader.LoadScene("MainMenu", skipClose: true);
            }
        }

        private IrisTransitionView BuildIrisOverlay()
        {
            var canvasGo = new GameObject("IrisTransitionCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 9999;

            var imgGo = new GameObject("IrisOverlay");
            imgGo.transform.SetParent(canvasGo.transform, false);
            var rect = imgGo.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var raw = imgGo.AddComponent<RawImage>();
            var iris = canvasGo.AddComponent<IrisTransitionView>();
            iris.SetOverlayImage(raw, irisMaterial);
            return iris;
        }
    }
}
