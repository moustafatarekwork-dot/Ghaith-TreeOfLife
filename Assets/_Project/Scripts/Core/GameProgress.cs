using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ghaith.Core
{
    /// <summary>
    /// Saved player progress: collected seeds, completed missions, unlocked levels.
    /// Stored locally as JSON in PlayerPrefs so it survives scene changes and restarts.
    /// </summary>
    [Serializable]
    public class ProgressData
    {
        public List<string> collectedSeeds = new List<string>();
        public List<string> completedMissions = new List<string>();
        public int highestUnlockedLevel = 1;
    }

    public static class GameProgress
    {
        private const string SaveKey = "ghaith_progress_v1";
        private static ProgressData _data;

        public static event Action Changed;

        public static ProgressData Data
        {
            get
            {
                if (_data == null) Load();
                return _data;
            }
        }

        public static bool HasSave => PlayerPrefs.HasKey(SaveKey);

        public static void Load()
        {
            string json = PlayerPrefs.GetString(SaveKey, string.Empty);
            _data = string.IsNullOrEmpty(json) ? new ProgressData() : JsonUtility.FromJson<ProgressData>(json);
            if (_data == null) _data = new ProgressData();
        }

        public static void Save()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static void ResetAll()
        {
            _data = new ProgressData();
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static bool HasSeed(string seedId) => Data.collectedSeeds.Contains(seedId);

        public static void AddSeed(string seedId)
        {
            if (HasSeed(seedId)) return;
            Data.collectedSeeds.Add(seedId);
            Save();
        }

        public static bool IsMissionComplete(string missionId) => Data.completedMissions.Contains(missionId);

        public static void CompleteMission(string missionId, int unlockLevel)
        {
            if (!Data.completedMissions.Contains(missionId)) Data.completedMissions.Add(missionId);
            if (unlockLevel > Data.highestUnlockedLevel) Data.highestUnlockedLevel = unlockLevel;
            Save();
        }
    }
}
