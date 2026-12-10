using System;
using System.Collections;
using Kickback.Hazards;
using Kickback.Player;
using Kickback.Save;
using Portfolio.Core.Audio;
using Portfolio.Core.Events;
using Portfolio.Core.Save;
using Portfolio.Core.Scenes;
using UnityEngine;

namespace Kickback.Level
{
    /// <summary>Runs level timer, death counter, assist flag, resettable props, and completion result emission.</summary>
    public class LevelSession : MonoBehaviour
    {
        [SerializeField] private LevelRoot levelRoot;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private RecoilMotor playerMotor;
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private LevelResultEventChannel levelCompletedChannel;
        [SerializeField] private IntEventChannel deathCountChannel;
        [SerializeField] private VoidEventChannel sessionRestartedChannel;

        private float _elapsedTime;
        private int _deaths;
        private int _consecutiveDeaths;
        private bool _usedAssist;
        private bool _running;
        private bool _completed;

        private Crate[] _crates;
        private GlassPane[] _glassPanes;
        private AmmoOrb[] _orbs;
        private RisingKillZone[] _risingZones;
        private BoltTarget[] _boltTargets;
        private Gate[] _gates;

        public float ElapsedTime => _elapsedTime;
        public int Deaths => _deaths;
        public bool IsCompleted => _completed;
        public LevelRoot Root => levelRoot;

        public event Action<float> TimeUpdated;
        public event Action<int> DeathsChanged;
        public event Action<LevelCompletionResult> Completed;

        public void Configure(
            LevelRoot root,
            PlayerHealth health,
            RecoilMotor motor,
            PlayerInputReader reader,
            LevelResultEventChannel completedEv,
            IntEventChannel deathEv = null,
            VoidEventChannel restartEv = null)
        {
            levelRoot = root;
            playerHealth = health;
            playerMotor = motor;
            inputReader = reader;
            levelCompletedChannel = completedEv;
            deathCountChannel = deathEv;
            sessionRestartedChannel = restartEv;
        }

        private void Start()
        {
            if (levelRoot == null) levelRoot = FindFirstObjectByType<LevelRoot>();
            if (playerHealth == null) playerHealth = FindFirstObjectByType<PlayerHealth>();
            if (playerMotor == null) playerMotor = FindFirstObjectByType<RecoilMotor>();
            if (inputReader == null) inputReader = FindFirstObjectByType<PlayerInputReader>();

            _crates = FindObjectsByType<Crate>(FindObjectsSortMode.None);
            _glassPanes = FindObjectsByType<GlassPane>(FindObjectsSortMode.None);
            _orbs = FindObjectsByType<AmmoOrb>(FindObjectsSortMode.None);
            _risingZones = FindObjectsByType<RisingKillZone>(FindObjectsSortMode.None);
            _boltTargets = FindObjectsByType<BoltTarget>(FindObjectsSortMode.None);
            _gates = FindObjectsByType<Gate>(FindObjectsSortMode.None);

            SubscribeEvents(true);
            BeginSession();
        }

        private void OnDestroy()
        {
            SubscribeEvents(false);
        }

        private void SubscribeEvents(bool sub)
        {
            if (playerHealth != null)
            {
                if (sub)
                {
                    playerHealth.PlayerDied += OnPlayerDied;
                    playerHealth.PlayerRespawned += OnPlayerRespawned;
                }
                else
                {
                    playerHealth.PlayerDied -= OnPlayerDied;
                    playerHealth.PlayerRespawned -= OnPlayerRespawned;
                }
            }
            if (levelRoot != null && levelRoot.ExitHatch != null)
            {
                if (sub) levelRoot.ExitHatch.Touched += OnHatchTouched;
                else levelRoot.ExitHatch.Touched -= OnHatchTouched;
            }
            if (inputReader != null)
            {
                if (sub)
                {
                    inputReader.QuickRestartPressed += QuickRestart;
                    inputReader.PausePressed += TogglePause;
                }
                else
                {
                    inputReader.QuickRestartPressed -= QuickRestart;
                    inputReader.PausePressed -= TogglePause;
                }
            }
            if (ServiceLocator.TryGet<GameStateMachine>(out var gsm))
            {
                if (sub) gsm.StateChanged += OnGameStateChanged;
                else gsm.StateChanged -= OnGameStateChanged;
            }
        }

        private void OnGameStateChanged(GameState prev, GameState next)
        {
            // The state machine turns the Gameplay map off while paused; keep Pause itself alive so Esc / Start resumes.
            inputReader?.SetPauseActionEnabled(next == GameState.Paused);
        }

        private void BeginSession()
        {
            _elapsedTime = 0f;
            _completed = false;
            _running = true;
            EvaluateAssistFlag();

            if (levelRoot != null)
            {
                playerHealth?.SetSpawnContext(levelRoot.SpawnPosition, levelRoot.KillLineHeight);
                playerMotor?.TeleportTo(levelRoot.SpawnPosition);
                levelRoot.SetHintArrowVisible(false);

                if (levelRoot.Definition != null && levelRoot.Definition.musicTrack != null &&
                    ServiceLocator.TryGet<IAudioService>(out var audio))
                {
                    audio.PlayMusic(levelRoot.Definition.musicTrack);
                }
            }

            if (ServiceLocator.TryGet<GameStateMachine>(out var gsm))
            {
                ApplyAssistTimeScale(gsm);
                gsm.SetState(GameState.Playing);
            }

            if (levelRoot != null && levelRoot.PanRouteOnFirstPlay && levelRoot.PanTargetPoint != null &&
                ServiceLocator.TryGet<ProgressService>(out var prog) && levelRoot.Definition != null &&
                !prog.IsLevelCleared(levelRoot.Definition.id))
            {
                StartCoroutine(FirstPlayPanRoutine());
            }
        }

        private void Update()
        {
            if (!_running || _completed) return;
            if (ServiceLocator.TryGet<GameStateMachine>(out var gsm) && gsm.CurrentState != GameState.Playing) return;

            EvaluateAssistFlag();
            _elapsedTime += Time.deltaTime;
            TimeUpdated?.Invoke(_elapsedTime);
        }

        private void EvaluateAssistFlag()
        {
            if (ServiceLocator.TryGet<ISettingsService>(out var settings))
            {
                var c = settings.Current;
                if (c.assistTrajectory || c.assistSlowSpeed || c.assistExtraShell)
                {
                    _usedAssist = true;
                }
                if (ServiceLocator.TryGet<GameStateMachine>(out var gsm))
                {
                    ApplyAssistTimeScale(gsm);
                }
            }
        }

        private void ApplyAssistTimeScale(GameStateMachine gsm)
        {
            if (ServiceLocator.TryGet<ISettingsService>(out var settings) && settings.Current.assistSlowSpeed)
            {
                gsm.GameplayTimeScale = 0.80f;
            }
            else
            {
                gsm.GameplayTimeScale = 1.0f;
            }
            gsm.RefreshTimeScale();
        }

        private void OnPlayerDied()
        {
            _deaths++;
            _consecutiveDeaths++;
            DeathsChanged?.Invoke(_deaths);
            if (deathCountChannel != null) deathCountChannel.Raise(_deaths);

            if (ServiceLocator.TryGet<GauntletRun>(out var gauntlet) && gauntlet.IsActive)
            {
                gauntlet.ConsumeLife();
            }

            if (ServiceLocator.TryGet<GameStateMachine>(out var gsm) && gsm.CurrentState == GameState.Playing)
            {
                gsm.SetState(GameState.DeathCard);
            }
        }

        private void OnPlayerRespawned()
        {
            // Reset rising lava safely below respawn point on checkpoint/respawn
            if (_risingZones != null && playerHealth != null)
            {
                float safeY = playerMotor != null ? playerMotor.transform.position.y : 0f;
                foreach (var rz in _risingZones)
                {
                    if (rz != null) rz.ResetBelowPoint(safeY);
                }
            }

            if (levelRoot != null && _consecutiveDeaths >= 5)
            {
                levelRoot.SetHintArrowVisible(true);
            }

            if (ServiceLocator.TryGet<GameStateMachine>(out var gsm) && gsm.CurrentState == GameState.DeathCard)
            {
                gsm.SetState(GameState.Playing);
            }
        }

        public void QuickRestart()
        {
            if (_completed) return;
            _elapsedTime = 0f;
            _running = true;
            // Per GDD page 10: Quick restart resets level and timer to 0 while keeping death count
            TimeUpdated?.Invoke(_elapsedTime);

            if (levelRoot != null)
            {
                if (levelRoot.Checkpoints != null)
                {
                    foreach (var cp in levelRoot.Checkpoints)
                    {
                        if (cp != null) cp.ResetCheckpoint();
                    }
                }
                levelRoot.ExitHatch?.ResetHatch();
                playerHealth?.SetLevelFinished(false);
                playerHealth?.SetSpawnContext(levelRoot.SpawnPosition, levelRoot.KillLineHeight);
                playerHealth?.RespawnNow();
            }

            ResetWorldProps();
            sessionRestartedChannel?.Raise();

            if (ServiceLocator.TryGet<GameStateMachine>(out var gsm))
            {
                gsm.SetState(GameState.Playing);
            }
        }

        private void ResetWorldProps()
        {
            if (_crates != null) foreach (var c in _crates) if (c != null) c.ResetCrate();
            if (_glassPanes != null) foreach (var g in _glassPanes) if (g != null) g.ResetGlass();
            if (_orbs != null) foreach (var o in _orbs) if (o != null) o.ResetOrb();
            if (_risingZones != null) foreach (var r in _risingZones) if (r != null) r.ResetToStart();
            if (_boltTargets != null) foreach (var t in _boltTargets) if (t != null) t.ResetTarget();
            if (_gates != null) foreach (var gt in _gates) if (gt != null) gt.ResetGate();
        }

        private void TogglePause()
        {
            if (_completed) return;
            if (!ServiceLocator.TryGet<GameStateMachine>(out var gsm)) return;

            if (gsm.CurrentState == GameState.Playing)
            {
                gsm.SetState(GameState.Paused);
            }
            else if (gsm.CurrentState == GameState.Paused)
            {
                gsm.SetState(GameState.Playing);
            }
        }

        private void OnHatchTouched()
        {
            if (_completed) return;
            _completed = true;
            _running = false;
            _consecutiveDeaths = 0;

            if (_risingZones != null)
            {
                foreach (var rz in _risingZones) if (rz != null) rz.Stop();
            }

            var def = levelRoot != null ? levelRoot.Definition : null;
            string levelId = def != null ? def.id : "L01";
            int levelNum = def != null ? def.levelNumber : 1;
            float gold = def != null ? def.goldTime : 10f;
            float silver = def != null ? def.silverTime : 16f;

            int stars = StarCalculator.CalculateStars(_elapsedTime, gold, silver);
            bool isNewBest = false;
            float prevBest = 0f;

            if (ServiceLocator.TryGet<ProgressService>(out var progress))
            {
                progress.RecordLevelClear(levelId, _elapsedTime, gold, silver, out stars, out isNewBest, out prevBest);
                progress.LogPlaytestCsv(levelId, _deaths, _elapsedTime, true);
            }

            bool isGauntlet = ServiceLocator.TryGet<GauntletRun>(out var gauntlet) && gauntlet.IsActive;
            var result = new LevelCompletionResult
            {
                LevelId = levelId,
                LevelNumber = levelNum,
                ClearTime = _elapsedTime,
                Deaths = _deaths,
                UsedAssist = _usedAssist,
                StarsEarned = stars,
                IsNewBest = isNewBest,
                PreviousBestTime = prevBest,
                GoldTime = gold,
                SilverTime = silver,
                IsGauntlet = isGauntlet
            };

            StartCoroutine(EmitCompletionAfterHatchAnim(result, isGauntlet, gauntlet));
        }

        private IEnumerator EmitCompletionAfterHatchAnim(LevelCompletionResult result, bool isGauntlet, GauntletRun gauntlet)
        {
            yield return new WaitForSecondsRealtime(0.45f);
            if (isGauntlet && gauntlet != null)
            {
                gauntlet.OnLevelCleared(result.ClearTime);
                yield break;
            }

            if (ServiceLocator.TryGet<GameStateMachine>(out var gsm))
            {
                gsm.SetState(GameState.LevelComplete);
            }
            Completed?.Invoke(result);
            if (levelCompletedChannel != null) levelCompletedChannel.Raise(result);
        }

        private IEnumerator FirstPlayPanRoutine()
        {
            playerMotor?.SetControlsLocked(true);
            var target = levelRoot.PanTargetPoint;
            var cam = Camera.main;
            if (cam != null && target != null)
            {
                Vector3 orig = cam.transform.position;
                Vector3 dest = new Vector3(target.position.x, target.position.y, orig.z);
                float t = 0f;
                while (t < 0.75f)
                {
                    t += Time.deltaTime;
                    cam.transform.position = Vector3.Lerp(orig, dest, t / 0.75f);
                    yield return null;
                }
                t = 0f;
                while (t < 0.75f)
                {
                    t += Time.deltaTime;
                    cam.transform.position = Vector3.Lerp(dest, orig, t / 0.75f);
                    yield return null;
                }
            }
            playerMotor?.SetControlsLocked(false);
        }
    }
}
