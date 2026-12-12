using KartGame.KartSystems;
using UnityEngine;

namespace HaloHaloRush
{
    public class FinishLine : MonoBehaviour
    {
        void OnTriggerEnter(Collider other)
        {
            var kart = KartLookup.FromCollider(other);
            if (!kart) return;
            if (Vector3.Dot(kart.Rigidbody.linearVelocity, transform.forward) < 0f) return;
            if (LevelManager.Instance) LevelManager.Instance.HandleFinishLine();
        }
    }
}
