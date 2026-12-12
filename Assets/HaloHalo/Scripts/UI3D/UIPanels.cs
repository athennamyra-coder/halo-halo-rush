using UnityEngine;

namespace HaloHaloRush
{
    public static class UIPanels
    {
        public static Transform Panel(string name, Transform parent, Vector2 size, Color rim, float depth = 0.22f)
        {
            var assets = GameAssets.Instance;
            float radius = Mathf.Min(size.x, size.y) * 0.18f;
            var panel = MeshFactory.CreateMeshObject(name, MeshFactory.RoundedSlab(size.x, size.y, depth, radius), assets ? assets.panelMaterial : null, parent).transform;
            var edge = MeshFactory.CreateMeshObject("Rim", MeshFactory.RoundedSlab(size.x + 0.2f, size.y + 0.2f, depth * 0.7f, radius * 1.1f), assets ? assets.panelEdgeMaterial : null, panel);
            edge.transform.localPosition = new Vector3(0f, -0.04f, depth * 0.4f);
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", rim);
            edge.GetComponent<MeshRenderer>().SetPropertyBlock(block);
            panel.gameObject.layer = UIRig3D.Layer;
            edge.layer = UIRig3D.Layer;
            return panel;
        }

        public static GameObject Star(Transform parent, bool filled, float size)
        {
            var assets = GameAssets.Instance;
            var star = MeshFactory.CreateMeshObject("Star", MeshFactory.Star(size, size * 0.45f, size * 0.35f), assets ? (filled ? assets.starGoldMaterial : assets.starEmptyMaterial) : null, parent);
            star.layer = UIRig3D.Layer;
            return star;
        }

        public static Transform Bunting(Transform parent, float width, float y)
        {
            var bunting = Banderitas.Create("Banderitas", parent, new Vector3(-width * 0.5f, y, -0.3f), new Vector3(width * 0.5f, y, -0.3f), 0.35f, 0.32f, UIRig3D.Layer, true);
            return bunting.transform;
        }

        public static void SetMaterial(GameObject go, Material material)
        {
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer && material) renderer.sharedMaterial = material;
        }
    }
}
