using System.Collections;
using Portfolio.Core.Scenes;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Kickback.Tests.PlayMode
{
    public class PausePlayTests
    {
        [UnityTest]
        public IEnumerator PauseSetsTimeScaleZero_AndResumeRestores()
        {
            var go = new GameObject("GSM");
            var gsm = go.AddComponent<GameStateMachine>();
            gsm.GameplayTimeScale = 1.0f;

            gsm.SetState(GameState.Playing);
            yield return null;
            Assert.AreEqual(1.0f, Time.timeScale, 0.001f);

            gsm.SetState(GameState.Paused);
            yield return null;
            Assert.AreEqual(0.0f, Time.timeScale, 0.001f);

            gsm.SetState(GameState.Playing);
            yield return null;
            Assert.AreEqual(1.0f, Time.timeScale, 0.001f);

            Time.timeScale = 1f;
            Object.Destroy(go);
        }
    }
}
