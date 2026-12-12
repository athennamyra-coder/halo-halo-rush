using KartGame.KartSystems;
using UnityEngine;

namespace HaloHaloRush
{
    public class KillZone : MonoBehaviour
    {
        public float minimumHeight = -12f;

        void Update()
        {
            var manager = LevelManager.Instance;
            if (!manager || !manager.Kart) return;
            if (manager.Kart.transform.position.y < minimumHeight) manager.RespawnAtCheckpoint();
        }
    }
}
