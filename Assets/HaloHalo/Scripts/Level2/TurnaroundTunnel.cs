using System.Collections;
using KartGame.KartSystems;
using UnityEngine;
using UnityEngine.UI;

namespace HaloHaloRush
{
    [RequireComponent(typeof(Collider))]
    public class TurnaroundTunnel : MonoBehaviour
    {
        public Transform exitPoint;
        public GameObject[] activateOnTurn;
        public float fadeOut = 0.18f;
        public float fadeIn = 0.3f;
        public float exitSpeed = 7f;
        public string message = "Balik na kay Tita Nena!";

        bool busy;
        Image fade;

        void Start()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            if (busy || !exitPoint) return;
            var kart = KartLookup.FromCollider(other);
            if (!kart) return;
            var manager = LevelManager.Instance;
            if (manager && manager.State == RaceState.Finished) return;
            StartCoroutine(Turn(kart, manager));
        }

        Image Fade()
        {
            if (fade) return fade;
            var canvas = UILayout.CreateCanvas("TunnelFadeCanvas", 90, transform);
            var rect = UILayout.NewRect("Fade", canvas.transform);
            UILayout.Stretch(rect);
            fade = rect.gameObject.AddComponent<Image>();
            fade.color = new Color(0.05f, 0.03f, 0.08f, 0f);
            fade.raycastTarget = false;
            return fade;
        }

        IEnumerator Turn(ArcadeKart kart, LevelManager manager)
        {
            busy = true;
            var image = Fade();
            float t = 0f;
            GameAudio.Play(Sfx.Whoosh, 0.8f, 0.8f);
            while (t < fadeOut)
            {
                t += Time.deltaTime;
                SetAlpha(image, t / fadeOut);
                yield return null;
            }
            SetAlpha(image, 1f);
            if (activateOnTurn != null)
                foreach (var go in activateOnTurn)
                    if (go && !go.activeSelf) go.SetActive(true);
            var body = kart.Rigidbody;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = exitPoint.position;
            body.rotation = exitPoint.rotation;
            kart.transform.SetPositionAndRotation(exitPoint.position, exitPoint.rotation);
            var hop = kart.GetComponent<KartHop>();
            if (hop) hop.ResetDrift();
            Physics.SyncTransforms();
            body.linearVelocity = exitPoint.forward * exitSpeed;
            var chase = manager ? manager.chaseCamera : null;
            if (chase) chase.SnapToTarget();
            if (manager && manager.Hud) manager.Hud.Flash(message, FiestaPalette.Cyan, 1.6f);
            yield return null;
            t = 0f;
            while (t < fadeIn)
            {
                t += Time.deltaTime;
                SetAlpha(image, 1f - t / fadeIn);
                yield return null;
            }
            SetAlpha(image, 0f);
            yield return new WaitForSeconds(0.5f);
            busy = false;
        }

        static void SetAlpha(Image image, float alpha)
        {
            var c = image.color;
            c.a = Mathf.Clamp01(alpha);
            image.color = c;
        }
    }
}
