using System.Collections.Generic;
using UnityEngine;

namespace HaloHaloRush
{
    public class HudController3D : MonoBehaviour
    {
        class InventorySlot
        {
            public Ingredient ingredient;
            public Transform root;
            public Transform icon;
            public Text3D count;
            public float pulse;
        }

        LevelInfo level;
        Transform root;
        Text3D timerText;
        Text3D ingredientText;
        Text3D checkpointText;
        Text3D levelText;
        Text3D speedText;
        Text3D flashText;
        Text3D countdownText;
        Text3D hintText;
        Text3D coinText;
        Transform coinIcon;
        float coinPulse;
        Transform ingredientIcon;
        Transform ingredientPanel;
        Transform timerPanel;
        Transform checkpointPanel;
        Transform inventoryPanel;
        readonly List<InventorySlot> slots = new List<InventorySlot>();
        // Phone dimming of the item bar and controls hint (0 = normal, 1 = dimmed).
        float phoneDim;
        float phoneDimTarget;

        float ingredientPulse;
        float timerPulse;
        float flashTime;
        float flashDuration;
        float countdownTime;
        float hintTime = 9f;
        Vector3 ingredientPanelScale;

        public static HudController3D Create(LevelInfo level)
        {
            var rig = UIRig3D.Instance;
            var go = new GameObject("HUD3D");
            go.transform.SetParent(rig.transform, false);
            var hud = go.AddComponent<HudController3D>();
            hud.level = level;
            hud.Build(rig);
            MeshFactory.SetLayerRecursive(go, UIRig3D.Layer);
            return hud;
        }

        Transform Panel(string name, Transform parent, Vector2 size, Color rim)
        {
            var assets = GameAssets.Instance;
            var panel = MeshFactory.CreateMeshObject(name, MeshFactory.RoundedSlab(size.x, size.y, 0.18f, Mathf.Min(size.x, size.y) * 0.35f), assets ? assets.panelMaterial : null, parent).transform;
            var edge = MeshFactory.CreateMeshObject("Rim", MeshFactory.RoundedSlab(size.x + 0.12f, size.y + 0.12f, 0.12f, Mathf.Min(size.x, size.y) * 0.38f), assets ? assets.panelEdgeMaterial : null, panel);
            edge.transform.localPosition = new Vector3(0f, -0.02f, 0.06f);
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", rim);
            edge.GetComponent<MeshRenderer>().SetPropertyBlock(block);
            return panel;
        }

        const float HudScale = 0.68f;

        Transform Anchored(string name, Vector2 viewport, Vector2 offset, float scale = HudScale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.localScale = Vector3.one * scale;
            UIAnchor3D.Attach(go, viewport, offset * scale);
            return go.transform;
        }

        void Build(UIRig3D rig)
        {
            root = transform;
            var color = IngredientInfo.Color(level.Ingredient);

            var ingredientRoot = Anchored("IngredientCounter", new Vector2(0f, 1f), new Vector2(1.75f, -0.5f));
            ingredientPanel = Panel("Panel", ingredientRoot, new Vector2(3.2f, 0.78f), FiestaPalette.Pink);
            ingredientPanelScale = ingredientPanel.localScale;
            ingredientIcon = CreateIcon(level.Ingredient, ingredientPanel, 0.62f);
            ingredientIcon.localPosition = new Vector3(-1.22f, 0f, -0.35f);
            ingredientText = Text3D.Create("Count", ingredientPanel, "", 3.4f, FiestaPalette.Ink, color, 3, 0.012f, true, TMPro.TextAlignmentOptions.Left);
            ingredientText.transform.localPosition = new Vector3(0.35f, 0.02f, -0.14f);
            ingredientText.SetWidth(2.2f);

            var levelRoot = Anchored("LevelName", new Vector2(0f, 1f), new Vector2(1.75f, -1.1f));
            levelText = Text3D.Create("Level", levelRoot, "Level " + level.Number + "  " + level.Title, 2.0f, Color.white, FiestaPalette.Purple, 2, 0.01f, false, TMPro.TextAlignmentOptions.Left);
            levelText.transform.localPosition = new Vector3(-1.55f, 0f, 0f);
            levelText.SetWidth(3.5f);
            levelText.transform.localPosition += new Vector3(1.75f, 0f, 0f);

            var timerRoot = Anchored("Timer", new Vector2(0.5f, 1f), new Vector2(0f, -0.5f));
            timerPanel = Panel("Panel", timerRoot, new Vector2(2.1f, 0.78f), FiestaPalette.Yellow);
            timerText = Text3D.Create("Time", timerPanel, "0:00.0", 3.8f, FiestaPalette.Ink, FiestaPalette.Yellow, 3, 0.012f, true);
            timerText.transform.localPosition = new Vector3(0f, 0.02f, -0.14f);

            var checkpointRoot = Anchored("Checkpoints", new Vector2(1f, 1f), new Vector2(-4.3f, -0.5f));
            checkpointPanel = Panel("Panel", checkpointRoot, new Vector2(2.6f, 0.78f), FiestaPalette.Green);
            checkpointText = Text3D.Create("Checkpoints", checkpointRoot, "", 2.6f, FiestaPalette.Ink, FiestaPalette.Green, 3, 0.012f, true);
            checkpointText.transform.localPosition = new Vector3(0f, 0.02f, -0.14f);

            var speedRoot = Anchored("Speed", new Vector2(1f, 0f), new Vector2(-1.35f, 0.55f));
            speedText = Text3D.Create("Speed", speedRoot, "0 km/h", 3.0f, Color.white, FiestaPalette.Purple, 3, 0.012f, true, TMPro.TextAlignmentOptions.Right);
            speedText.SetWidth(2.2f);

            var inventoryRoot = Anchored("Inventory", new Vector2(0.5f, 0f), new Vector2(0f, 0.55f));
            inventoryPanel = Panel("Panel", inventoryRoot, new Vector2(5.9f, 0.9f), FiestaPalette.Purple);
            for (int i = 0; i < IngredientInfo.Count; i++)
            {
                var ingredient = (Ingredient)i;
                var slot = new InventorySlot { ingredient = ingredient };
                slot.root = new GameObject("Slot_" + ingredient).transform;
                slot.root.SetParent(inventoryRoot, false);
                slot.root.localPosition = new Vector3(-2.36f + i * 1.18f, 0f, -0.12f);
                slot.icon = CreateIcon(ingredient, slot.root, 0.5f);
                slot.icon.localPosition = new Vector3(-0.22f, 0.02f, -0.25f);
                slot.count = Text3D.Create("Count", slot.root, "0", 2.6f, FiestaPalette.Ink, IngredientInfo.Color(ingredient), 2, 0.01f, true, TMPro.TextAlignmentOptions.Left);
                slot.count.transform.localPosition = new Vector3(0.48f, 0f, -0.05f);
                slot.count.SetWidth(0.8f);
                slots.Add(slot);
            }

            var flashRoot = Anchored("Flash", new Vector2(0.5f, 0.66f), Vector2.zero, 0.85f);
            flashText = Text3D.Create("Flash", flashRoot, "", 7f, FiestaPalette.Yellow, FiestaPalette.Pink, 5, 0.02f, true);
            flashText.gameObject.SetActive(false);

            var countdownRoot = Anchored("Countdown", new Vector2(0.5f, 0.55f), Vector2.zero, 1f);
            countdownText = Text3D.Create("Countdown", countdownRoot, "", 20f, FiestaPalette.Yellow, FiestaPalette.Pink, 6, 0.04f, true);
            countdownText.gameObject.SetActive(false);

            var hintRoot = Anchored("Hint", new Vector2(0.5f, 0f), new Vector2(0f, 1.35f));
            // P and K/N/B are the phone and music shortcuts (PhoneSystem).
            hintText = Text3D.Create("Hint", hintRoot, "W/S drive   A/D steer   SPACE hop + drift   R respawn   M map   P phone   K/N/B music   ESC pause", 1.7f, Color.white, FiestaPalette.Ink, 2, 0.008f, false);
        }

        public static Transform CreateIcon(Ingredient ingredient, Transform parent, float size)
        {
            var holder = new GameObject("Icon_" + ingredient).transform;
            holder.SetParent(parent, false);
            var assets = GameAssets.Instance;
            var prefab = assets ? assets.IngredientModel(ingredient) : null;
            if (prefab)
            {
                var model = Instantiate(prefab, holder);
                model.transform.localPosition = Vector3.zero;
                foreach (var r in model.GetComponentsInChildren<Renderer>())
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
                foreach (var c in model.GetComponentsInChildren<Collider>()) Destroy(c);
                var bounds = RendererBounds(model);
                float extent = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z) / Mathf.Max(0.0001f, holder.lossyScale.x);
                if (extent > 0.001f) model.transform.localScale *= size / extent;
                bounds = RendererBounds(model);
                model.transform.position += holder.position - bounds.center;
            }
            var spinner = holder.gameObject.AddComponent<Spinner>();
            spinner.speed = 60f;
            spinner.bobHeight = 0f;
            spinner.unscaled = true;
            holder.localRotation = Quaternion.Euler(-15f, 0f, 0f);
            MeshFactory.SetLayerRecursive(holder.gameObject, UIRig3D.Layer);
            return holder;
        }

        static Bounds RendererBounds(GameObject go)
        {
            var bounds = new Bounds(go.transform.position, Vector3.zero);
            bool first = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                if (first) { bounds = r.bounds; first = false; }
                else bounds.Encapsulate(r.bounds);
            }
            return bounds;
        }

        public void SetIngredients(int collected, int required)
        {
            string name = IngredientInfo.Name(level.Ingredient);
            bool complete = collected >= required;
            ingredientText.Text = name + ": " + collected + "/" + required;
            ingredientText.Color = complete ? new Color(0.1f, 0.55f, 0.2f) : FiestaPalette.Ink;
            foreach (var slot in slots)
            {
                int value = slot.ingredient == level.Ingredient ? collected : SaveSystem.Pantry(slot.ingredient);
                slot.count.Text = "x" + value;
            }
        }

        public void SetCoins(int coins)
        {
            if (!coinText) return;
            coinText.Text = "Barya: " + coins;
            coinPulse = 1f;
        }

        public void PulseIngredient()
        {
            ingredientPulse = 1f;
            foreach (var slot in slots) if (slot.ingredient == level.Ingredient) slot.pulse = 1f;
        }

        public void SetTime(float seconds, bool warning)
        {
            timerText.Text = SaveSystem.FormatTime(seconds);
            timerText.Color = warning ? new Color(0.85f, 0.1f, 0.2f) : FiestaPalette.Ink;
            if (warning) timerPulse = Mathf.Max(timerPulse, 0.2f);
        }

        public void PulseTimer()
        {
            timerPulse = 1f;
        }

        public void SetCheckpoints(int passed, int total)
        {
            checkpointText.Text = "Checkpoint " + passed + "/" + total;
        }

        public void SetSpeed(float metersPerSecond)
        {
            speedText.Text = Mathf.RoundToInt(metersPerSecond * 3.6f) + " km/h";
        }

        public void Flash(string message, Color color, float duration = 1.4f)
        {
            flashText.gameObject.SetActive(true);
            flashText.Text = message;
            flashText.Color = color;
            flashTime = duration;
            flashDuration = duration;
        }

        public void ShowCountdown(string text, Color color)
        {
            countdownText.gameObject.SetActive(true);
            countdownText.Text = text;
            countdownText.Color = color;
            countdownTime = 0.95f;
        }

        public void SetVisible(bool visible)
        {
            root.gameObject.SetActive(visible);
        }

        /// <summary>Slightly dims the item bar and controls hint while the phone is open.</summary>
        public void SetPhoneDim(bool dim)
        {
            phoneDimTarget = dim ? 1f : 0f;
        }

        /// <summary>Screen-space Y (pixels from the bottom) of the lowest edge of the timer / checkpoint row.</summary>
        public bool TryGetTopRowBottom(out float screenY)
        {
            screenY = 0f;
            var rig = UIRig3D.Instance;
            var cam = rig ? rig.Camera : null;
            if (!cam || !timerPanel || !root.gameObject.activeInHierarchy) return false;
            float lowest = float.MaxValue;
            foreach (var panel in new[] { timerPanel, checkpointPanel })
            {
                if (!panel) continue;
                foreach (var r in panel.GetComponentsInChildren<MeshRenderer>())
                {
                    var b = r.bounds;
                    for (int i = 0; i < 8; i++)
                    {
                        var corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                        lowest = Mathf.Min(lowest, cam.WorldToScreenPoint(corner).y);
                    }
                }
            }
            if (lowest == float.MaxValue) return false;
            screenY = lowest;
            return true;
        }

        void ApplyPhoneDim(float dt)
        {
            if (Mathf.Approximately(phoneDim, phoneDimTarget)) return;
            phoneDim = Mathf.MoveTowards(phoneDim, phoneDimTarget, dt * 5f);
            float shade = Mathf.Lerp(1f, 0.55f, phoneDim);
            var panelRenderer = inventoryPanel ? inventoryPanel.GetComponent<MeshRenderer>() : null;
            if (panelRenderer)
            {
                if (phoneDim <= 0f) panelRenderer.SetPropertyBlock(null);
                else
                {
                    var material = panelRenderer.sharedMaterial;
                    var baseColor = material && material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : Color.white;
                    var block = new MaterialPropertyBlock();
                    block.SetColor("_BaseColor", new Color(baseColor.r * shade, baseColor.g * shade, baseColor.b * shade, baseColor.a));
                    panelRenderer.SetPropertyBlock(block);
                }
            }
            foreach (var slot in slots) slot.count.Alpha = Mathf.Lerp(1f, 0.5f, phoneDim);
            if (hintText && hintText.gameObject.activeSelf && hintTime > 1.5f) hintText.Alpha = Mathf.Lerp(1f, 0.45f, phoneDim);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (ingredientPanel)
            {
                float p = ingredientPulse;
                ingredientPulse = Mathf.MoveTowards(ingredientPulse, 0f, dt * 2.5f);
                float scale = 1f + p * 0.18f * Mathf.Sin(p * Mathf.PI);
                ingredientPanel.localScale = ingredientPanelScale * scale;
                var block = new MaterialPropertyBlock();
                block.SetColor("_BaseColor", Color.Lerp(Color.white, IngredientInfo.Color(level.Ingredient), p));
                block.SetColor("_EmissionColor", IngredientInfo.Color(level.Ingredient) * p * 0.6f);
                ingredientPanel.GetComponent<MeshRenderer>().SetPropertyBlock(block);
            }
            if (coinIcon)
            {
                coinPulse = Mathf.MoveTowards(coinPulse, 0f, dt * 3f);
                coinIcon.localRotation = Quaternion.Euler(0f, Time.unscaledTime * 90f + coinPulse * 360f, 0f) * Quaternion.Euler(90f, 0f, 0f);
                coinIcon.localScale = new Vector3(0.44f, 0.05f, 0.44f) * (1f + coinPulse * 0.4f);
            }
            if (ingredientIcon) ingredientIcon.localScale = Vector3.one * (1f + ingredientPulse * 0.6f);

            foreach (var slot in slots)
            {
                slot.pulse = Mathf.MoveTowards(slot.pulse, 0f, dt * 2f);
                bool current = slot.ingredient == level.Ingredient;
                float baseScale = current ? 1.15f : 0.9f;
                slot.root.localScale = Vector3.one * (baseScale + slot.pulse * 0.3f);
            }

            if (timerPanel)
            {
                timerPulse = Mathf.MoveTowards(timerPulse, 0f, dt * 2f);
                timerPanel.localScale = Vector3.one * (1f + timerPulse * 0.15f);
            }

            if (flashTime > 0f)
            {
                flashTime -= dt;
                float t = 1f - flashTime / flashDuration;
                float pop = t < 0.15f ? Mathf.Lerp(0.4f, 1.15f, t / 0.15f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((t - 0.15f) / 0.2f));
                flashText.transform.localScale = Vector3.one * pop;
                flashText.transform.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.unscaledTime * 3f) * 8f, 0f);
                flashText.Alpha = Mathf.Clamp01(flashTime / 0.3f);
                if (flashTime <= 0f) flashText.gameObject.SetActive(false);
            }

            if (countdownTime > 0f)
            {
                countdownTime -= dt;
                float t = 1f - countdownTime / 0.95f;
                countdownText.transform.localScale = Vector3.one * Mathf.Lerp(1.6f, 0.9f, Mathf.Sqrt(t));
                countdownText.transform.localRotation = Quaternion.Euler(Mathf.Lerp(-30f, 0f, t), Mathf.Lerp(25f, 0f, t), 0f);
                countdownText.Alpha = Mathf.Clamp01(countdownTime / 0.25f);
                if (countdownTime <= 0f) countdownText.gameObject.SetActive(false);
            }

            if (hintTime > 0f && hintText)
            {
                hintTime -= dt;
                hintText.Alpha = Mathf.Clamp01(hintTime / 1.5f) * Mathf.Lerp(1f, 0.45f, phoneDim);
                if (hintTime <= 0f) hintText.gameObject.SetActive(false);
            }

            ApplyPhoneDim(dt);
        }
    }
}
