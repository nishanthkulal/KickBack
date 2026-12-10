using Kickback.Hazards;
using Kickback.Level;
using Kickback.Player;
using Portfolio.Core.Audio;
using Portfolio.Core.Events;
using Portfolio.Core.Pooling;
using TMPro;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Kickback.Editor
{
    /// <summary>Builds distinct, playable tilemap + prop + hazard + onboarding layouts for all 30 GDD levels.</summary>
    public static class KickbackLevelLayoutBuilder
    {
        public class BuildContext
        {
            public RuleTile[] GroundTiles; // [0]=W1, [1]=W2, [2]=W3
            public Sprite[] FarBgs;
            public Sprite[] MidBgs;
            public Sprite[] OneWayPlatforms;
            public Sprite SpikesSprite;
            public Sprite CrateSprite;
            public Sprite GlassSprite;
            public Sprite[] ConveyorFrames;
            public Sprite VentSprite;
            public Sprite MovingPlatformSprite;
            public Sprite CrusherHeadSprite;
            public Sprite CrusherShaftSprite;
            public Sprite LavaTopSprite;
            public Sprite LavaFillSprite;
            public Sprite BounceIdleSprite;
            public Sprite BounceSquashedSprite;
            public Sprite OilSprite;
            public Sprite TurretBaseSprite;
            public Sprite TurretHeadSprite;
            public Sprite BoltEnemySprite;
            public Sprite BoltReflectedSprite;
            public Sprite BoltTargetOffSprite;
            public Sprite BoltTargetOnSprite;
            public Sprite ShutterGateSprite;
            public Sprite AmmoOrbSprite;
            public Sprite CheckpointDownSprite;
            public Sprite CheckpointUpSprite;
            public Sprite ExitClosedSprite;
            public Sprite ExitOpenSprite;
            public Sprite ConfettiNutSprite;
            public Sprite ConfettiBoltSprite;
            public Sprite GlassShardSprite;
            public Sprite SignBoardSprite;
            public Sprite MousePromptSprite;
            public Sprite GamepadPromptSprite;
            public Sprite HintArrowSprite;
            public TMP_FontAsset HeadingFont;

            public SfxCue SfxCrateHit;
            public SfxCue SfxGlass;
            public SfxCue SfxOrb;
            public SfxCue SfxDeflect;
            public SfxCue SfxCheckpoint;
            public SfxCue SfxComplete;

            public PooledEffect DustPrefab;
            public PooledEffect SparkPrefab;
            public PooledEffect SteamPrefab;
            public PooledEffect WindPrefab;
            public Bolt BoltPrefab;
            public VoidEventChannel TargetActivatedChannel;
        }

        public static void PopulateLevel(int levelNum, LevelDefinition def, LevelRoot root, BuildContext ctx)
        {
            int worldIdx = (levelNum - 1) / 10; // 0..2
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer < 0) groundLayer = 0;
            int platformLayer = LayerMask.NameToLayer("Platform");
            if (platformLayer < 0) platformLayer = groundLayer;
            int hazardLayer = LayerMask.NameToLayer("Hazard");
            if (hazardLayer < 0) hazardLayer = 0;
            int blastLayer = LayerMask.NameToLayer("Blastable");
            if (blastLayer < 0) blastLayer = 0;

            // Parallax Backgrounds
            CreateParallax(worldIdx, ctx);

            // Tilemap Grid
            var gridGo = new GameObject("Grid", typeof(Grid));
            var tileGo = new GameObject("GroundTilemap", typeof(Tilemap), typeof(TilemapRenderer), typeof(TilemapCollider2D), typeof(Rigidbody2D), typeof(CompositeCollider2D));
            tileGo.transform.SetParent(gridGo.transform, false);
            tileGo.layer = groundLayer;
            var tm = tileGo.GetComponent<Tilemap>();
            var tmr = tileGo.GetComponent<TilemapRenderer>();
            tmr.sortingLayerName = "Tilemap";
            var rb = tileGo.GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;
            var tcol = tileGo.GetComponent<TilemapCollider2D>();
            tcol.compositeOperation = Collider2D.CompositeOperation.Merge;
            var rule = ctx.GroundTiles[worldIdx];

            var propsRoot = new GameObject("Props").transform;
            var spawnGo = new GameObject("SpawnPoint").transform;
            spawnGo.SetParent(root.transform, false);

            var checkpoints = new System.Collections.Generic.List<Checkpoint>();
            ExitHatch exitHatch = null;
            float killY = -10f;
            Vector2 firstShotHintPos = Vector2.zero;
            float firstShotHintAngle = -90f;
            bool panFirst = false;
            Vector3 panTarget = Vector3.zero;

            // Helper lambdas
            void FillRect(int x0, int y0, int w, int h)
            {
                for (int x = x0; x < x0 + w; x++)
                    for (int y = y0; y < y0 + h; y++)
                        tm.SetTile(new Vector3Int(x, y, 0), rule);
            }

            void AddSpikes(float x, float y, int count = 1, float rotZ = 0f)
            {
                for (int i = 0; i < count; i++)
                {
                    var go = new GameObject($"Spike_{x}_{y}_{i}", typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(KillZone));
                    go.transform.SetParent(propsRoot, false);
                    go.layer = hazardLayer;
                    go.tag = "KillZone";
                    float dx = rotZ == 0f ? i : 0f;
                    float dy = rotZ != 0f ? i : 0f;
                    go.transform.position = new Vector3(x + dx, y + dy, 0f);
                    go.transform.rotation = Quaternion.Euler(0f, 0f, rotZ);
                    var sr = go.GetComponent<SpriteRenderer>();
                    sr.sprite = ctx.SpikesSprite;
                    sr.sortingLayerName = "Props";
                    var col = go.GetComponent<BoxCollider2D>();
                    col.isTrigger = true;
                    col.size = new Vector2(0.80f, 0.55f); // 80% forgiving hitbox
                    col.offset = new Vector2(0f, -0.15f);
                }
            }

            void AddOneWay(float x, float y)
            {
                var go = new GameObject($"OneWay_{x}_{y}", typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(PlatformEffector2D));
                go.transform.SetParent(propsRoot, false);
                go.layer = platformLayer;
                go.transform.position = new Vector3(x, y, 0f);
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sprite = ctx.OneWayPlatforms[0];
                sr.sortingLayerName = "Props";
                var col = go.GetComponent<BoxCollider2D>();
                col.usedByEffector = true;
                col.size = new Vector2(3f, 0.28f);
                col.offset = new Vector2(0f, 0.34f);
                var eff = go.GetComponent<PlatformEffector2D>();
                eff.surfaceArc = 160f;
            }

            void AddCrate(float x, float y)
            {
                var go = new GameObject($"Crate_{x}_{y}", typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(Rigidbody2D), typeof(Crate));
                go.transform.SetParent(propsRoot, false);
                go.layer = blastLayer;
                go.transform.position = new Vector3(x, y, 0f);
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sprite = ctx.CrateSprite;
                sr.sortingLayerName = "Props";
                go.GetComponent<BoxCollider2D>().size = new Vector2(0.92f, 0.92f);
                var crb = go.GetComponent<Rigidbody2D>();
                crb.mass = 1.4f;
                crb.linearDamping = 2.0f;
                crb.freezeRotation = true;
                go.GetComponent<Crate>().Configure(ctx.SfxCrateHit, ctx.DustPrefab);
            }

            void AddGlass(float x, float y)
            {
                var go = new GameObject($"Glass_{x}_{y}", typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(GlassPane));
                go.transform.SetParent(propsRoot, false);
                go.layer = blastLayer;
                go.transform.position = new Vector3(x, y, 0f);
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sprite = ctx.GlassSprite;
                sr.sortingLayerName = "Props";
                go.GetComponent<BoxCollider2D>().size = new Vector2(0.45f, 2.95f);
                go.GetComponent<GlassPane>().Configure(ctx.SfxGlass, ctx.GlassShardSprite);
            }

            void AddOrb(float x, float y)
            {
                var go = new GameObject($"AmmoOrb_{x}_{y}", typeof(SpriteRenderer), typeof(CircleCollider2D), typeof(AmmoOrb));
                go.transform.SetParent(propsRoot, false);
                go.transform.position = new Vector3(x, y, 0f);
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sprite = ctx.AmmoOrbSprite;
                sr.sortingLayerName = "Props";
                var col = go.GetComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.5f;
                go.GetComponent<AmmoOrb>().Configure(ctx.SfxOrb, ctx.SparkPrefab);
            }

            void AddConveyor(float x, float y, int tiles, float speed)
            {
                for (int i = 0; i < tiles; i++)
                {
                    var go = new GameObject($"Conveyor_{x}_{y}_{i}", typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(SurfaceEffector2D), typeof(ConveyorVisual));
                    go.transform.SetParent(propsRoot, false);
                    go.layer = groundLayer;
                    go.transform.position = new Vector3(x + i, y, 0f);
                    var sr = go.GetComponent<SpriteRenderer>();
                    sr.sprite = ctx.ConveyorFrames[0];
                    sr.sortingLayerName = "Props";
                    var col = go.GetComponent<BoxCollider2D>();
                    col.usedByEffector = true;
                    col.size = new Vector2(1.0f, 0.48f);
                    var eff = go.GetComponent<SurfaceEffector2D>();
                    eff.speed = speed;
                    eff.forceScale = 1f;
                    go.GetComponent<ConveyorVisual>().Configure(ctx.ConveyorFrames, eff);
                }
            }

            void AddSteamVent(float x, float y, float height = 5f, float force = 26f)
            {
                var baseGo = new GameObject($"Vent_{x}_{y}", typeof(SpriteRenderer));
                baseGo.transform.SetParent(propsRoot, false);
                baseGo.transform.position = new Vector3(x, y - 0.25f, 0f);
                var bsr = baseGo.GetComponent<SpriteRenderer>();
                bsr.sprite = ctx.VentSprite;
                bsr.sortingLayerName = "Props";

                var colGo = new GameObject($"VentColumn_{x}_{y}", typeof(BoxCollider2D), typeof(AreaEffector2D));
                colGo.transform.SetParent(baseGo.transform, false);
                colGo.transform.localPosition = new Vector3(0f, height * 0.5f + 0.25f, 0f);
                var col = colGo.GetComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.usedByEffector = true;
                col.size = new Vector2(1.2f, height);
                var eff = colGo.GetComponent<AreaEffector2D>();
                eff.forceAngle = 90f;
                eff.forceMagnitude = force;
                eff.linearDamping = 0.5f;
            }

            void AddWindZone(float x, float y, float w, float h, float forceX)
            {
                var go = new GameObject($"WindZone_{x}_{y}", typeof(BoxCollider2D), typeof(AreaEffector2D));
                go.transform.SetParent(propsRoot, false);
                go.transform.position = new Vector3(x, y, 0f);
                var col = go.GetComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.usedByEffector = true;
                col.size = new Vector2(w, h);
                var eff = go.GetComponent<AreaEffector2D>();
                eff.forceAngle = forceX >= 0f ? 0f : 180f;
                eff.forceMagnitude = Mathf.Abs(forceX);
                eff.linearDamping = 0.2f;
            }

            void AddMovingPlatform(float x, float y, Vector3 offset, float speed)
            {
                var go = new GameObject($"MovingPlatform_{x}_{y}", typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(Rigidbody2D), typeof(WaypointMover));
                go.transform.SetParent(propsRoot, false);
                go.layer = groundLayer;
                go.transform.position = new Vector3(x, y, 0f);
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sprite = ctx.MovingPlatformSprite;
                sr.sortingLayerName = "Props";
                go.GetComponent<BoxCollider2D>().size = new Vector2(2.9f, 0.5f);
                go.GetComponent<BoxCollider2D>().offset = new Vector2(0f, 0.2f);
                go.GetComponent<WaypointMover>().Configure(new[] { Vector3.zero, offset }, speed);
            }

            void AddCrusher(float x, float y, float drop, float offset = 0f)
            {
                var go = new GameObject($"Crusher_{x}_{y}", typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(Crusher));
                go.transform.SetParent(propsRoot, false);
                go.layer = hazardLayer;
                go.tag = "KillZone";
                go.transform.position = new Vector3(x, y, 0f);
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sprite = ctx.CrusherHeadSprite;
                sr.sortingLayerName = "Props";
                var col = go.GetComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(1.6f, 1.6f); // 80% of 2x2 sprite

                var shaft = new GameObject("Shaft", typeof(SpriteRenderer));
                shaft.transform.SetParent(go.transform, false);
                shaft.transform.localPosition = new Vector3(0f, 1.5f, 0f);
                shaft.transform.localScale = new Vector3(1f, 3f, 1f);
                var ssr = shaft.GetComponent<SpriteRenderer>();
                ssr.sprite = ctx.CrusherShaftSprite;
                ssr.sortingLayerName = "Props";
                ssr.sortingOrder = -1;

                go.GetComponent<Crusher>().Configure(drop, 1.4f, offset);
            }

            RisingKillZone AddRisingLava(float x, float y, float speed)
            {
                var go = new GameObject("RisingLava", typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(RisingKillZone));
                go.transform.SetParent(propsRoot, false);
                go.layer = hazardLayer;
                go.tag = "KillZone";
                go.transform.position = new Vector3(x, y, 0f);
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sprite = ctx.LavaTopSprite;
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = new Vector2(36f, 1f);
                sr.sortingLayerName = "VFX";
                var col = go.GetComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(36f, 10f);
                col.offset = new Vector2(0f, -4.6f);

                var fill = new GameObject("LavaBody", typeof(SpriteRenderer));
                fill.transform.SetParent(go.transform, false);
                fill.transform.localPosition = new Vector3(0f, -10.5f, 0f);
                var fsr = fill.GetComponent<SpriteRenderer>();
                fsr.sprite = ctx.LavaFillSprite;
                fsr.drawMode = SpriteDrawMode.Tiled;
                fsr.size = new Vector2(36f, 20f);
                fsr.sortingLayerName = "VFX";

                var rkz = go.GetComponent<RisingKillZone>();
                rkz.Configure(speed, 50f);
                return rkz;
            }

            void AddBouncePad(float x, float y, Vector2 vel, float rotZ = 0f)
            {
                var go = new GameObject($"BouncePad_{x}_{y}", typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(BouncePad));
                go.transform.SetParent(propsRoot, false);
                go.transform.position = new Vector3(x, y, 0f);
                go.transform.rotation = Quaternion.Euler(0f, 0f, rotZ);
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sprite = ctx.BounceIdleSprite;
                sr.sortingLayerName = "Props";
                var col = go.GetComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(0.85f, 0.7f);
                go.GetComponent<BouncePad>().Configure(vel, ctx.BounceIdleSprite, ctx.BounceSquashedSprite, ctx.SfxOrb);
            }

            void AddOilSlick(float x, float y, int widthTiles)
            {
                for (int i = 0; i < widthTiles; i++)
                {
                    var go = new GameObject($"Oil_{x}_{y}_{i}", typeof(SpriteRenderer), typeof(BoxCollider2D));
                    go.transform.SetParent(propsRoot, false);
                    go.layer = groundLayer;
                    go.tag = "NoReload";
                    go.transform.position = new Vector3(x + i, y, 0f);
                    var sr = go.GetComponent<SpriteRenderer>();
                    sr.sprite = ctx.OilSprite;
                    sr.sortingLayerName = "Props";
                    sr.sortingOrder = 2;
                    var col = go.GetComponent<BoxCollider2D>();
                    col.size = new Vector2(1.0f, 0.25f);
                    col.offset = new Vector2(0f, -0.36f);
                }
            }

            void AddTurret(float x, float y)
            {
                var go = new GameObject($"Turret_{x}_{y}", typeof(SpriteRenderer), typeof(Turret));
                go.transform.SetParent(propsRoot, false);
                go.transform.position = new Vector3(x, y, 0f);
                var bsr = go.GetComponent<SpriteRenderer>();
                bsr.sprite = ctx.TurretBaseSprite;
                bsr.sortingLayerName = "Props";

                var head = new GameObject("Head", typeof(SpriteRenderer)).transform;
                head.SetParent(go.transform, false);
                head.localPosition = new Vector3(0f, 0.15f, 0f);
                var hsr = head.GetComponent<SpriteRenderer>();
                hsr.sprite = ctx.TurretHeadSprite;
                hsr.sortingLayerName = "Props";
                hsr.sortingOrder = 1;

                var muzzle = new GameObject("Muzzle").transform;
                muzzle.SetParent(head, false);
                muzzle.localPosition = new Vector3(0.55f, 0f, 0f);

                go.GetComponent<Turret>().Configure(head, muzzle, ctx.BoltPrefab, ctx.BoltEnemySprite, ctx.BoltReflectedSprite, ctx.SfxDeflect);
            }

            Gate AddGate(float x, float y, bool timed, float openT = 2f, float closeT = 2f, float offset = 0f)
            {
                var go = new GameObject($"Gate_{x}_{y}", typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(Gate));
                go.transform.SetParent(propsRoot, false);
                go.layer = groundLayer;
                go.transform.position = new Vector3(x, y, 0f);
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sprite = ctx.ShutterGateSprite;
                sr.sortingLayerName = "Props";
                go.GetComponent<BoxCollider2D>().size = new Vector2(0.85f, 2.95f);
                var g = go.GetComponent<Gate>();
                g.Configure(timed, openT, closeT, 2.9f, offset);
                return g;
            }

            void AddBoltTarget(float x, float y, Gate[] gates)
            {
                var go = new GameObject($"BoltTarget_{x}_{y}", typeof(SpriteRenderer), typeof(CircleCollider2D), typeof(BoltTarget));
                go.transform.SetParent(propsRoot, false);
                go.transform.position = new Vector3(x, y, 0f);
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sprite = ctx.BoltTargetOffSprite;
                sr.sortingLayerName = "Props";
                var col = go.GetComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.55f;
                go.GetComponent<BoltTarget>().Configure(gates, ctx.BoltTargetOffSprite, ctx.BoltTargetOnSprite, ctx.SfxCheckpoint, ctx.TargetActivatedChannel);
            }

            void AddCheckpoint(float x, float y)
            {
                var go = new GameObject($"Checkpoint_{checkpoints.Count + 1}", typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(Checkpoint));
                go.transform.SetParent(propsRoot, false);
                go.transform.position = new Vector3(x, y + 0.5f, 0f);
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sprite = ctx.CheckpointDownSprite;
                sr.sortingLayerName = "Props";
                var col = go.GetComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(0.9f, 1.8f);
                var cp = go.GetComponent<Checkpoint>();
                cp.Configure(ctx.CheckpointDownSprite, ctx.CheckpointUpSprite, ctx.SfxCheckpoint, ctx.SparkPrefab);
                checkpoints.Add(cp);
            }

            ExitHatch AddExitHatch(float x, float y)
            {
                var go = new GameObject("ExitHatch", typeof(SpriteRenderer), typeof(CircleCollider2D), typeof(ExitHatch));
                go.transform.SetParent(propsRoot, false);
                go.tag = "ExitHatch";
                go.transform.position = new Vector3(x, y, 0f);
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sprite = ctx.ExitClosedSprite;
                sr.sortingLayerName = "Props";
                var col = go.GetComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.78f;
                var eh = go.GetComponent<ExitHatch>();
                eh.Configure(ctx.ExitClosedSprite, ctx.ExitOpenSprite, ctx.SfxComplete, ctx.ConfettiNutSprite, ctx.ConfettiBoltSprite);
                return eh;
            }

            void AddSign(float x, float y, string text, OnboardingActionRule ruleType)
            {
                var go = new GameObject($"Sign_{ruleType}", typeof(SpriteRenderer), typeof(OnboardingSign));
                go.transform.SetParent(propsRoot, false);
                go.transform.position = new Vector3(x, y, 0f);
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sprite = ctx.SignBoardSprite;
                sr.sortingLayerName = "Props";

                var iconGo = new GameObject("Icon", typeof(SpriteRenderer));
                iconGo.transform.SetParent(go.transform, false);
                iconGo.transform.localPosition = new Vector3(0.65f, 0.1f, 0f);
                iconGo.transform.localScale = Vector3.one * 0.45f;
                var isr = iconGo.GetComponent<SpriteRenderer>();
                isr.sprite = ctx.MousePromptSprite;
                isr.sortingLayerName = "Props";
                isr.sortingOrder = 1;

                var txtGo = new GameObject("Text", typeof(TextMeshPro));
                txtGo.transform.SetParent(go.transform, false);
                txtGo.transform.localPosition = new Vector3(-0.25f, 0.1f, 0f);
                var tmp = txtGo.GetComponent<TextMeshPro>();
                tmp.text = text;
                if (ctx.HeadingFont != null) tmp.font = ctx.HeadingFont;
                tmp.fontSize = 2.4f;
                tmp.color = new Color32(0x1E, 0x24, 0x30, 0xFF);
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.rectTransform.sizeDelta = new Vector2(1.4f, 0.8f);
                tmp.sortingLayerID = sr.sortingLayerID;
                tmp.sortingOrder = 2;

                go.GetComponent<OnboardingSign>().Configure(ruleType, tmp, isr, ctx.MousePromptSprite, ctx.GamepadPromptSprite, new[] { sr, isr });
            }

            // ============================================================
            // BUILD ALL 30 DISTINCT LEVELS PER GDD PAGES 7-9
            // ============================================================
            switch (levelNum)
            {
                case 1: // First Kick: Fire down to hop onto a ledge
                    FillRect(-6, -3, 10, 3);
                    FillRect(4, -3, 10, 6); // 3-tile ledge
                    FillRect(14, -3, 8, 8); // Risky fast 2-tile higher ledge
                    AddOneWay(12.5f, 3.2f);
                    spawnGo.position = new Vector2(-2f, 0.5f);
                    AddSign(0.5f, 0.5f, "AIM DOWN.\nFIRE.", OnboardingActionRule.FirstShot);
                    exitHatch = AddExitHatch(10.5f, 4.0f);
                    firstShotHintPos = new Vector2(-2f, 0.1f);
                    firstShotHintAngle = -90f;
                    break;

                case 2: // Double Tap: Two shots to climb a tall wall
                    FillRect(-6, -3, 10, 3);
                    FillRect(4, -3, 10, 8); // 5-tile wall (straight-down double shot reaches 5 tiles up!)
                    AddOneWay(1.5f, 2.2f);
                    spawnGo.position = new Vector2(-2f, 0.5f);
                    AddSign(0.2f, 0.5f, "FIRE AGAIN\nIN THE AIR.", OnboardingActionRule.DoubleShotInAir);
                    exitHatch = AddExitHatch(10.5f, 6.0f);
                    firstShotHintPos = new Vector2(2f, 0.2f);
                    firstShotHintAngle = -90f;
                    break;

                case 3: // Over the Gap: Sideways recoil to cross a pit
                    FillRect(-6, -3, 8, 3);
                    FillRect(9, -3, 9, 3);
                    AddOneWay(5.5f, 2.0f);
                    spawnGo.position = new Vector2(-2f, 0.5f);
                    AddSign(-0.5f, 0.5f, "AIM AWAY\nTO LAUNCH.", OnboardingActionRule.SidewaysShot);
                    exitHatch = AddExitHatch(14.5f, 1.0f);
                    firstShotHintPos = new Vector2(1.0f, 0.8f);
                    firstShotHintAngle = -145f;
                    break;

                case 4: // Land to Reload: Stepping stones across spike pit
                    FillRect(-6, -3, 7, 3);
                    FillRect(1, -4, 18, 1); AddSpikes(1.5f, -2.5f, 17);
                    FillRect(4, -1, 3, 2);
                    FillRect(10, 0, 3, 2);
                    FillRect(16, 1, 3, 2);
                    FillRect(19, -3, 8, 5);
                    spawnGo.position = new Vector2(-2f, 0.5f);
                    AddSign(-0.2f, 0.5f, "LAND TO\nRELOAD.", OnboardingActionRule.LandToReload);
                    exitHatch = AddExitHatch(23.5f, 3.0f);
                    firstShotHintPos = new Vector2(-1f, 0.7f);
                    firstShotHintAngle = -135f;
                    break;

                case 5: // Spike Alley: Spikes on floor and ceiling
                    FillRect(-6, -3, 8, 3);
                    FillRect(2, -4, 18, 1); AddSpikes(2.5f, -2.5f, 17);
                    FillRect(2, 6, 18, 2); AddSpikes(2.5f, 5.5f, 17, 180f);
                    FillRect(9, -1, 3, 2);
                    FillRect(20, -3, 8, 3);
                    spawnGo.position = new Vector2(-2f, 0.5f);
                    exitHatch = AddExitHatch(24.5f, 1.0f);
                    firstShotHintAngle = -145f;
                    break;

                case 6: // Crate Shove: Blast crates into a staircase
                    FillRect(-6, -3, 22, 3);
                    FillRect(16, -3, 8, 6);
                    AddCrate(5f, 0.5f);
                    AddCrate(9f, 0.5f);
                    AddCrate(11f, 0.5f);
                    spawnGo.position = new Vector2(-3f, 0.5f);
                    exitHatch = AddExitHatch(20.5f, 4.0f);
                    firstShotHintAngle = 0f;
                    break;

                case 7: // Glass Ceiling: Shoot through glass to open the way
                    FillRect(-6, -3, 24, 3);
                    FillRect(4, 3, 10, 2);
                    AddGlass(4.5f, 1.5f);
                    AddGlass(12.5f, 1.5f);
                    FillRect(18, -3, 8, 5);
                    AddSpikes(14.5f, 0.5f, 3);
                    spawnGo.position = new Vector2(-3f, 0.5f);
                    exitHatch = AddExitHatch(22.5f, 3.0f);
                    firstShotHintAngle = 0f;
                    break;

                case 8: // The Chimney: Vertical shaft, bounce between walls
                    FillRect(-5, -3, 11, 3);
                    FillRect(-5, 0, 2, 18);
                    FillRect(4, 0, 2, 16);
                    FillRect(4, 15, 10, 3);
                    AddOneWay(0f, 4.5f);
                    AddOneWay(-0.5f, 9.5f);
                    AddOneWay(1.0f, 14.0f);
                    AddSpikes(1.5f, 0.5f, 2);
                    spawnGo.position = new Vector2(-1.5f, 0.5f);
                    exitHatch = AddExitHatch(10.5f, 19.0f);
                    panFirst = true; panTarget = new Vector3(4f, 16f, 0f);
                    break;

                case 9: // Long Haul: Mixed route across a wide yard
                    FillRect(-6, -3, 8, 3);
                    AddCrate(0f, 0.5f);
                    FillRect(2, -4, 28, 1); AddSpikes(2.5f, -2.5f, 27);
                    FillRect(6, 0, 4, 2);
                    AddGlass(9.5f, 3.5f);
                    FillRect(14, 2, 4, 2);
                    AddOneWay(21.5f, 4.0f);
                    FillRect(24, 1, 4, 2);
                    FillRect(30, -3, 8, 5);
                    spawnGo.position = new Vector2(-3f, 0.5f);
                    exitHatch = AddExitHatch(34.5f, 3.0f);
                    break;

                case 10: // Junk Tower: Finale climb, 2 checkpoints
                    FillRect(-6, -3, 14, 3);
                    FillRect(-6, 0, 2, 26);
                    FillRect(12, 0, 2, 22);
                    AddCrate(3f, 0.5f);
                    FillRect(2, 4, 8, 2);
                    AddGlass(2.5f, 7.5f);
                    AddCheckpoint(5f, 6.0f);
                    FillRect(-4, 10, 7, 2);
                    AddSpikes(-3.5f, 12.5f, 2);
                    FillRect(4, 14, 8, 2);
                    AddCheckpoint(8f, 16.0f);
                    AddOneWay(0f, 18.5f);
                    // Step ledge between checkpoint 2 (top y=16) and the exit block (top y=24): two stacked shots lift
                    // Pip at most ~6.7 units, so without it the exit could not be reached with the standard 2 shells.
                    AddOneWay(9.5f, 19.5f);
                    FillRect(12, 21, 10, 3);
                    spawnGo.position = new Vector2(-2f, 0.5f);
                    exitHatch = AddExitHatch(18.5f, 25.0f);
                    panFirst = true; panTarget = new Vector3(10f, 23f, 0f);
                    break;

                case 11: // Hot Belts: Conveyors
                    FillRect(-6, -3, 8, 3);
                    AddConveyor(2.5f, -0.25f, 8, 4.5f);
                    FillRect(11, -3, 5, 3);
                    AddConveyor(16.5f, 0.5f, 7, -3.5f);
                    FillRect(24, -3, 8, 4);
                    spawnGo.position = new Vector2(-3f, 0.5f);
                    exitHatch = AddExitHatch(28.5f, 2.0f);
                    break;

                case 12: // Spare Shell: Ammo orbs
                    FillRect(-6, -3, 8, 3);
                    FillRect(2, -4, 18, 1); AddSpikes(2.5f, -2.5f, 17);
                    AddOrb(6.5f, 2.5f);
                    AddOrb(13.5f, 3.5f);
                    FillRect(20, -3, 8, 4);
                    spawnGo.position = new Vector2(-2f, 0.5f);
                    exitHatch = AddExitHatch(24.5f, 2.0f);
                    break;

                case 13: // Orb Chain: Cross a room touching only orbs
                    FillRect(-6, -3, 7, 3);
                    FillRect(1, -4, 24, 1); AddSpikes(1.5f, -2.5f, 23);
                    AddOrb(5.0f, 2.5f);
                    AddOrb(10.0f, 3.2f);
                    AddOrb(15.0f, 2.8f);
                    AddOrb(20.0f, 3.6f);
                    FillRect(25, -3, 7, 4);
                    spawnGo.position = new Vector2(-2.5f, 0.5f);
                    exitHatch = AddExitHatch(28.5f, 2.0f);
                    break;

                case 14: // Updraft: Steam vents
                    FillRect(-6, -3, 10, 3);
                    FillRect(4, -3, 3, 2);
                    AddSteamVent(5.5f, -0.5f, 10f, 34f);
                    FillRect(8, 6, 8, 2);
                    FillRect(16, -3, 3, 2);
                    AddSteamVent(17.5f, -0.5f, 12f, 36f);
                    FillRect(20, 9, 8, 3);
                    spawnGo.position = new Vector2(-2f, 0.5f);
                    exitHatch = AddExitHatch(24.5f, 13.0f);
                    break;

                case 15: // Piston Ride: Moving platforms
                    FillRect(-6, -3, 8, 3);
                    AddMovingPlatform(5f, 0.5f, new Vector3(6f, 0f, 0f), 3.2f);
                    AddMovingPlatform(15f, 2.0f, new Vector3(0f, 4.5f, 0f), 2.8f);
                    FillRect(19, 4, 8, 3);
                    spawnGo.position = new Vector2(-2.5f, 0.5f);
                    exitHatch = AddExitHatch(23.5f, 8.0f);
                    break;

                case 16: // Crusher Row: Timed crushers
                    FillRect(-6, -3, 32, 3);
                    AddCrusher(4f, 5.0f, 4.0f, 0.0f);
                    AddCrusher(10f, 5.0f, 4.0f, 0.6f);
                    AddCrusher(16f, 5.0f, 4.0f, 1.2f);
                    AddCrusher(22f, 5.0f, 4.0f, 0.4f);
                    spawnGo.position = new Vector2(-3f, 0.5f);
                    exitHatch = AddExitHatch(24.5f, 1.0f);
                    break;

                case 17: // Against the Belt: Reverse conveyors + orbs
                    FillRect(-6, -3, 7, 3);
                    AddConveyor(1.5f, -0.25f, 9, -5.0f);
                    AddOrb(6.0f, 3.0f);
                    AddConveyor(11.5f, 1.0f, 9, -5.5f);
                    AddOrb(16.0f, 4.2f);
                    FillRect(21, -3, 8, 5);
                    spawnGo.position = new Vector2(-2.5f, 0.5f);
                    exitHatch = AddExitHatch(25.5f, 3.0f);
                    break;

                case 18: // Rising Heat: First lava chase
                    FillRect(-5, -3, 14, 3);
                    FillRect(-5, 0, 2, 24);
                    FillRect(9, 0, 2, 24);
                    FillRect(1, 3, 6, 2);
                    AddOneWay(5.5f, 7.5f);
                    FillRect(-3, 10, 6, 2);
                    AddOrb(5.5f, 14.0f);
                    FillRect(3, 16, 6, 2);
                    FillRect(9, 20, 9, 3);
                    AddRisingLava(2f, -6.0f, 1.4f);
                    spawnGo.position = new Vector2(0f, 0.5f);
                    exitHatch = AddExitHatch(14.5f, 24.0f);
                    killY = -14f;
                    break;

                case 19: // Pressure Run: Vents, orbs, and crushers
                    FillRect(-6, -3, 8, 3);
                    AddSteamVent(5.5f, 0.5f, 8f, 34f);
                    FillRect(8, 5, 10, 2);
                    AddCrusher(11f, 10.0f, 4.0f, 0f);
                    AddCrusher(15f, 10.0f, 4.0f, 0.7f);
                    AddOrb(21f, 7.5f);
                    AddOrb(25f, 8.5f);
                    FillRect(28, 5, 8, 3);
                    spawnGo.position = new Vector2(-2.5f, 0.5f);
                    exitHatch = AddExitHatch(32.5f, 9.0f);
                    break;

                case 20: // Furnace Core: Finale lava chase, 2 checkpoints
                    FillRect(-5, -3, 14, 3);
                    FillRect(-5, 0, 2, 32);
                    FillRect(9, 0, 2, 30);
                    AddConveyor(1.5f, 2.5f, 5, 4f);
                    FillRect(-3, 7, 6, 2);
                    AddCheckpoint(0f, 9.0f);
                    // Vent sits on the checkpoint-1 platform beside the ledge so its column rises past the ledge's
                    // left edge. (At x=6.5 it ran into the ledge's underside and pinned Pip there: the climb to
                    // checkpoint 2 was impossible with 2 shells.)
                    AddSteamVent(1.0f, 9.25f, 9f, 36f);
                    FillRect(2, 15, 7, 2);
                    AddCrusher(5f, 20.5f, 4.0f, 0.2f);
                    AddCheckpoint(8f, 17.0f);
                    // Step ledge right of the crusher: checkpoint-2 ledge (top 17) to the upper platform (top 26) is ~9 units,
                    // beyond two stacked shots (~6.6) and the orb below sits under that platform's ceiling.
                    AddOneWay(7.5f, 21.0f);
                    AddOrb(0f, 21.5f);
                    FillRect(-3, 24, 7, 2);
                    FillRect(9, 27, 10, 3);
                    AddRisingLava(2f, -7.0f, 1.55f);
                    spawnGo.position = new Vector2(0f, 0.5f);
                    exitHatch = AddExitHatch(15.5f, 31.0f);
                    killY = -16f;
                    break;

                case 21: // Crosswind: Wind zones
                    FillRect(-6, -3, 8, 3);
                    AddWindZone(10f, 4f, 14f, 10f, -14f);
                    FillRect(6, 0, 4, 2);
                    FillRect(13, 1, 4, 2);
                    FillRect(20, -3, 8, 5);
                    spawnGo.position = new Vector2(-2.5f, 0.5f);
                    exitHatch = AddExitHatch(24.5f, 3.0f);
                    break;

                case 22: // Springboard: Bounce pads (do not reload)
                    FillRect(-6, -3, 8, 3);
                    FillRect(3, -3, 3, 2);
                    AddBouncePad(4.5f, -0.5f, new Vector2(2f, 17f));
                    FillRect(8, 5, 4, 2);
                    FillRect(13, 0, 3, 2);
                    AddBouncePad(14.5f, 2.5f, new Vector2(4f, 17f));
                    FillRect(19, 8, 8, 3);
                    spawnGo.position = new Vector2(-2.5f, 0.5f);
                    exitHatch = AddExitHatch(23.5f, 12.0f);
                    break;

                case 23: // Oil Slick: Ground that does not reload
                    FillRect(-6, -3, 7, 3);
                    FillRect(1, -3, 18, 3);
                    AddOilSlick(1.5f, 0.5f, 17);
                    AddOrb(10.0f, 3.2f);
                    FillRect(19, -3, 8, 4);
                    spawnGo.position = new Vector2(-2.5f, 0.5f);
                    exitHatch = AddExitHatch(23.5f, 2.0f);
                    break;

                case 24: // Sentry: Turrets; reflect bolts to survive
                    FillRect(-6, -3, 28, 3);
                    FillRect(6, 0, 3, 2);
                    AddTurret(14.5f, 0.5f);
                    AddSpikes(9.5f, 0.5f, 3);
                    spawnGo.position = new Vector2(-3f, 0.5f);
                    exitHatch = AddExitHatch(20.0f, 1.0f);
                    break;

                case 25: // Return to Sender: Reflected bolts open gates
                    FillRect(-6, -3, 28, 3);
                    AddTurret(8.5f, 0.5f);
                    var gate25 = AddGate(16.0f, 1.5f, false);
                    FillRect(16, 4, 3, 6);
                    AddBoltTarget(14.0f, 4.5f, new[] { gate25 });
                    spawnGo.position = new Vector2(-3f, 0.5f);
                    exitHatch = AddExitHatch(20.0f, 1.0f);
                    break;

                case 26: // Shutters: Timed gates
                    FillRect(-6, -3, 30, 3);
                    AddGate(6.0f, 1.5f, true, 1.8f, 1.8f, 0f);
                    AddGate(12.0f, 1.5f, true, 1.8f, 1.8f, 0.9f);
                    AddGate(18.0f, 1.5f, true, 1.8f, 1.8f, 0.4f);
                    FillRect(5, 4, 15, 3);
                    spawnGo.position = new Vector2(-3f, 0.5f);
                    exitHatch = AddExitHatch(22.0f, 1.0f);
                    break;

                case 27: // Storm Lanes: Wind and bounce pads together
                    FillRect(-6, -3, 8, 3);
                    AddWindZone(12f, 5f, 16f, 12f, 14f);
                    FillRect(3, -3, 3, 2);
                    AddBouncePad(4.5f, -0.5f, new Vector2(0f, 17f));
                    FillRect(10, 0, 3, 2);
                    AddBouncePad(11.5f, 2.5f, new Vector2(0f, 17f));
                    FillRect(16, 6, 4, 2);
                    FillRect(20, 3, 4, 2);
                    AddBouncePad(22.0f, 5.5f, new Vector2(0f, 17f));
                    FillRect(25, 10, 8, 3);
                    spawnGo.position = new Vector2(-2.5f, 0.5f);
                    exitHatch = AddExitHatch(29.5f, 14.0f);
                    break;

                case 28: // No Ground: Orbs only, no reload surfaces
                    FillRect(-6, -3, 7, 3);
                    FillRect(1, -3, 24, 3);
                    AddOilSlick(1.5f, 0.5f, 23);
                    AddOrb(5.5f, 3.0f);
                    AddOrb(10.5f, 3.5f);
                    AddOrb(15.5f, 3.0f);
                    AddOrb(20.5f, 3.5f);
                    FillRect(25, -3, 7, 4);
                    spawnGo.position = new Vector2(-2.5f, 0.5f);
                    exitHatch = AddExitHatch(28.5f, 2.0f);
                    break;

                case 29: // Gauntlet Run: Every World 3 idea
                    FillRect(-6, -3, 10, 3);
                    AddWindZone(14f, 4f, 18f, 10f, -10f);
                    AddBouncePad(5.5f, -0.5f, new Vector2(2f, 16f));
                    FillRect(9, 4, 8, 2);
                    AddOilSlick(9.5f, 6.5f, 7);
                    AddOrb(18.5f, 7.0f);
                    FillRect(21, 3, 12, 2);
                    AddTurret(25.0f, 5.5f);
                    var gate29 = AddGate(30.0f, 6.5f, false);
                    FillRect(30, 9, 2, 5);
                    AddBoltTarget(28.0f, 8.5f, new[] { gate29 });
                    FillRect(33, 3, 7, 3);
                    spawnGo.position = new Vector2(-2.5f, 0.5f);
                    exitHatch = AddExitHatch(37.5f, 7.0f);
                    break;

                case 30: // Lightning Rod: Finale climb up the storm tower, 3 checkpoints
                default:
                    FillRect(-5, -3, 14, 3);
                    FillRect(-5, 0, 2, 36);
                    FillRect(10, 0, 2, 34);
                    AddWindZone(3f, 16f, 14f, 28f, -8f);
                    AddBouncePad(4.5f, 0.5f, new Vector2(0f, 16f));
                    FillRect(-3, 6, 7, 2);
                    AddCheckpoint(0f, 8.0f);
                    AddOilSlick(1.5f, 8.5f, 2);
                    AddOrb(6.5f, 10.5f);
                    // Step ledges: checkpoint 1 -> 2 (top 8 -> 15) and 2 -> 3 (top 15 -> 23) each need more than
                    // two stacked shots (~6.6 units), and the orb below sits under the checkpoint-2 ceiling.
                    AddOneWay(1.0f, 11.5f);
                    AddOneWay(6.0f, 18.5f);
                    FillRect(4, 13, 6, 2);
                    AddCheckpoint(7f, 15.0f);
                    AddTurret(6f, 15.5f);
                    var gate30 = AddGate(2f, 19.5f, false);
                    // Target sits below the gate's bottom edge (y 18.0) so a deflected bolt can reach it; at y 18 the gate blocked it.
                    AddBoltTarget(0f, 17.0f, new[] { gate30 });
                    FillRect(-3, 21, 7, 2);
                    AddCheckpoint(0f, 23.0f);
                    AddBouncePad(2.5f, 23.5f, new Vector2(0f, 16f));
                    AddOrb(6.0f, 28.0f);
                    // Checkpoint 3 -> exit is ~12 units; bounce pad + orb peak near y 31.6, short of the exit ledge (top 35).
                    AddOneWay(7.5f, 30.5f);
                    FillRect(10, 32, 10, 3);
                    spawnGo.position = new Vector2(-1.5f, 0.5f);
                    exitHatch = AddExitHatch(16.5f, 36.0f);
                    panFirst = true; panTarget = new Vector3(6f, 32f, 0f);
                    killY = -14f;
                    break;
            }

            // Kill Line trigger strip below level
            var killStrip = new GameObject("KillLine", typeof(BoxCollider2D), typeof(KillZone));
            killStrip.transform.SetParent(propsRoot, false);
            killStrip.layer = hazardLayer;
            killStrip.tag = "KillZone";
            killStrip.transform.position = new Vector3(12f, killY, 0f);
            var kcol = killStrip.GetComponent<BoxCollider2D>();
            kcol.isTrigger = true;
            kcol.size = new Vector2(180f, 2f);

            // 5-death Hint Arrow (hidden by default until 5 consecutive deaths)
            GameObject hintGo = null;
            if (ctx.HintArrowSprite != null)
            {
                hintGo = new GameObject("FiveDeathHintArrow", typeof(SpriteRenderer));
                hintGo.transform.SetParent(root.transform, false);
                Vector2 hPos = firstShotHintPos != Vector2.zero ? firstShotHintPos : (Vector2)spawnGo.position + Vector2.down * 0.2f;
                hintGo.transform.position = hPos;
                hintGo.transform.rotation = Quaternion.Euler(0f, 0f, firstShotHintAngle);
                hintGo.transform.localScale = Vector3.one * 0.7f;
                var hsr = hintGo.GetComponent<SpriteRenderer>();
                hsr.sprite = ctx.HintArrowSprite;
                hsr.sortingLayerName = "VFX";
                hintGo.SetActive(false);
            }

            Transform panTf = null;
            if (panFirst)
            {
                var pgo = new GameObject("PanTarget");
                pgo.transform.SetParent(root.transform, false);
                pgo.transform.position = panTarget;
                panTf = pgo.transform;
            }

            root.Configure(def, spawnGo, killY, exitHatch, checkpoints.ToArray(), panFirst, panTf, hintGo);
        }

        private static void CreateParallax(int worldIdx, BuildContext ctx)
        {
            var bgRoot = new GameObject("Background").transform;
            CreateParallaxStrip(bgRoot, "BgFar", ctx.FarBgs[worldIdx], "BackgroundFar", 0.10f, 0);
            CreateParallaxStrip(bgRoot, "BgMid", ctx.MidBgs[worldIdx], "BackgroundMid", 0.30f, 1);
        }

        private static void CreateParallaxStrip(Transform parent, string name, Sprite spr, string sortingLayer, float factor, int order)
        {
            if (spr == null) return;
            var holder = new GameObject(name, typeof(ParallaxLayer));
            holder.transform.SetParent(parent, false);
            holder.GetComponent<ParallaxLayer>().Configure(factor, 16f);

            for (int i = -1; i <= 2; i++)
            {
                var tile = new GameObject($"Tile_{i}", typeof(SpriteRenderer));
                tile.transform.SetParent(holder.transform, false);
                tile.transform.localPosition = new Vector3(i * 16f, 3f, 20f);
                tile.transform.localScale = Vector3.one * 1.4f;
                var sr = tile.GetComponent<SpriteRenderer>();
                sr.sprite = spr;
                sr.sortingLayerName = sortingLayer;
                sr.sortingOrder = order;
            }
        }
    }
}
