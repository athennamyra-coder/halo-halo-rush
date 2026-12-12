using UnityEngine;

namespace HaloHaloRush
{
    public class QuestMarker : MonoBehaviour
    {
        Transform visual;
        Transform beam;
        float time;

        public static QuestMarker Create()
        {
            var go = new GameObject("QuestMarker");
            var marker = go.AddComponent<QuestMarker>();
            marker.Build();
            go.SetActive(false);
            return marker;
        }

        void Build()
        {
            var assets = GameAssets.Instance;
            var gold = assets && assets.goldMaterial ? assets.goldMaterial : assets ? assets.starGoldMaterial : null;
            visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);
            var star = MeshFactory.CreateMeshObject("Star", MeshFactory.Star(0.9f, 0.4f, 0.35f), gold, visual, false);
            star.transform.localPosition = Vector3.up * 1.2f;
            var arrow = MeshFactory.CreateMeshObject("Arrow", MeshFactory.Pennant(1.1f, 1.4f, 0.25f), gold, visual, false);
            arrow.transform.localPosition = Vector3.zero;
            beam = MeshFactory.CreateMeshObject("Beam", MeshFactory.RoundedSlab(0.25f, 30f, 0.25f, 0.1f, 2), assets ? assets.particleSoft : null, transform, false).transform;
            beam.localPosition = Vector3.down * 15f;
            var light = new GameObject("Glow").AddComponent<Light>();
            light.transform.SetParent(visual, false);
            light.type = LightType.Point;
            light.range = 8f;
            light.intensity = 2f;
            light.color = new Color(1f, 0.85f, 0.35f);
            light.shadows = LightShadows.None;
        }

        public void Show(Vector3 position)
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            transform.position = position + Vector3.up * 6f;
        }

        public void Hide()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        void Update()
        {
            time += Time.deltaTime;
            visual.localPosition = Vector3.up * Mathf.Sin(time * 2.2f) * 0.5f;
            visual.localRotation = Quaternion.Euler(0f, time * 90f, 0f);
            var cam = Camera.main;
            if (cam)
            {
                float distance = Vector3.Distance(cam.transform.position, transform.position);
                transform.localScale = Vector3.one * Mathf.Clamp(distance / 25f, 0.8f, 4f);
            }
        }
    }
}
