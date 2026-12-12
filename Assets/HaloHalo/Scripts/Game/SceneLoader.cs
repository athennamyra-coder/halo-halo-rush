using UnityEngine;
using UnityEngine.SceneManagement;

namespace HaloHaloRush
{
    public static class SceneLoader
    {
        public static void Load(string sceneName)
        {
            if (Application.CanStreamedLevelBeLoaded(sceneName)) SceneManager.LoadScene(sceneName);
            else Debug.LogWarning("Scene " + sceneName + " is not in Build Settings. Run Halo-Halo Rush > Build Game.");
        }
    }
}
