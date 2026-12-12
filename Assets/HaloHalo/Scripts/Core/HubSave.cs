using UnityEngine;

namespace HaloHaloRush
{
    public static class HubSave
    {
        const string ReturnKey = "HHR_HubReturn";
        const string SecretKey = "HHR_SecretFound";
        const string RulesSeenKey = "HHR_RulesSeen";
        const string SkipRulesKey = "HHR_SkipRules";
        public const int MainLevelCount = 4;
        public const int SecretLevel = 5;

        public static int ReturnLevel
        {
            get => PlayerPrefs.GetInt(ReturnKey, 0);
            set { PlayerPrefs.SetInt(ReturnKey, value); PlayerPrefs.Save(); }
        }

        public static bool SecretDiscovered
        {
            get => PlayerPrefs.GetInt(SecretKey, 0) == 1;
            set { PlayerPrefs.SetInt(SecretKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool RulesSeen
        {
            get => PlayerPrefs.GetInt(RulesSeenKey, 0) == 1;
            set { PlayerPrefs.SetInt(RulesSeenKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool SkipRules
        {
            get => PlayerPrefs.GetInt(SkipRulesKey, 0) == 1;
            set { PlayerPrefs.SetInt(SkipRulesKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool PlayEnding
        {
            get => PlayerPrefs.GetInt("HHR_PlayEnding", 0) == 1;
            set
            {
                PlayerPrefs.SetInt("HHR_PlayEnding", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static bool LevelWon(int level) => SaveSystem.Stars(level) > 0;

        public static bool AllMainWon()
        {
            for (int i = 1; i <= MainLevelCount; i++)
                if (!LevelWon(i)) return false;
            return true;
        }

        public static bool IsOpen(int level)
        {
            if (level == SecretLevel) return AllMainWon();
            return level == 1 || LevelWon(level - 1);
        }

        public static int NextOpenLevel()
        {
            for (int i = 1; i <= MainLevelCount; i++)
                if (!LevelWon(i)) return i;
            return AllMainWon() ? SecretLevel : MainLevelCount;
        }

        public static void Reset()
        {
            PlayerPrefs.DeleteKey(ReturnKey);
            PlayerPrefs.DeleteKey(SecretKey);
            PlayerPrefs.DeleteKey(RulesSeenKey);
            PlayerPrefs.DeleteKey(SkipRulesKey);
            PlayerPrefs.Save();
            StorySave.Reset();
        }
    }
}
