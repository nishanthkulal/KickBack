using System;
using System.Collections;
using Portfolio.Core.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Portfolio.Core.Scenes
{
    /// <summary>Loads scenes asynchronously behind a 0.35s close / 0.35s open circular iris wipe.</summary>
    public class SceneLoader : MonoBehaviour
    {
        private IrisTransitionView _iris;
        private bool _isLoading;

        public bool IsLoading => _isLoading;

        public void SetIrisView(IrisTransitionView iris)
        {
            _iris = iris;
        }

        public void LoadScene(string sceneName, Vector2? irisViewportCenter = null, Action onSceneReady = null, bool skipClose = false)
        {
            if (_isLoading) return;
            StartCoroutine(LoadRoutine(sceneName, irisViewportCenter ?? new Vector2(0.5f, 0.5f), onSceneReady, skipClose));
        }

        private IEnumerator LoadRoutine(string sceneName, Vector2 center, Action onSceneReady, bool skipClose)
        {
            _isLoading = true;
            if (!skipClose && _iris != null)
            {
                yield return _iris.CloseRoutine(center, 0.35f);
            }

            Time.timeScale = 1f;
            var op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            while (op != null && !op.isDone)
            {
                yield return null;
            }

            yield return null;
            onSceneReady?.Invoke();

            if (_iris != null)
            {
                yield return _iris.OpenRoutine(new Vector2(0.5f, 0.5f), 0.35f);
            }
            _isLoading = false;
        }
    }
}
