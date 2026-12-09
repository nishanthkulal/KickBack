using System;
using Kickback.Save;
using Portfolio.Core.Scenes;
using UnityEngine;

namespace Kickback.Level
{
    /// <summary>Chains a world's 10 levels in one run with 5 lives. Losing all 5 raises RunOver (GameOver).</summary>
    public class GauntletRun : MonoBehaviour
    {
        public const int MaxLives = 5;

        private GameCatalog _catalog;
        private WorldDefinition _world;
        private int _currentIndex;
        private int _livesRemaining;
        private float _totalTime;
        private int _levelsCleared;
        private bool _isActive;

        public bool IsActive => _isActive;
        public int LivesRemaining => _livesRemaining;
        public int LevelsCleared => _levelsCleared;
        public float TotalTime => _totalTime;
        public int WorldIndex => _world != null ? _world.worldIndex : 1;

        public event Action<int> LivesChanged;
        public event Action<bool> RunOver;

        public void Initialize(GameCatalog catalog)
        {
            _catalog = catalog;
        }

        public void StartWorldRun(int worldIndex)
        {
            if (_catalog == null) return;
            _world = _catalog.GetWorld(worldIndex);
            if (_world == null || _world.levels == null || _world.levels.Length == 0) return;

            _isActive = true;
            _currentIndex = 0;
            _livesRemaining = MaxLives;
            _totalTime = 0f;
            _levelsCleared = 0;
            LivesChanged?.Invoke(_livesRemaining);

            LoadCurrentLevel();
        }

        public void RetryRun()
        {
            if (_world != null)
            {
                StartWorldRun(_world.worldIndex);
            }
        }

        public void AbortRun()
        {
            _isActive = false;
        }

        public void ConsumeLife()
        {
            if (!_isActive) return;
            _livesRemaining = Mathf.Max(0, _livesRemaining - 1);
            LivesChanged?.Invoke(_livesRemaining);

            if (_livesRemaining <= 0)
            {
                FinishRun(false);
            }
        }

        public void OnLevelCleared(float levelTime)
        {
            if (!_isActive) return;
            _totalTime += levelTime;
            _levelsCleared++;
            _currentIndex++;

            if (_world != null && _currentIndex < _world.levels.Length)
            {
                LoadCurrentLevel();
            }
            else
            {
                FinishRun(true);
            }
        }

        private void LoadCurrentLevel()
        {
            var lvl = _world.levels[_currentIndex];
            if (lvl != null && ServiceLocator.TryGet<SceneLoader>(out var loader))
            {
                loader.LoadScene(lvl.sceneName);
            }
        }

        private void FinishRun(bool victory)
        {
            _isActive = false;
            if (ServiceLocator.TryGet<ProgressService>(out var progress) && _world != null)
            {
                progress.RecordGauntletRun(_world.worldIndex, _levelsCleared, _totalTime, victory);
            }
            if (ServiceLocator.TryGet<GameStateMachine>(out var gsm))
            {
                gsm.SetState(GameState.GameOver);
            }
            RunOver?.Invoke(victory);
        }
    }
}
