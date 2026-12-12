using System;
using System.Collections.Generic;
using UnityEngine;

namespace HaloHaloRush
{
    [Serializable]
    public class RunRecord
    {
        public int level;
        public bool won;
        public int stars;
        public float timeUsed;
        public int collected;
        public int required;
        public string reason;
        public string date;
    }

    [Serializable]
    class RunHistory
    {
        public List<RunRecord> runs = new List<RunRecord>();
    }

    public static class SaveSystem
    {
        const string UnlockedKey = "HHR_Unlocked";
        const string StarsKey = "HHR_Stars_";
        const string BestKey = "HHR_Best_";
        const string PantryKey = "HHR_Pantry_";
        const string HistoryKey = "HHR_History";
        const string SelectedKey = "HHR_Selected";
        const int MaxHistory = 25;

        public static int UnlockedLevel => Mathf.Clamp(PlayerPrefs.GetInt(UnlockedKey, 1), 1, LevelCatalog.Levels.Length);

        public static bool IsUnlocked(int level) => level <= UnlockedLevel;

        public static int Stars(int level) => PlayerPrefs.GetInt(StarsKey + level, 0);

        public static float BestTime(int level) => PlayerPrefs.GetFloat(BestKey + level, 0f);

        public static int Pantry(Ingredient ingredient) => PlayerPrefs.GetInt(PantryKey + (int)ingredient, 0);

        public static void RecordPantry(Ingredient ingredient, int collected)
        {
            if (collected > Pantry(ingredient)) PlayerPrefs.SetInt(PantryKey + (int)ingredient, collected);
        }

        public static int TotalStars()
        {
            int total = 0;
            foreach (var level in LevelCatalog.Levels) total += Stars(level.Number);
            return total;
        }

        public static int SelectedLevel
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(SelectedKey, 1), 1, LevelCatalog.Levels.Length);
            set { PlayerPrefs.SetInt(SelectedKey, value); PlayerPrefs.Save(); }
        }

        public static void RecordRun(LevelInfo level, bool won, int stars, float timeUsed, int collected, string reason)
        {
            if (won)
            {
                if (stars > Stars(level.Number)) PlayerPrefs.SetInt(StarsKey + level.Number, stars);
                float best = BestTime(level.Number);
                if (best <= 0f || timeUsed < best) PlayerPrefs.SetFloat(BestKey + level.Number, timeUsed);
                if (level.Number + 1 > UnlockedLevel) PlayerPrefs.SetInt(UnlockedKey, Mathf.Min(level.Number + 1, LevelCatalog.Levels.Length));
                RecordPantry(level.Ingredient, collected);
            }

            var history = LoadHistory();
            history.runs.Insert(0, new RunRecord
            {
                level = level.Number,
                won = won,
                stars = won ? stars : 0,
                timeUsed = timeUsed,
                collected = collected,
                required = level.Required,
                reason = reason,
                date = DateTime.Now.ToString("MMM d, HH:mm")
            });
            if (history.runs.Count > MaxHistory) history.runs.RemoveRange(MaxHistory, history.runs.Count - MaxHistory);
            PlayerPrefs.SetString(HistoryKey, JsonUtility.ToJson(history));
            PlayerPrefs.Save();
        }

        public static List<RunRecord> History() => LoadHistory().runs;

        static RunHistory LoadHistory()
        {
            string json = PlayerPrefs.GetString(HistoryKey, string.Empty);
            if (string.IsNullOrEmpty(json)) return new RunHistory();
            try
            {
                return JsonUtility.FromJson<RunHistory>(json) ?? new RunHistory();
            }
            catch (ArgumentException)
            {
                return new RunHistory();
            }
        }

        public static void ResetProgress()
        {
            PlayerPrefs.DeleteKey(UnlockedKey);
            PlayerPrefs.DeleteKey(HistoryKey);
            PlayerPrefs.DeleteKey(SelectedKey);
            for (int i = 1; i <= LevelCatalog.Levels.Length; i++)
            {
                PlayerPrefs.DeleteKey(StarsKey + i);
                PlayerPrefs.DeleteKey(BestKey + i);
            }
            for (int i = 0; i < IngredientInfo.Count; i++) PlayerPrefs.DeleteKey(PantryKey + i);
            PlayerPrefs.Save();
            CoinWallet.Reset();
            HubSave.Reset();
        }

        public static string FormatTime(float seconds)
        {
            seconds = Mathf.Max(0f, seconds);
            int minutes = Mathf.FloorToInt(seconds / 60f);
            float rest = seconds - minutes * 60f;
            return minutes + ":" + rest.ToString("00.0");
        }
    }
}
