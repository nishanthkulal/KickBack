using System;
using System.IO;
using Kickback.Save;
using NUnit.Framework;
using Portfolio.Core.Save;

namespace Kickback.Tests.EditMode
{
    public class ProgressServiceTests
    {
        private string _tempDir;

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "KickbackTest_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, true);
        }

        [Test]
        public void SaveLoad_KeepsBestTimeOnly()
        {
            var save = new JsonSaveService(_tempDir);
            var prog = new ProgressService(save, _tempDir);

            prog.RecordLevelClear("L01", 12.0f, 8.0f, 13.0f, out int s1, out bool best1, out _);
            Assert.AreEqual(2, s1);
            Assert.IsTrue(best1);

            // Slower run should not overwrite bestTime
            prog.RecordLevelClear("L01", 18.0f, 8.0f, 13.0f, out int s2, out bool best2, out float prev2);
            Assert.AreEqual(1, s2);
            Assert.IsFalse(best2);
            Assert.AreEqual(12.0f, prev2, 0.001f);

            // Reload from disk
            var progReloaded = new ProgressService(new JsonSaveService(_tempDir), _tempDir);
            var entry = progReloaded.GetEntry("L01");
            Assert.IsNotNull(entry);
            Assert.AreEqual(12.0f, entry.bestTime, 0.001f);
            Assert.AreEqual(2, entry.stars);
        }

        [Test]
        public void UnlockRules_WorldsAndGauntlet()
        {
            var save = new JsonSaveService(_tempDir);
            var prog = new ProgressService(save, _tempDir);

            Assert.IsTrue(prog.IsWorldUnlocked(1));
            Assert.IsFalse(prog.IsWorldUnlocked(2));
            Assert.IsFalse(prog.IsWorldUnlocked(3));
            Assert.IsFalse(prog.IsGauntletUnlocked);

            prog.RecordLevelClear("L10", 30f, 40f, 60f, out _, out _, out _);
            Assert.IsTrue(prog.IsWorldUnlocked(2));
            Assert.IsFalse(prog.IsWorldUnlocked(3));

            prog.RecordLevelClear("L20", 30f, 40f, 60f, out _, out _, out _);
            Assert.IsTrue(prog.IsWorldUnlocked(3));

            prog.RecordLevelClear("L30", 50f, 60f, 90f, out _, out _, out _);
            Assert.IsTrue(prog.IsGauntletUnlocked);
        }

        [Test]
        public void CorruptedFile_FallsBackToDefaults()
        {
            File.WriteAllText(Path.Combine(_tempDir, "kickback_progress.json"), "{ this is not valid json !!!");
            var save = new JsonSaveService(_tempDir);
            var prog = new ProgressService(save, _tempDir);
            Assert.AreEqual(0, prog.TotalStars);
            Assert.IsTrue(prog.IsWorldUnlocked(1));
            Assert.IsFalse(prog.IsWorldUnlocked(2));
        }
    }
}
