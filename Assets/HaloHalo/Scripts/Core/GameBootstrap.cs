using UnityEngine;

namespace HaloHaloRush
{
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Initialize()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;
            Physics.defaultSolverIterations = Mathf.Max(Physics.defaultSolverIterations, 6);
        }
    }
}
