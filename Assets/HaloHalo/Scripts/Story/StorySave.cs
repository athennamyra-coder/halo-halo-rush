using UnityEngine;

namespace HaloHaloRush
{
    public static class StorySave
    {
        const string IntroKey = "HHR_Story_Intro";
        const string NenaKey = "HHR_Story_Nena";
        const string EndingKey = "HHR_Story_Ending";
        const string EntranceKey = "HHR_Story_Entrances";
        const string DiscoveryKey = "HHR_Story_Discoveries";
        const string DirectionsKey = "HHR_Story_Directions";
        const string TitoKey = "HHR_Story_Tito";

        public static bool IntroSeen
        {
            get => PlayerPrefs.GetInt(IntroKey, 0) == 1;
            set { PlayerPrefs.SetInt(IntroKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool TalkedToNena
        {
            get => PlayerPrefs.GetInt(NenaKey, 0) == 1;
            set { PlayerPrefs.SetInt(NenaKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool EndingSeen
        {
            get => PlayerPrefs.GetInt(EndingKey, 0) == 1;
            set { PlayerPrefs.SetInt(EndingKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool TitoMet
        {
            get => GetBit(TitoKey, 0);
            set { if (value) SetBit(TitoKey, 0); }
        }

        public static bool TitoPraised
        {
            get => GetBit(TitoKey, 1);
            set { if (value) SetBit(TitoKey, 1); }
        }

        static bool GetBit(string key, int index) => (PlayerPrefs.GetInt(key, 0) & (1 << index)) != 0;

        static void SetBit(string key, int index)
        {
            PlayerPrefs.SetInt(key, PlayerPrefs.GetInt(key, 0) | (1 << index));
            PlayerPrefs.Save();
        }

        static int CountBits(string key)
        {
            int value = PlayerPrefs.GetInt(key, 0);
            int count = 0;
            while (value != 0)
            {
                count += value & 1;
                value >>= 1;
            }
            return count;
        }

        public static bool EntranceDiscovered(int level) => GetBit(EntranceKey, level);

        public static void DiscoverEntrance(int level) => SetBit(EntranceKey, level);

        public static bool ItemFound(int index) => GetBit(DiscoveryKey, index);

        public static void FindItem(int index) => SetBit(DiscoveryKey, index);

        public static int ItemsFound => CountBits(DiscoveryKey);

        public static bool DirectionsGiven(int objective) => GetBit(DirectionsKey, objective);

        public static void GiveDirections(int objective) => SetBit(DirectionsKey, objective);

        public static void Reset()
        {
            foreach (var key in new[] { IntroKey, NenaKey, EndingKey, EntranceKey, DiscoveryKey, DirectionsKey, TitoKey }) PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
    }
}
