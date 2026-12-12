using UnityEngine;

namespace HaloHaloRush
{
    public class StartButtonFx : MonoBehaviour
    {
        public static readonly Color RacingRed = new Color(0.86f, 0.06f, 0.08f);
        public static readonly Color GlowGold = new Color(1f, 0.72f, 0.12f);

        public float bobHeight = 0.07f;
        public float bobSpeed = 2.2f;
        public float pulseSpeed = 3.4f;

        Button3D button;
        Transform glow;
        MeshRenderer glowRenderer;
        MaterialPropertyBlock glowBlock;
        Light glowLight;
        Material bodyMaterial;
        Material glossMaterial;
        Vector3 rest;
        bool hasRest;

        public static StartButtonFx Decorate(Button3D button, Vector2 size)
        {
            var fx = button.gameObject.AddComponent<StartButtonFx>();
            fx.Build(button, size);
            return fx;
        }

        void Build(Button3D target, Vector2 size)
        {
            button = target;
            var assets = GameAssets.Instance;
            Material gold = assets && assets.goldMaterial ? assets.goldMaterial : assets ? assets.starGoldMaterial : null;
            Material glowSource = assets && assets.portalMaterial ? assets.portalMaterial : gold;
            if (gold)
            {
                bodyMaterial = new Material(gold) { name = "StartButtonRed" };
                bodyMaterial.SetColor("_BaseColor", RacingRed);
                bodyMaterial.SetFloat("_Metallic", 0.2f);
                bodyMaterial.SetFloat("_Smoothness", 0.93f);
                bodyMaterial.EnableKeyword("_EMISSION");
                bodyMaterial.SetColor("_EmissionColor", new Color(0.32f, 0.02f, 0.02f));
                glossMaterial = new Material(gold) { name = "StartButtonGloss" };
                glossMaterial.SetColor("_BaseColor", new Color(1f, 0.62f, 0.58f));
                glossMaterial.SetFloat("_Metallic", 0f);
                glossMaterial.SetFloat("_Smoothness", 1f);
                glossMaterial.EnableKeyword("_EMISSION");
                glossMaterial.SetColor("_EmissionColor", new Color(0.55f, 0.18f, 0.14f));
            }
            button.SetMaterials(bodyMaterial, gold);
            button.SetColor(RacingRed);
            button.SetFocusRingVisible(false);
            button.hoverGrow = 0.12f;
            button.hoverBrighten = 0.18f;

            var gloss = MeshFactory.CreateMeshObject("Gloss", MeshFactory.RoundedSlab(size.x - 0.45f, size.y * 0.26f, 0.04f, size.y * 0.12f, 4), glossMaterial, button.Body);
            gloss.transform.localPosition = new Vector3(0f, size.y * 0.26f, -0.15f);

            var bevel = MeshFactory.CreateMeshObject("Bevel", MeshFactory.RoundedSlab(size.x + 0.24f, size.y + 0.24f, 0.12f, size.y * 0.42f), bodyMaterial, button.Body);
            bevel.transform.localPosition = new Vector3(0f, -0.05f, 0.16f);

            glow = MeshFactory.CreateMeshObject("Glow", MeshFactory.RoundedSlab(size.x + 0.4f, size.y + 0.4f, 0.06f, size.y * 0.5f), glowSource, button.Body).transform;
            glow.localPosition = new Vector3(0f, -0.05f, 0.26f);
            glowRenderer = glow.GetComponent<MeshRenderer>();
            glowBlock = new MaterialPropertyBlock();

            var lightGo = new GameObject("GlowLight");
            lightGo.transform.SetParent(button.Body, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.3f, -1.4f);
            glowLight = lightGo.AddComponent<Light>();
            glowLight.type = LightType.Point;
            glowLight.color = GlowGold;
            glowLight.range = 4f;
            glowLight.shadows = LightShadows.None;
            glowLight.cullingMask = 1 << UIRig3D.Layer;

            button.Label.SetOutline(0.32f, new Color(0.35f, 0f, 0.02f));
            button.Label.DepthColor = new Color(0.45f, 0.02f, 0.04f);
            MeshFactory.SetLayerRecursive(gameObject, UIRig3D.Layer);
        }

        void Update()
        {
            if (!button) return;
            if (!hasRest)
            {
                rest = transform.localPosition;
                hasRest = true;
            }
            float t = Time.unscaledTime;
            float focus = button.HoverAmount;
            transform.localPosition = rest + Vector3.up * Mathf.Sin(t * bobSpeed) * bobHeight * (1f - focus * 0.5f);
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * pulseSpeed);
            float grow = 1f + pulse * 0.04f + focus * 0.03f;
            glow.localScale = new Vector3(grow, grow, 1f);
            glowBlock.SetColor("_BaseColor", new Color(0.85f, 0.55f, 0.05f));
            glowBlock.SetColor("_EmissionColor", GlowGold * Mathf.Lerp(0.15f, 1.1f, pulse) * (1f + focus * 0.5f));
            glowRenderer.SetPropertyBlock(glowBlock);
            glowLight.intensity = Mathf.Lerp(0.6f, 2.2f, pulse) * (1f + focus * 0.5f);
        }

        void OnDestroy()
        {
            if (bodyMaterial) Destroy(bodyMaterial);
            if (glossMaterial) Destroy(glossMaterial);
        }
    }
}
