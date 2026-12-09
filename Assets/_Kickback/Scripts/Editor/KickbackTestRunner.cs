using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Kickback.Editor
{
    /// <summary>Runs EditMode and PlayMode automated tests via TestRunnerApi and writes results to Logs/KickbackTestResults.txt.</summary>
    [InitializeOnLoad]
    public static class KickbackTestRunner
    {
        private const string FlagPath = "Logs/RunTestsOnce.flag";
        private const string ResultPath = "Logs/KickbackTestResults.txt";

        static KickbackTestRunner()
        {
            if (File.Exists(FlagPath) && !Application.isBatchMode)
            {
                File.Delete(FlagPath);
                EditorApplication.delayCall += RunAllTests;
            }
        }

        [MenuItem("Kickback/Run All Automated Tests")]
        public static void RunAllTests()
        {
            KickbackAssetImporter.ApplyAllImportSettingsAndAtlases();
            var sb = new StringBuilder();
            sb.AppendLine("=== KICKBACK AUTOMATED TEST RUN ===");
            RunMode(TestMode.EditMode, sb, () =>
            {
                RunMode(TestMode.PlayMode, sb, () =>
                {
                    File.WriteAllText(ResultPath, sb.ToString());
                    Debug.Log($"[KickbackTestRunner] Finished all tests. See {ResultPath}\n{sb}");
                });
            });
        }

        private static void RunMode(TestMode mode, StringBuilder sb, System.Action onFinished)
        {
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            CallbackReceiver cb = null;
            cb = new CallbackReceiver(mode, sb, () =>
            {
                if (cb != null) api.UnregisterCallbacks(cb);
                Object.DestroyImmediate(api);
                onFinished?.Invoke();
            });
            api.RegisterCallbacks(cb);
            api.Execute(new ExecutionSettings(new Filter { testMode = mode }));
        }

        private class CallbackReceiver : ICallbacks
        {
            private readonly TestMode _mode;
            private readonly StringBuilder _sb;
            private readonly System.Action _onDone;

            public CallbackReceiver(TestMode mode, StringBuilder sb, System.Action onDone)
            {
                _mode = mode;
                _sb = sb;
                _onDone = onDone;
            }

            public void RunStarted(ITestAdaptor testsToRun) { }

            public void RunFinished(ITestResultAdaptor result)
            {
                _sb.AppendLine($"[{_mode}] Pass: {result.PassCount}, Fail: {result.FailCount}, Skip: {result.SkipCount}, Inconclusive: {result.InconclusiveCount}, Duration: {result.Duration:F2}s");
                DumpFailures(result);
                _onDone?.Invoke();
            }

            private void DumpFailures(ITestResultAdaptor node)
            {
                if (!node.HasChildren && node.TestStatus == TestStatus.Failed)
                {
                    _sb.AppendLine($"  FAIL: {node.FullName} -> {node.Message}\n{node.StackTrace}");
                }
                if (node.Children != null)
                {
                    foreach (var c in node.Children) DumpFailures(c);
                }
            }

            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }
        }
    }
}
