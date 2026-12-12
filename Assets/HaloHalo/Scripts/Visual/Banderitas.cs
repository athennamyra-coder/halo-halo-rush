using System.Collections.Generic;
using UnityEngine;

namespace HaloHaloRush
{
    public class Banderitas : MonoBehaviour
    {
        [SerializeField] List<Transform> flags = new List<Transform>();
        [SerializeField] List<float> phases = new List<float>();
        [SerializeField] List<Quaternion> rests = new List<Quaternion>();
        [SerializeField] float swayStrength = 9f;
        [SerializeField] bool useUnscaledTime;

        public static Banderitas Create(string name, Transform parent, Vector3 from, Vector3 to, float sag, float flagSize, int layer, bool unscaled = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.layer = layer;
            var bunting = go.AddComponent<Banderitas>();
            bunting.useUnscaledTime = unscaled;
            bunting.Build(from, to, sag, flagSize, layer);
            return bunting;
        }

        static Vector3 Point(Vector3 from, Vector3 to, float sag, float t)
        {
            Vector3 p = Vector3.Lerp(from, to, t);
            p.y -= sag * 4f * t * (1f - t);
            return p;
        }

        void Build(Vector3 from, Vector3 to, float sag, float flagSize, int layer)
        {
            var assets = GameAssets.Instance;
            float length = Vector3.Distance(from, to);
            int count = Mathf.Max(3, Mathf.RoundToInt(length / (flagSize * 1.25f)));
            int segments = Mathf.Max(6, count);
            var stringMesh = MeshFactory.RoundedSlab(0.06f, 0.06f, 1f, 0.02f, 1);

            for (int i = 0; i < segments; i++)
            {
                Vector3 a = Point(from, to, sag, i / (float)segments);
                Vector3 b = Point(from, to, sag, (i + 1) / (float)segments);
                var segment = MeshFactory.CreateMeshObject("String", stringMesh, assets ? assets.flagStringMaterial : null, transform);
                segment.transform.localPosition = (a + b) * 0.5f;
                segment.transform.localRotation = Quaternion.LookRotation(b - a);
                segment.transform.localScale = new Vector3(flagSize * 0.5f, flagSize * 0.5f, Vector3.Distance(a, b));
                segment.layer = layer;
            }

            var pennant = MeshFactory.Pennant(flagSize, flagSize * 1.25f, flagSize * 0.04f);
            Vector3 along = (to - from).normalized;
            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) / count;
                var pivot = new GameObject("Flag" + i).transform;
                pivot.SetParent(transform, false);
                pivot.localPosition = Point(from, to, sag, t);
                pivot.localRotation = Quaternion.LookRotation(Vector3.Cross(along, Vector3.up).normalized, Vector3.up);
                pivot.gameObject.layer = layer;
                Material material = null;
                if (assets && assets.flagMaterials != null && assets.flagMaterials.Length > 0) material = assets.flagMaterials[i % assets.flagMaterials.Length];
                var flag = MeshFactory.CreateMeshObject("Pennant", pennant, material, pivot, layer != UIRig3D.Layer);
                flag.layer = layer;
                flags.Add(pivot);
                rests.Add(pivot.localRotation);
                phases.Add(i * 0.7f + Random.value);
            }
        }

        void Update()
        {
            float time = useUnscaledTime ? Time.unscaledTime : Time.time;
            for (int i = 0; i < flags.Count; i++)
            {
                float sway = Mathf.Sin(time * 2.2f + phases[i]) * swayStrength;
                flags[i].localRotation = rests[i] * Quaternion.Euler(sway, 0f, 0f);
            }
        }
    }
}
