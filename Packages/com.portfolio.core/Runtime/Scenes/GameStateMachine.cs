using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Portfolio.Core.Scenes
{
    public enum GameState
    {
        Boot,
        Title,
        MainMenu,
        LevelSelect,
        Playing,
        Paused,
        DeathCard,
        LevelComplete,
        GameOver,
        Settings
    }

    /// <summary>Manages the 10 game states, time scale (including assist 80% speed), and InputSystem action maps.</summary>
    public class GameStateMachine : MonoBehaviour
    {
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private string gameplayMapName = "Gameplay";
        [SerializeField] private string uiMapName = "UI";

        public GameState CurrentState { get; private set; } = GameState.Boot;
        public GameState PreviousState { get; private set; } = GameState.Boot;
        public float GameplayTimeScale { get; set; } = 1f;

        public event Action<GameState, GameState> StateChanged;

        public void SetInputActions(InputActionAsset asset)
        {
            inputActions = asset;
            ApplyInputMap(CurrentState);
        }

        public void SetState(GameState next)
        {
            if (CurrentState == next) return;
            PreviousState = CurrentState;
            CurrentState = next;

            ApplyTimeScale(next);
            ApplyInputMap(next);

            StateChanged?.Invoke(PreviousState, CurrentState);
        }

        public void RefreshTimeScale()
        {
            ApplyTimeScale(CurrentState);
        }

        private void ApplyTimeScale(GameState state)
        {
            switch (state)
            {
                case GameState.Paused:
                case GameState.Settings:
                case GameState.LevelComplete:
                case GameState.GameOver:
                    Time.timeScale = 0f;
                    break;
                case GameState.Playing:
                case GameState.DeathCard:
                    Time.timeScale = Mathf.Clamp(GameplayTimeScale, 0.1f, 2f);
                    break;
                default:
                    Time.timeScale = 1f;
                    break;
            }
        }

        private void ApplyInputMap(GameState state)
        {
            if (inputActions == null) return;
            var gameplayMap = inputActions.FindActionMap(gameplayMapName, false);
            var uiMap = inputActions.FindActionMap(uiMapName, false);

            bool enableGameplay = state == GameState.Playing;
            if (enableGameplay)
            {
                uiMap?.Disable();
                gameplayMap?.Enable();
            }
            else
            {
                gameplayMap?.Disable();
                uiMap?.Enable();
            }
        }
    }
}
