using System;
using System.Collections.Generic;
using System.IO;
using Portfolio.Core.Save;
using UnityEngine;

namespace Kickback.Save
{
    [Serializable]
    public class LevelProgressEntry
    {
        public string levelId;
        public bool cleared;
        public float bestTime;
        public int stars;
    }

    [Serializable]
    public class GauntletWorldBest
    {
        public int worldIndex;
        public int bestLevelsCleared;
        public float bestTotalTime;
        public bool completed;
    }

    [Serializable]
    public class KickbackSaveData
    {
        public List<LevelProgressEntry> levels = new List<LevelProgressEntry>();
        public List<GauntletWorldBest> gauntletBests = new List<GauntletWorldBest>();
    }

    /// <summary>Tracks campaign clears, best times, star counts, unlocks, and CSV playtest logs.</summary>
    public class ProgressService
    {
        private const string SaveKey = "kickback_progress";
        private readonly ISaveService _save;
        private readonly string _telemetryCsvPath;
        private KickbackSaveData _data;

        public event Action Changed;

        public ProgressService(ISaveService saveService, string telemetryDirectory = null)
        {
            _save = saveService;
            _data = _save.Load<KickbackSaveData>(SaveKey) ?? new KickbackSaveData();
            if (_data.levels == null) _data.levels = new List<LevelProgressEntry>();
            if (_data.gauntletBests == null) _data.gauntletBests = new List<GauntletWorldBest>();

            string dir = string.IsNullOrEmpty(telemetryDirectory) ? Application.persistentDataPath : telemetryDirectory;
            _telemetryCsvPath = Path.Combine(dir, "kickback_playtest_log.csv");
        }

        public int TotalStars
        {
            get
            {
                int sum = 0;
                foreach (var entry in _data.levels) sum += entry.stars;
                return sum;
            }
        }

        public bool IsGoldCannonUnlocked => TotalStars >= 60;
        public bool IsFullCreditsUnlocked => TotalStars >= 90;
        public bool IsGauntletUnlocked => IsLevelCleared("L30") || IsLevelNumberCleared(30);

        public LevelProgressEntry GetEntry(string levelId)
        {
            return _data.levels.Find(e => e.levelId == levelId);
        }

        public bool IsLevelCleared(string levelId)
        {
            var e = GetEntry(levelId);
            return e != null && e.cleared;
        }

        public bool IsLevelNumberCleared(int levelNumber)
        {
            return IsLevelCleared($"L{levelNumber:00}");
        }

        public bool IsWorldUnlocked(int worldIndex)
        {
            if (worldIndex <= 1) return true;
            if (worldIndex == 2) return IsLevelCleared("L10");
            if (worldIndex == 3) return IsLevelCleared("L20");
            return false;
        }

        public bool IsLevelUnlocked(int levelNumber)
        {
            if (levelNumber <= 1) return true;
            if (levelNumber <= 10) return IsLevelNumberCleared(levelNumber - 1);
            if (levelNumber == 11) return IsWorldUnlocked(2);
            if (levelNumber <= 20) return IsLevelNumberCleared(levelNumber - 1);
            if (levelNumber == 21) return IsWorldUnlocked(3);
            if (levelNumber <= 30) return IsLevelNumberCleared(levelNumber - 1);
            return false;
        }

        public bool RecordLevelClear(string levelId, float clearTime, float goldTime, float silverTime, out int starsEarned, out bool isNewBest, out float prevBest)
        {
            starsEarned = StarCalculator.CalculateStars(clearTime, goldTime, silverTime);
            var entry = GetEntry(levelId);
            if (entry == null)
            {
                entry = new LevelProgressEntry
                {
                    levelId = levelId,
                    cleared = true,
                    bestTime = clearTime,
                    stars = starsEarned
                };
                _data.levels.Add(entry);
                isNewBest = true;
                prevBest = 0f;
            }
            else
            {
                prevBest = entry.bestTime;
                entry.cleared = true;
                isNewBest = entry.bestTime <= 0f || clearTime < entry.bestTime;
                if (isNewBest)
                {
                    entry.bestTime = clearTime;
                }
                if (starsEarned > entry.stars)
                {
                    entry.stars = starsEarned;
                }
            }

            _save.Save(SaveKey, _data);
            Changed?.Invoke();
            return true;
        }

        public GauntletWorldBest GetGauntletBest(int worldIndex)
        {
            return _data.gauntletBests.Find(g => g.worldIndex == worldIndex);
        }

        public void RecordGauntletRun(int worldIndex, int levelsCleared, float totalTime, bool completed)
        {
            var g = GetGauntletBest(worldIndex);
            if (g == null)
            {
                g = new GauntletWorldBest
                {
                    worldIndex = worldIndex,
                    bestLevelsCleared = levelsCleared,
                    bestTotalTime = totalTime,
                    completed = completed
                };
                _data.gauntletBests.Add(g);
            }
            else
            {
                if (levelsCleared > g.bestLevelsCleared || (levelsCleared == g.bestLevelsCleared && totalTime < g.bestTotalTime))
                {
                    g.bestLevelsCleared = levelsCleared;
                    g.bestTotalTime = totalTime;
                }
                if (completed) g.completed = true;
            }
            _save.Save(SaveKey, _data);
            Changed?.Invoke();
        }

        public void LogPlaytestCsv(string levelId, int deaths, float clearTime, bool completed)
        {
            try
            {
                bool writeHeader = !File.Exists(_telemetryCsvPath);
                using var sw = new StreamWriter(_telemetryCsvPath, true);
                if (writeHeader)
                {
                    sw.WriteLine("timestamp,level_id,deaths,time_seconds,completed");
                }
                sw.WriteLine($"{DateTime.UtcNow:O},{levelId},{deaths},{clearTime:F2},{completed}");
            }
            catch
            {
                // Ignore non-writable platforms (e.g. WebGL sandbox)
            }
        }

        public void ResetAllProgress()
        {
            _data = new KickbackSaveData();
            _save.Save(SaveKey, _data);
            Changed?.Invoke();
        }
    }
}
