using KartGame.KartSystems;
using UnityEngine;

namespace HaloHaloRush
{
    public class Checkpoint : MonoBehaviour
    {
        public int index;
        public Transform respawnPoint;
        public Renderer[] glowRenderers;
        public bool directional;

        bool passed;

        public bool Passed => passed;

        void OnTriggerEnter(Collider other)
        {
            var kart = KartLookup.FromCollider(other);
            if (!kart) return;
            if (directional && Vector3.Dot(kart.Rigidbody.linearVelocity, transform.forward) < 0f) return;
            if (LevelManager.Instance) LevelManager.Instance.HandleCheckpoint(this);
        }

        public void MarkPassed(Color color)
        {
            passed = true;
            if (glowRenderers == null) return;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            block.SetColor("_EmissionColor", color * 1.5f);
            foreach (var r in glowRenderers) if (r) r.SetPropertyBlock(block);
        }

        public void ResetState()
        {
            passed = false;
            if (glowRenderers == null) return;
            foreach (var r in glowRenderers) if (r) r.SetPropertyBlock(null);
        }
    }
}
