using System.Collections.Generic;
using System.IO;
using Kickback.Feedback;
using Kickback.Hazards;
using Kickback.Level;
using Kickback.Player;
using Kickback.UI;
using Portfolio.Core.Audio;
using Portfolio.Core.Events;
using Portfolio.Core.Juice;
using Portfolio.Core.Pooling;
using Portfolio.Core.UI;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace Kickback.Editor
{
    /// <summary>End-to-end automated project builder generating fonts, SOs, RuleTiles, Prefabs, GameplayRig, and all 33 scenes.</summary>
    [InitializeOnLoad]
    public static class KickbackProjectBuilder
    {
        static KickbackProjectBuilder()
        {
            if (!File.Exists("Assets/_Kickback/Scenes/Boot.unity") && !Application.isBatchMode)
            {
                EditorApplication.delayCall += () =>
                {
                    if (!File.Exists("Assets/_Kickback/Scenes/Boot.unity"))
                    {
                        BuildEntireGame();
                    }
                };
            }
        }

        [MenuItem("Kickback/Build Entire Game (Assets, Prefabs, 30 Levels)")]
        public static void BuildEntireGame()
        {
            KickbackAssetImporter.ApplyAllImportSettingsAndAtlases();

            var fonts = CreateFontAssets();
            var sfx = CreateSfxCues();
            var events = CreateEventChannels();
            var tuning = CreatePlayerTuning();
            var uiTheme = CreateUiTheme(fonts.heading, fonts.body);
            var ruleTiles = CreateRuleTiles();
            var prefabs = CreatePrefabs(tuning, uiTheme, fonts, sfx, events);
            var catalog = CreateWorldsAndLevels(sfx);

            BuildBootScene(catalog, uiTheme);
            BuildMainMenuScene(uiTheme, sfx.uiClick);
            BuildLevelSelectScene(uiTheme, sfx.uiClick);
            BuildAll30LevelScenes(catalog, prefabs.gameplayRig, ruleTiles, fonts.heading, sfx, events, prefabs);

            RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[KickbackProjectBuilder] Built entire Kickback game (93 art assets, 21 audio clips, 7 atlases, RuleTiles, GameplayRig, 33 scenes) successfully!");
        }

        private static (TMP_FontAsset heading, TMP_FontAsset body) CreateFontAssets()
        {
            var russo = CreateTmpFont("Assets/_Kickback/Art/Fonts/RussoOne-Regular.ttf", "Assets/_Kickback/Art/Fonts/RussoOne_SDF.asset");
            var nunito = CreateTmpFont("Assets/_Kickback/Art/Fonts/Nunito-Variable.ttf", "Assets/_Kickback/Art/Fonts/Nunito_SDF.asset");
            return (russo, nunito);
        }

        private static TMP_FontAsset CreateTmpFont(string ttfPath, string assetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null) return existing;

            var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null) return null;

            var tmpFont = TMP_FontAsset.CreateFontAsset(font);
            AssetDatabase.CreateAsset(tmpFont, assetPath);
            if (tmpFont.material != null) AssetDatabase.AddObjectToAsset(tmpFont.material, tmpFont);
            if (tmpFont.atlasTexture != null) AssetDatabase.AddObjectToAsset(tmpFont.atlasTexture, tmpFont);
            EditorUtility.SetDirty(tmpFont);
            return tmpFont;
        }

        private class SfxBundle
        {
            public SfxCue fire, emptyClick, landSoft, landHard, reload, orb, crateHit, glass, deflect, wreck, checkpoint, complete, star1, star2, star3, uiClick;
        }

        private static SfxBundle CreateSfxCues()
        {
            return new SfxBundle
            {
                fire = MakeSfx("Sfx_Fire", "sfx_fire", 0.9f, 0.95f, 1.05f),
                emptyClick = MakeSfx("Sfx_EmptyClick", "sfx_empty_click", 0.8f, 0.98f, 1.02f),
                landSoft = MakeSfx("Sfx_LandSoft", "sfx_land_soft", 0.65f, 0.95f, 1.05f),
                landHard = MakeSfx("Sfx_LandHard", "sfx_land_hard", 0.9f, 0.95f, 1.05f),
                reload = MakeSfx("Sfx_Reload", "sfx_reload", 0.75f, 0.98f, 1.02f),
                orb = MakeSfx("Sfx_Orb", "sfx_orb", 0.85f, 0.97f, 1.03f),
                crateHit = MakeSfx("Sfx_CrateHit", "sfx_crate_hit", 0.85f, 0.94f, 1.06f),
                glass = MakeSfx("Sfx_Glass", "sfx_glass", 0.85f, 0.95f, 1.05f),
                deflect = MakeSfx("Sfx_Deflect", "sfx_deflect", 0.9f, 0.97f, 1.03f),
                wreck = MakeSfx("Sfx_Wreck", "sfx_wreck", 0.9f, 0.96f, 1.04f),
                checkpoint = MakeSfx("Sfx_Checkpoint", "sfx_checkpoint", 0.85f, 1.0f, 1.0f),
                complete = MakeSfx("Sfx_Complete", "sfx_complete", 0.9f, 1.0f, 1.0f),
                star1 = MakeSfx("Sfx_Star1", "sfx_star_1", 0.85f, 1.0f, 1.0f),
                star2 = MakeSfx("Sfx_Star2", "sfx_star_2", 0.85f, 1.0f, 1.0f),
                star3 = MakeSfx("Sfx_Star3", "sfx_star_3", 0.85f, 1.0f, 1.0f),
                uiClick = MakeSfx("Sfx_UiClick", "sfx_ui_click", 0.7f, 0.98f, 1.02f),
            };
        }

        private static SfxCue MakeSfx(string assetName, string wavName, float vol, float pMin, float pMax)
        {
            string path = $"Assets/_Kickback/Data/Audio/{assetName}.asset";
            var cue = LoadOrCreateSO<SfxCue>(path);
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Kickback/Audio/SFX/{wavName}.wav");
            cue.clips = clip != null ? new[] { clip } : new AudioClip[0];
            cue.volume = vol;
            cue.pitchMin = pMin;
            cue.pitchMax = pMax;
            cue.cooldown = 0.03f;
            EditorUtility.SetDirty(cue);
            return cue;
        }

        private class EventBundle
        {
            public IntEventChannel ammoChanged, deathCount;
            public VoidEventChannel reloaded, playerDied, targetActivated, sessionRestarted;
            public LevelResultEventChannel levelCompleted;
        }

        private static EventBundle CreateEventChannels()
        {
            return new EventBundle
            {
                ammoChanged = LoadOrCreateSO<IntEventChannel>("Assets/_Kickback/Data/Events/Ev_AmmoChanged.asset"),
                deathCount = LoadOrCreateSO<IntEventChannel>("Assets/_Kickback/Data/Events/Ev_DeathCount.asset"),
                reloaded = LoadOrCreateSO<VoidEventChannel>("Assets/_Kickback/Data/Events/Ev_Reloaded.asset"),
                playerDied = LoadOrCreateSO<VoidEventChannel>("Assets/_Kickback/Data/Events/Ev_PlayerDied.asset"),
                targetActivated = LoadOrCreateSO<VoidEventChannel>("Assets/_Kickback/Data/Events/Ev_TargetActivated.asset"),
                sessionRestarted = LoadOrCreateSO<VoidEventChannel>("Assets/_Kickback/Data/Events/Ev_SessionRestarted.asset"),
                levelCompleted = LoadOrCreateSO<LevelResultEventChannel>("Assets/_Kickback/Data/Events/Ev_LevelCompleted.asset")
            };
        }

        private static PlayerTuning CreatePlayerTuning()
        {
            var tuning = LoadOrCreateSO<PlayerTuning>("Assets/_Kickback/Data/Tuning/PlayerTuning.asset");
            EditorUtility.SetDirty(tuning);
            return tuning;
        }

        private static UiTheme CreateUiTheme(TMP_FontAsset heading, TMP_FontAsset body)
        {
            var theme = LoadOrCreateSO<UiTheme>("Assets/_Kickback/Data/Tuning/UiTheme.asset");
            theme.headingFont = heading;
            theme.bodyFont = body;
            theme.panelSprite = LoadSprite("Assets/_Kickback/Art/Sprites/UI/ui_panel.png");
            theme.primaryButtonSprite = LoadSprite("Assets/_Kickback/Art/Sprites/UI/ui_button_primary.png");
            theme.secondaryButtonSprite = LoadSprite("Assets/_Kickback/Art/Sprites/UI/ui_button_secondary.png");
            theme.levelTileSprite = LoadSprite("Assets/_Kickback/Art/Sprites/UI/ui_level_tile.png");
            theme.stampFrameSprite = LoadSprite("Assets/_Kickback/Art/Sprites/UI/ui_stamp_frame.png");
            theme.lockIcon = LoadSprite("Assets/_Kickback/Art/Sprites/UI/ui_icon_lock.png");
            EditorUtility.SetDirty(theme);
            return theme;
        }

        private static RuleTile[] CreateRuleTiles()
        {
            return new[]
            {
                BuildRuleTile("Assets/_Kickback/Data/Worlds/RuleTile_W1.asset", "Assets/_Kickback/Art/Sprites/W1/tiles_w1_ground.png"),
                BuildRuleTile("Assets/_Kickback/Data/Worlds/RuleTile_W2.asset", "Assets/_Kickback/Art/Sprites/W2/tiles_w2_ground.png"),
                BuildRuleTile("Assets/_Kickback/Data/Worlds/RuleTile_W3.asset", "Assets/_Kickback/Art/Sprites/W3/tiles_w3_ground.png")
            };
        }

        private static RuleTile BuildRuleTile(string assetPath, string texPath)
        {
            var sprites = LoadSubSprites(texPath);
            var tile = LoadOrCreateSO<RuleTile>(assetPath);
            if (sprites.Length >= 9)
            {
                // Grid 3x3: [0]=TL, [1]=T, [2]=TR, [3]=L, [4]=Center, [5]=R, [6]=BL, [7]=B, [8]=BR
                Sprite GetRC(int r, int c) => System.Array.Find(sprites, s => s.name.EndsWith($"_{r}_{c}")) ?? sprites[4];
                tile.m_DefaultSprite = GetRC(1, 1);
                tile.m_DefaultColliderType = Tile.ColliderType.Grid;
                tile.m_TilingRules = new List<RuleTile.TilingRule>
                {
                    MakeRule(GetRC(0, 0), top: 2, left: 2, bottom: 1, right: 1),
                    MakeRule(GetRC(0, 2), top: 2, right: 2, bottom: 1, left: 1),
                    MakeRule(GetRC(2, 0), bottom: 2, left: 2, top: 1, right: 1),
                    MakeRule(GetRC(2, 2), bottom: 2, right: 2, top: 1, left: 1),
                    MakeRule(GetRC(0, 1), top: 2),
                    MakeRule(GetRC(2, 1), bottom: 2),
                    MakeRule(GetRC(1, 0), left: 2),
                    MakeRule(GetRC(1, 2), right: 2),
                    MakeRule(GetRC(1, 1))
                };
            }
            EditorUtility.SetDirty(tile);
            return tile;
        }

        private static RuleTile.TilingRule MakeRule(Sprite spr, int top = 0, int bottom = 0, int left = 0, int right = 0)
        {
            var r = new RuleTile.TilingRule
            {
                m_Sprites = new[] { spr },
                m_ColliderType = Tile.ColliderType.Grid,
                m_NeighborPositions = new List<Vector3Int>
                {
                    new Vector3Int(0, 1, 0),
                    new Vector3Int(0, -1, 0),
                    new Vector3Int(-1, 0, 0),
                    new Vector3Int(1, 0, 0)
                },
                m_Neighbors = new List<int> { top, bottom, left, right }
            };
            return r;
        }

        private class PrefabBundle
        {
            public GameObject gameplayRig;
            public PooledEffect dust, spark, steam, wind, muzzle, smoke;
            public Bolt bolt;
        }

        private static PrefabBundle CreatePrefabs(PlayerTuning tuning, UiTheme theme, (TMP_FontAsset heading, TMP_FontAsset body) fonts, SfxBundle sfx, EventBundle ev)
        {
            var muzzle = MakeVfxPrefab("Vfx_MuzzleBlast", "Assets/_Kickback/Art/Sprites/VFX/vfx_muzzle_blast_02.png", 0.16f);
            var smoke = MakeVfxPrefab("Vfx_Smoke", "Assets/_Kickback/Art/Sprites/VFX/vfx_smoke.png", 0.35f);
            var dust = MakeVfxPrefab("Vfx_Dust", "Assets/_Kickback/Art/Sprites/VFX/vfx_dust_02.png", 0.25f);
            var spark = MakeVfxPrefab("Vfx_Spark", "Assets/_Kickback/Art/Sprites/VFX/vfx_spark.png", 0.30f);
            var steam = MakeVfxPrefab("Vfx_Steam", "Assets/_Kickback/Art/Sprites/VFX/vfx_steam.png", 0.45f);
            var wind = MakeVfxPrefab("Vfx_WindStreak", "Assets/_Kickback/Art/Sprites/VFX/vfx_wind_streak.png", 0.40f);
            var bolt = MakeBoltPrefab();

            var rig = BuildGameplayRigPrefab(tuning, theme, sfx, ev, muzzle, smoke, dust, spark);
            return new PrefabBundle
            {
                gameplayRig = rig,
                dust = dust,
                spark = spark,
                steam = steam,
                wind = wind,
                muzzle = muzzle,
                smoke = smoke,
                bolt = bolt
            };
        }

        private static PooledEffect MakeVfxPrefab(string name, string spritePath, float lifetime)
        {
            var go = new GameObject(name, typeof(SpriteRenderer), typeof(PooledEffect));
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = LoadSprite(spritePath);
            sr.sortingLayerName = "VFX";
            string p = $"Assets/_Kickback/Prefabs/VFX/{name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, p);
            Object.DestroyImmediate(go);
            return prefab.GetComponent<PooledEffect>();
        }

        private static Bolt MakeBoltPrefab()
        {
            var go = new GameObject("Hazard_Bolt", typeof(SpriteRenderer), typeof(CircleCollider2D), typeof(Bolt));
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = LoadSprite("Assets/_Kickback/Art/Sprites/W3/spr_bolt_enemy.png");
            sr.sortingLayerName = "VFX";
            var col = go.GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.22f;
            int projLayer = LayerMask.NameToLayer("Projectile");
            if (projLayer >= 0) go.layer = projLayer;
            string p = "Assets/_Kickback/Prefabs/Hazards/Hazard_Bolt.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, p);
            Object.DestroyImmediate(go);
            return prefab.GetComponent<Bolt>();
        }

        private static GameObject BuildGameplayRigPrefab(
            PlayerTuning tuning, UiTheme theme, SfxBundle sfx, EventBundle ev,
            PooledEffect muzzle, PooledEffect smoke, PooledEffect dust, PooledEffect spark)
        {
            var rigRoot = new GameObject("GameplayRig");
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/_Kickback/Settings/Input/KickbackControls.inputactions");

            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer < 0) playerLayer = 0;
            int groundLayer = LayerMask.NameToLayer("Ground");
            int platformLayer = LayerMask.NameToLayer("Platform");
            int blastLayer = LayerMask.NameToLayer("Blastable");
            int projLayer = LayerMask.NameToLayer("Projectile");

            LayerMask groundMask = (1 << (groundLayer >= 0 ? groundLayer : 0)) | (1 << (platformLayer >= 0 ? platformLayer : 0));
            LayerMask blastMask = (1 << (blastLayer >= 0 ? blastLayer : 0)) | (1 << (projLayer >= 0 ? projLayer : 0));

            // 1. Player (Pip)
            var pip = new GameObject("Pip");
            pip.transform.SetParent(rigRoot.transform, false);
            pip.tag = "Player";
            pip.layer = playerLayer;

            var rb = pip.AddComponent<Rigidbody2D>();
            rb.gravityScale = tuning.playerGravityScale;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.freezeRotation = true;

            var cap = pip.AddComponent<CapsuleCollider2D>();
            cap.size = tuning.colliderSize;

            var visual = new GameObject("VisualRoot", typeof(SquashStretch));
            visual.transform.SetParent(pip.transform, false);
            var squash = visual.GetComponent<SquashStretch>();

            var bodyGo = new GameObject("Body", typeof(SpriteRenderer));
            bodyGo.transform.SetParent(visual.transform, false);
            bodyGo.transform.localPosition = new Vector3(0f, -0.45f, 0f);
            var bodySr = bodyGo.GetComponent<SpriteRenderer>();
            bodySr.sprite = LoadSprite("Assets/_Kickback/Art/Sprites/Pip/spr_pip_idle_01.png");
            bodySr.sortingLayerName = "Player";

            var pivotGo = new GameObject("CannonPivot");
            pivotGo.transform.SetParent(visual.transform, false);
            pivotGo.transform.localPosition = new Vector3(0f, -0.05f, 0f);

            var cannonGo = new GameObject("Cannon", typeof(SpriteRenderer));
            cannonGo.transform.SetParent(pivotGo.transform, false);
            cannonGo.transform.localPosition = new Vector3(0.18f, 0f, 0f);
            cannonGo.transform.localScale = Vector3.one * 0.65f;
            var cannonSr = cannonGo.GetComponent<SpriteRenderer>();
            var normalCannon = LoadSprite("Assets/_Kickback/Art/Sprites/Pip/spr_cannon.png");
            var goldCannon = LoadSprite("Assets/_Kickback/Art/Sprites/Pip/spr_cannon_gold.png");
            cannonSr.sprite = normalCannon;
            cannonSr.sortingLayerName = "Player";
            cannonSr.sortingOrder = 2;

            var muzzleGo = new GameObject("MuzzlePoint").transform;
            muzzleGo.SetParent(cannonGo.transform, false);
            muzzleGo.localPosition = new Vector3(0.95f, 0.08f, 0f);

            var inputReader = pip.AddComponent<PlayerInputReader>();
            inputReader.SetInputActions(actions);

            var aim = pip.AddComponent<AimController>();
            aim.Configure(inputReader, pivotGo.transform, muzzleGo, bodySr, cannonSr, normalCannon, goldCannon);

            var sensor = pip.AddComponent<GroundSensor>();
            sensor.Configure(tuning, groundMask);

            var ammo = pip.AddComponent<PlayerAmmo>();
            ammo.Configure(tuning, ev.ammoChanged, ev.reloaded);

            var blast = pip.AddComponent<BlastEmitter>();
            blast.Configure(tuning, blastMask);

            var motor = pip.AddComponent<RecoilMotor>();
            motor.Configure(tuning, inputReader, aim, sensor, ammo, blast, groundMask);

            var health = pip.AddComponent<PlayerHealth>();
            health.Configure(tuning, motor, ev.playerDied, visual);

            var animator = pip.AddComponent<PipAnimator>();
            animator.Configure(
                bodySr, motor, sensor, inputReader,
                new[] { LoadSprite("Assets/_Kickback/Art/Sprites/Pip/spr_pip_idle_01.png"), LoadSprite("Assets/_Kickback/Art/Sprites/Pip/spr_pip_idle_02.png") },
                new[]
                {
                    LoadSprite("Assets/_Kickback/Art/Sprites/Pip/spr_pip_walk_01.png"),
                    LoadSprite("Assets/_Kickback/Art/Sprites/Pip/spr_pip_walk_02.png"),
                    LoadSprite("Assets/_Kickback/Art/Sprites/Pip/spr_pip_walk_03.png"),
                    LoadSprite("Assets/_Kickback/Art/Sprites/Pip/spr_pip_walk_04.png")
                },
                LoadSprite("Assets/_Kickback/Art/Sprites/Pip/spr_pip_rise.png"),
                LoadSprite("Assets/_Kickback/Art/Sprites/Pip/spr_pip_fall.png"),
                LoadSprite("Assets/_Kickback/Art/Sprites/Pip/spr_pip_land.png"),
                LoadSprite("Assets/_Kickback/Art/Sprites/Pip/spr_pip_celebrate.png")
            );

            var impulse = pip.AddComponent<CinemachineImpulseSource>();
            var feedback = pip.AddComponent<PlayerFeedback>();
            feedback.Configure(
                motor, aim, sensor, ammo, health, squash, bodySr, cannonSr, impulse,
                sfx.fire, sfx.emptyClick, sfx.landSoft, sfx.landHard, sfx.reload, sfx.wreck,
                muzzle, smoke, dust, spark,
                LoadSubSprites("Assets/_Kickback/Art/Sprites/Pip/spr_pip_wreck_parts.png")
            );

            var trajGo = new GameObject("TrajectoryPreview", typeof(LineRenderer), typeof(TrajectoryPreview));
            trajGo.transform.SetParent(pip.transform, false);
            var lr = trajGo.GetComponent<LineRenderer>();
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.startColor = theme.cyanSafe();
            lr.endColor = theme.cream;
            trajGo.GetComponent<TrajectoryPreview>().Configure(tuning, aim, motor, ammo);

            // 2. Main Camera + Cinemachine 3
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(CinemachineBrain), typeof(CameraPixelSnap));
            camGo.transform.SetParent(rigRoot.transform, false);
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 2f, -10f);
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7f;
            cam.backgroundColor = theme.ink;

            var vcamGo = new GameObject("CM_PlayerCam", typeof(CinemachineCamera), typeof(CinemachinePositionComposer), typeof(CinemachineImpulseListener));
            vcamGo.transform.SetParent(rigRoot.transform, false);
            vcamGo.transform.position = new Vector3(0f, 2f, -10f);
            var vcam = vcamGo.GetComponent<CinemachineCamera>();
            vcam.Target.TrackingTarget = pip.transform;
            var lens = vcam.Lens;
            lens.OrthographicSize = 7f;
            vcam.Lens = lens;

            var comp = vcamGo.GetComponent<CinemachinePositionComposer>();
            var composition = comp.Composition;
            composition.DeadZone.Enabled = true;
            composition.DeadZone.Size = new Vector2(0.5f, 0.3f);
            comp.Composition = composition;
            var lookahead = comp.Lookahead;
            lookahead.Enabled = true;
            lookahead.Time = 0.4f;
            lookahead.Smoothing = 4f;
            comp.Lookahead = lookahead;

            // 3. HUD & Pause/Complete Canvas
            var canvasGo = new GameObject("GameplayUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(rigRoot.transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var shellsRoot = new GameObject("ShellsRoot", typeof(RectTransform)).GetComponent<RectTransform>();
            shellsRoot.SetParent(canvasGo.transform, false);
            shellsRoot.anchorMin = new Vector2(0f, 1f);
            shellsRoot.anchorMax = new Vector2(0f, 1f);
            shellsRoot.anchoredPosition = new Vector2(84f, -64f);

            var deathsTxt = UiFactory.CreateText(canvasGo.transform, "DeathsText", "WRECKS: 0", theme.headingFont, 34f, theme.cream);
            var drt = (RectTransform)deathsTxt.transform;
            drt.anchorMin = new Vector2(0.5f, 1f);
            drt.anchorMax = new Vector2(0.5f, 1f);
            drt.anchoredPosition = new Vector2(0f, -54f);
            drt.sizeDelta = new Vector2(360f, 52f);

            var timerTxt = UiFactory.CreateText(canvasGo.transform, "TimerText", "00:00.00", theme.headingFont, 40f, theme.cream, TextAlignmentOptions.Right);
            var trt = (RectTransform)timerTxt.transform;
            trt.anchorMin = new Vector2(1f, 1f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.anchoredPosition = new Vector2(-170f, -54f);
            trt.sizeDelta = new Vector2(280f, 54f);

            var livesTxt = UiFactory.CreateText(canvasGo.transform, "GauntletLives", "LIVES: 5", theme.headingFont, 34f, theme.hazardRed, TextAlignmentOptions.Left);
            var lrt = (RectTransform)livesTxt.transform;
            lrt.anchorMin = new Vector2(0f, 1f);
            lrt.anchorMax = new Vector2(0f, 1f);
            lrt.anchoredPosition = new Vector2(170f, -120f);
            lrt.sizeDelta = new Vector2(260f, 44f);
            livesTxt.gameObject.SetActive(false);

            var bannerRt = UiFactory.CreatePanel(canvasGo.transform, "LevelBanner", theme, new Vector2(640f, 88f), new Vector2(0f, 140f));
            bannerRt.anchorMin = new Vector2(0.5f, 1f);
            bannerRt.anchorMax = new Vector2(0.5f, 1f);
            var bannerTxt = UiFactory.CreateText(bannerRt, "BannerLabel", "01 · First Kick", theme.headingFont, 36f, theme.ink);
            ((RectTransform)bannerTxt.transform).sizeDelta = new Vector2(580f, 64f);

            var hud = canvasGo.AddComponent<HudPresenter>();
            hud.Configure(
                theme,
                LoadSprite("Assets/_Kickback/Art/Sprites/UI/ui_icon_shell_full.png"),
                LoadSprite("Assets/_Kickback/Art/Sprites/UI/ui_icon_shell_empty.png"),
                ev.ammoChanged, ev.deathCount, ev.reloaded,
                shellsRoot, deathsTxt, timerTxt, livesTxt, bannerRt, bannerTxt
            );

            var overlays = canvasGo.AddComponent<PauseAndOverlaysController>();
            overlays.Configure(
                theme, actions, ev.levelCompleted,
                LoadSprite("Assets/_Kickback/Art/Sprites/UI/ui_icon_star_full.png"),
                LoadSprite("Assets/_Kickback/Art/Sprites/UI/ui_icon_star_empty.png"),
                LoadSprite("Assets/_Kickback/Art/Sprites/UI/ui_icon_assist.png"),
                theme.stampFrameSprite,
                sfx.uiClick,
                new[] { sfx.star1, sfx.star2, sfx.star3 }
            );

            // EventSystem for pause/complete UI
            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            esGo.transform.SetParent(rigRoot.transform, false);

            // LevelSession
            var sessionGo = new GameObject("LevelSession", typeof(LevelSession));
            sessionGo.transform.SetParent(rigRoot.transform, false);
            sessionGo.GetComponent<LevelSession>().Configure(null, health, motor, inputReader, ev.levelCompleted, ev.deathCount, ev.sessionRestarted);

            string rigPath = "Assets/_Kickback/Prefabs/Player/GameplayRig.prefab";
            var saved = PrefabUtility.SaveAsPrefabAsset(rigRoot, rigPath);
            Object.DestroyImmediate(rigRoot);
            return saved;
        }

        private static GameCatalog CreateWorldsAndLevels(SfxBundle sfx)
        {
            var mus1 = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Kickback/Audio/Music/mus_world1.wav");
            var mus2 = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Kickback/Audio/Music/mus_world2.wav");
            var mus3 = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Kickback/Audio/Music/mus_world3.wav");
            var musFin = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Kickback/Audio/Music/mus_finale.wav");
            var musMenu = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Kickback/Audio/Music/mus_menu.wav");

            var specs = new (string name, string idea, float gold)[]
            {
                ("First Kick", "Fire down to hop onto a ledge", 10f),
                ("Double Tap", "Two shots to climb a tall wall", 10f),
                ("Over the Gap", "Sideways recoil to cross a pit", 12f),
                ("Land to Reload", "Stepping stones; must land between jumps", 15f),
                ("Spike Alley", "Spikes on floor and ceiling", 15f),
                ("Crate Shove", "Blast crates into a staircase", 20f),
                ("Glass Ceiling", "Shoot through glass to open the way", 20f),
                ("The Chimney", "Vertical shaft, bounce between walls", 20f),
                ("Long Haul", "Mixed route across a wide yard", 30f),
                ("Junk Tower", "Finale climb, 2 checkpoints", 60f),

                ("Hot Belts", "Conveyors", 15f),
                ("Spare Shell", "Ammo orbs", 15f),
                ("Orb Chain", "Cross a room touching only orbs", 20f),
                ("Updraft", "Steam vents", 20f),
                ("Piston Ride", "Moving platforms", 25f),
                ("Crusher Row", "Timed crushers", 25f),
                ("Against the Belt", "Reverse conveyors and orbs", 30f),
                ("Rising Heat", "First lava chase", 30f),
                ("Pressure Run", "Vents, orbs and crushers", 40f),
                ("Furnace Core", "Finale lava chase, 2 checkpoints", 60f),

                ("Crosswind", "Wind zones", 20f),
                ("Springboard", "Bounce pads", 20f),
                ("Oil Slick", "Ground that does not reload", 25f),
                ("Sentry", "Turrets; reflect bolts to survive", 25f),
                ("Return to Sender", "Reflected bolts open gates", 30f),
                ("Shutters", "Timed gates", 30f),
                ("Storm Lanes", "Wind and bounce pads together", 35f),
                ("No Ground", "Orbs only, no reload surfaces", 35f),
                ("Gauntlet Run", "Every World 3 idea", 45f),
                ("Lightning Rod", "Finale climb up the storm tower, 3 checkpoints", 90f)
            };

            var allLevels = new LevelDefinition[30];
            for (int i = 0; i < 30; i++)
            {
                int num = i + 1;
                int wIdx = i / 10 + 1;
                bool isFin = (num == 10 || num == 20 || num == 30);
                string id = $"L{num:00}";
                var def = LoadOrCreateSO<LevelDefinition>($"Assets/_Kickback/Data/Levels/{id}_LevelDefinition.asset");
                def.id = id;
                def.levelNumber = num;
                def.displayName = specs[i].name;
                def.worldIndex = wIdx;
                def.sceneName = id;
                def.goldTime = specs[i].gold;
                def.developerTime = Mathf.Round((specs[i].gold / 1.10f) * 10f) / 10f;
                def.silverTime = Mathf.Ceil((specs[i].gold * 1.6f) * 2f) * 0.5f;
                def.isFinale = isFin;
                def.newIdeaNote = specs[i].idea;
                def.musicTrack = isFin ? musFin : (wIdx == 1 ? mus1 : (wIdx == 2 ? mus2 : mus3));
                EditorUtility.SetDirty(def);
                allLevels[i] = def;
            }

            var worlds = new WorldDefinition[3];
            string[] wNames = { "Scrapyard", "Foundry", "Skyworks" };
            string[] wSubs = { "Teaches the verb", "Moving parts", "Storm and sentries" };
            string[] wUnlocks = { "Unlocked from start", "Clear Level 10", "Clear Level 20" };

            for (int w = 0; w < 3; w++)
            {
                var wd = LoadOrCreateSO<WorldDefinition>($"Assets/_Kickback/Data/Worlds/World{w + 1}.asset");
                wd.worldIndex = w + 1;
                wd.worldName = wNames[w];
                wd.subtitle = wSubs[w];
                wd.unlockRuleText = wUnlocks[w];
                wd.bannerSprite = LoadSprite($"Assets/_Kickback/Art/Sprites/UI/ui_world_banner_w{w + 1}.png");
                wd.levels = new LevelDefinition[10];
                System.Array.Copy(allLevels, w * 10, wd.levels, 0, 10);
                EditorUtility.SetDirty(wd);
                worlds[w] = wd;
            }

            var catalog = LoadOrCreateSO<GameCatalog>("Assets/_Kickback/Data/Tuning/GameCatalog.asset");
            catalog.worlds = worlds;
            catalog.allLevels = allLevels;
            catalog.menuMusic = musMenu;
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static void BuildBootScene(GameCatalog catalog, UiTheme theme)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("BootLoader", typeof(BootLoader));
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/_Kickback/Settings/Input/KickbackControls.inputactions");
            var irisShader = Shader.Find("UI/KickbackIrisWipe");
            Material irisMat = null;
            if (irisShader != null)
            {
                string matPath = "Assets/_Kickback/Settings/URP/KickbackIrisWipe.mat";
                irisMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (irisMat == null)
                {
                    irisMat = new Material(irisShader);
                    AssetDatabase.CreateAsset(irisMat, matPath);
                }
            }
            go.GetComponent<BootLoader>().Configure(catalog, actions, theme, irisMat);
            EditorSceneManager.SaveScene(scene, "Assets/_Kickback/Scenes/Boot.unity");
        }

        private static void BuildMainMenuScene(UiTheme theme, SfxCue clickCue)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/_Kickback/Settings/Input/KickbackControls.inputactions");
            var canvas = CreateUiCanvas();
            var ctrl = canvas.gameObject.AddComponent<MainMenuController>();
            ctrl.Configure(
                theme, actions, clickCue,
                LoadSprite("Assets/_Kickback/Art/Sprites/UI/ui_title_bg.png"),
                LoadSprite("Assets/_Kickback/Art/Sprites/UI/ui_emblem.png"),
                LoadSprite("Assets/_Kickback/Art/Sprites/Pip/spr_pip_idle_01.png"),
                LoadSprite("Assets/_Kickback/Art/Sprites/W1/spr_crate.png"),
                LoadSprite("Assets/_Kickback/Art/Sprites/VFX/vfx_smoke.png")
            );
            EditorSceneManager.SaveScene(scene, "Assets/_Kickback/Scenes/MainMenu.unity");
        }

        private static void BuildLevelSelectScene(UiTheme theme, SfxCue clickCue)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var canvas = CreateUiCanvas();
            var ctrl = canvas.gameObject.AddComponent<LevelSelectController>();
            ctrl.Configure(
                theme, clickCue,
                LoadSprite("Assets/_Kickback/Art/Sprites/UI/ui_icon_star_full.png"),
                LoadSprite("Assets/_Kickback/Art/Sprites/UI/ui_icon_star_empty.png"),
                theme.lockIcon
            );
            EditorSceneManager.SaveScene(scene, "Assets/_Kickback/Scenes/LevelSelect.unity");
        }

        private static Canvas CreateUiCanvas()
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        private static void BuildAll30LevelScenes(
            GameCatalog catalog, GameObject gameplayRigPrefab, RuleTile[] ruleTiles,
            TMP_FontAsset headingFont, SfxBundle sfx, EventBundle ev, PrefabBundle prefabs)
        {
            var ctx = new KickbackLevelLayoutBuilder.BuildContext
            {
                GroundTiles = ruleTiles,
                FarBgs = new[]
                {
                    LoadSprite("Assets/_Kickback/Art/Backgrounds/bg_w1_far.png"),
                    LoadSprite("Assets/_Kickback/Art/Backgrounds/bg_w2_far.png"),
                    LoadSprite("Assets/_Kickback/Art/Backgrounds/bg_w3_far.png")
                },
                MidBgs = new[]
                {
                    LoadSprite("Assets/_Kickback/Art/Backgrounds/bg_w1_mid.png"),
                    LoadSprite("Assets/_Kickback/Art/Backgrounds/bg_w2_mid.png"),
                    LoadSprite("Assets/_Kickback/Art/Backgrounds/bg_w3_mid.png")
                },
                OneWayPlatforms = new[] { LoadSprite("Assets/_Kickback/Art/Sprites/W1/tile_w1_platform.png") },
                SpikesSprite = LoadSprite("Assets/_Kickback/Art/Sprites/Shared/spr_spikes.png"),
                CrateSprite = LoadSprite("Assets/_Kickback/Art/Sprites/W1/spr_crate.png"),
                GlassSprite = LoadSprite("Assets/_Kickback/Art/Sprites/W1/spr_glass_pane.png"),
                ConveyorFrames = new[]
                {
                    LoadSprite("Assets/_Kickback/Art/Sprites/W2/spr_conveyor_01.png"),
                    LoadSprite("Assets/_Kickback/Art/Sprites/W2/spr_conveyor_02.png"),
                    LoadSprite("Assets/_Kickback/Art/Sprites/W2/spr_conveyor_03.png"),
                    LoadSprite("Assets/_Kickback/Art/Sprites/W2/spr_conveyor_04.png")
                },
                VentSprite = LoadSprite("Assets/_Kickback/Art/Sprites/W2/spr_vent.png"),
                MovingPlatformSprite = LoadSprite("Assets/_Kickback/Art/Sprites/W2/spr_moving_platform.png"),
                CrusherHeadSprite = LoadSprite("Assets/_Kickback/Art/Sprites/W2/spr_crusher_head.png"),
                CrusherShaftSprite = LoadSprite("Assets/_Kickback/Art/Sprites/W2/spr_crusher_shaft.png"),
                LavaTopSprite = LoadSprite("Assets/_Kickback/Art/Sprites/W2/spr_lava_top.png"),
                LavaFillSprite = LoadSprite("Assets/_Kickback/Art/Sprites/W2/spr_lava_fill.png"),
                BounceIdleSprite = LoadSprite("Assets/_Kickback/Art/Sprites/W3/spr_bounce_pad_idle.png"),
                BounceSquashedSprite = LoadSprite("Assets/_Kickback/Art/Sprites/W3/spr_bounce_pad_squashed.png"),
                OilSprite = LoadSprite("Assets/_Kickback/Art/Sprites/W3/tile_w3_oil.png"),
                TurretBaseSprite = LoadSprite("Assets/_Kickback/Art/Sprites/W3/spr_turret_base.png"),
                TurretHeadSprite = LoadSprite("Assets/_Kickback/Art/Sprites/W3/spr_turret_head.png"),
                BoltEnemySprite = LoadSprite("Assets/_Kickback/Art/Sprites/W3/spr_bolt_enemy.png"),
                BoltReflectedSprite = LoadSprite("Assets/_Kickback/Art/Sprites/W3/spr_bolt_reflected.png"),
                BoltTargetOffSprite = LoadSprite("Assets/_Kickback/Art/Sprites/W3/spr_bolt_target_off.png"),
                BoltTargetOnSprite = LoadSprite("Assets/_Kickback/Art/Sprites/W3/spr_bolt_target_on.png"),
                ShutterGateSprite = LoadSprite("Assets/_Kickback/Art/Sprites/W3/spr_shutter_gate.png"),
                AmmoOrbSprite = LoadSprite("Assets/_Kickback/Art/Sprites/Shared/spr_ammo_orb.png"),
                CheckpointDownSprite = LoadSprite("Assets/_Kickback/Art/Sprites/Shared/spr_checkpoint_down.png"),
                CheckpointUpSprite = LoadSprite("Assets/_Kickback/Art/Sprites/Shared/spr_checkpoint_up.png"),
                ExitClosedSprite = LoadSprite("Assets/_Kickback/Art/Sprites/Shared/spr_exit_hatch_closed.png"),
                ExitOpenSprite = LoadSprite("Assets/_Kickback/Art/Sprites/Shared/spr_exit_hatch_open.png"),
                ConfettiNutSprite = LoadSprite("Assets/_Kickback/Art/Sprites/VFX/vfx_confetti_nut.png"),
                ConfettiBoltSprite = LoadSprite("Assets/_Kickback/Art/Sprites/VFX/vfx_confetti_bolt.png"),
                GlassShardSprite = LoadSprite("Assets/_Kickback/Art/Sprites/VFX/vfx_glass_shard.png"),
                SignBoardSprite = LoadSprite("Assets/_Kickback/Art/Sprites/Shared/spr_sign_board.png"),
                MousePromptSprite = LoadSprite("Assets/_Kickback/Art/Sprites/UI/ui_prompt_mouse.png"),
                GamepadPromptSprite = LoadSprite("Assets/_Kickback/Art/Sprites/UI/ui_prompt_gamepad.png"),
                HintArrowSprite = LoadSprite("Assets/_Kickback/Art/Sprites/UI/ui_hint_arrow.png"),
                HeadingFont = headingFont,
                SfxCrateHit = sfx.crateHit,
                SfxGlass = sfx.glass,
                SfxOrb = sfx.orb,
                SfxDeflect = sfx.deflect,
                SfxCheckpoint = sfx.checkpoint,
                SfxComplete = sfx.complete,
                DustPrefab = prefabs.dust,
                SparkPrefab = prefabs.spark,
                SteamPrefab = prefabs.steam,
                WindPrefab = prefabs.wind,
                BoltPrefab = prefabs.bolt,
                TargetActivatedChannel = ev.targetActivated
            };

            AssetDatabase.SaveAssets();
            for (int i = 0; i < 30; i++)
            {
                var def = catalog.allLevels[i];
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                // Opening a scene in Single mode unloads assets no scene references, which destroys the in-memory
                // RuleTile objects; SetTile(null) then silently leaves the tilemap empty. Reload them for every level.
                ctx.GroundTiles = ReloadRuleTiles(ruleTiles);
                var rootGo = new GameObject("LevelRoot", typeof(LevelRoot));
                var root = rootGo.GetComponent<LevelRoot>();
                KickbackLevelLayoutBuilder.PopulateLevel(def.levelNumber, def, root, ctx);

                PrefabUtility.InstantiatePrefab(gameplayRigPrefab);
                EditorSceneManager.SaveScene(scene, $"Assets/_Kickback/Scenes/Levels/{def.sceneName}.unity");
            }
        }

        private static RuleTile[] ReloadRuleTiles(RuleTile[] original)
        {
            string[] paths =
            {
                "Assets/_Kickback/Data/Worlds/RuleTile_W1.asset",
                "Assets/_Kickback/Data/Worlds/RuleTile_W2.asset",
                "Assets/_Kickback/Data/Worlds/RuleTile_W3.asset"
            };
            var result = new RuleTile[paths.Length];
            for (int i = 0; i < paths.Length; i++)
            {
                result[i] = AssetDatabase.LoadAssetAtPath<RuleTile>(paths[i]);
                if (result[i] == null && original != null && i < original.Length) result[i] = original[i];
                if (result[i] == null) Debug.LogError($"[KickbackProjectBuilder] Missing ground RuleTile at {paths[i]}; level tilemaps would be empty.");
            }
            return result;
        }

        private static void RegisterBuildScenes()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene("Assets/_Kickback/Scenes/Boot.unity", true),
                new EditorBuildSettingsScene("Assets/_Kickback/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/_Kickback/Scenes/LevelSelect.unity", true)
            };
            for (int i = 1; i <= 30; i++)
            {
                scenes.Add(new EditorBuildSettingsScene($"Assets/_Kickback/Scenes/Levels/L{i:00}.unity", true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static T LoadOrCreateSO<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var inst = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(inst, path);
            return inst;
        }

        private static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

        private static Sprite[] LoadSubSprites(string path)
        {
            var all = AssetDatabase.LoadAllAssetsAtPath(path);
            var list = new List<Sprite>();
            foreach (var obj in all)
            {
                if (obj is Sprite s) list.Add(s);
            }
            return list.ToArray();
        }
    }

    internal static class UiThemeExtensions
    {
        public static Color cyanSafe(this UiTheme _) => new Color32(0x3F, 0xE0, 0xF0, 0xFF);
    }
}
