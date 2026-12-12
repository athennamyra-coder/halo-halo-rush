using UnityEngine;

namespace HaloHaloRush
{
    public static class MapSettings
    {
        const string RotateKey = "HHR_MapRotate";
        const string PauseKey = "HHR_MapPause";

        public static bool RotateMinimap
        {
            get => PlayerPrefs.GetInt(RotateKey, 0) == 1;
            set { PlayerPrefs.SetInt(RotateKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool PauseOnFullMap
        {
            get => PlayerPrefs.GetInt(PauseKey, 0) == 1;
            set { PlayerPrefs.SetInt(PauseKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }
    }
}
