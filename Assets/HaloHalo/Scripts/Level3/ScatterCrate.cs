using System.Collections;
using System.Collections.Generic;
using KartGame.KartSystems;
using UnityEngine;

namespace HaloHaloRush
{
    [RequireComponent(typeof(Collider))]
    public class ScatterCrate : MonoBehaviour
    {
        public const string PowerupId = "CrateSlow";

        public float slowDuration = 0.8f;
        public float topSpeedPenalty = -3f;
        public float instantSpeedKeep = 0.8f;
        public float scatterForce = 4.5f;
        public float lifetime = 3f;
        public float shrinkTime = 0.6f;
        public string message = "Ay, mga kahon!";

        bool scattered;

        void Start()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            if (scattered) return;
            var kart = KartLookup.FromCollider(other);
            if (!kart) return;
            var manager = LevelManager.Instance;
            if (manager && manager.State != RaceState.Racing) return;
            scattered = true;
            var body = kart.Rigidbody;
            Vector3 v = body.linearVelocity;
            body.linearVelocity = new Vector3(v.x * instantSpeedKeep, v.y, v.z * instantSpeedKeep);
            if (!kart.HasPowerup(PowerupId))
                kart.AddPowerup(new ArcadeKart.StatPowerup
                {
                    PowerUpID = PowerupId,
                    MaxTime = slowDuration,
                    modifiers = new ArcadeKart.Stats { TopSpeed = topSpeedPenalty }
                });
            GameAudio.Play(Sfx.Bonk, 0.6f, 1.25f);
            if (manager) manager.HandleObstacleHit(message);
            StartCoroutine(Scatter(kart.transform.position, v));
        }

        IEnumerator Scatter(Vector3 source, Vector3 kartVelocity)
        {
            GetComponent<Collider>().enabled = false;
            var pieces = new List<Transform>();
            foreach (Transform child in transform) pieces.Add(child);
            foreach (var piece in pieces)
            {
                var col = piece.GetComponent<Collider>();
                if (!col)
                {
                    var box = piece.gameObject.AddComponent<BoxCollider>();
                    col = box;
                }
                col.enabled = true;
                col.isTrigger = false;
                piece.gameObject.layer = 2;
                var rb = piece.GetComponent<Rigidbody>();
                if (!rb) rb = piece.gameObject.AddComponent<Rigidbody>();
                rb.isKinematic = false;
                rb.mass = 0.6f;
                Vector3 away = piece.position - source;
                away.y = 0f;
                away = away.sqrMagnitude > 0.01f ? away.normalized : Random.onUnitSphere;
                Vector3 push = away * scatterForce + kartVelocity * 0.35f + Vector3.up * Random.Range(2.5f, 4.5f);
                rb.AddForce(push, ForceMode.VelocityChange);
                rb.AddTorque(Random.insideUnitSphere * 6f, ForceMode.VelocityChange);
            }
            ParticleFactory.PickupBurst(transform.position + Vector3.up * 0.4f, new Color(0.85f, 0.65f, 0.35f));
            yield return new WaitForSeconds(Mathf.Max(0f, lifetime - shrinkTime));
            float t = 0f;
            var scales = new List<Vector3>();
            foreach (var p in pieces) scales.Add(p ? p.localScale : Vector3.one);
            while (t < shrinkTime)
            {
                t += Time.deltaTime;
                float k = 1f - Mathf.Clamp01(t / shrinkTime);
                for (int i = 0; i < pieces.Count; i++) if (pieces[i]) pieces[i].localScale = scales[i] * k;
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
