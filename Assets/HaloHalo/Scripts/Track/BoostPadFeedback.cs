using KartGame.KartSystems;
using UnityEngine;

namespace HaloHaloRush
{
    public class BoostPadFeedback : MonoBehaviour
    {
        float lastTime = -10f;

        void OnTriggerEnter(Collider other)
        {
            var kart = KartLookup.FromCollider(other);
            if (!kart || Time.time - lastTime < 0.5f) return;
            lastTime = Time.time;
            GameAudio.Play(Sfx.Boost, 0.8f);
            ChaseCamera.Shake(0.22f, 0.35f);
            var effects = kart.GetComponent<KartEffects>();
            if (effects) effects.PlayBoost();
            if (LevelManager.Instance) LevelManager.Instance.Hud?.Flash("BOOST!", FiestaPalette.Cyan);
        }
    }
}
