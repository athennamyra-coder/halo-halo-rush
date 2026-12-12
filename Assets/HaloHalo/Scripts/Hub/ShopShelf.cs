using System.Collections.Generic;
using UnityEngine;

namespace HaloHaloRush
{
    public class ShopShelf : MonoBehaviour
    {
        public float spacing = 0.85f;
        public float iconSize = 0.45f;

        readonly List<Text3D> counts = new List<Text3D>();
        readonly List<Transform> icons = new List<Transform>();

        void Start()
        {
            for (int i = 0; i < IngredientInfo.Count; i++)
            {
                var ingredient = (Ingredient)i;
                var slot = new GameObject("Slot_" + ingredient).transform;
                slot.SetParent(transform, false);
                slot.localPosition = new Vector3((i - (IngredientInfo.Count - 1) * 0.5f) * spacing, 0f, 0f);
                var icon = HudController3D.CreateIcon(ingredient, slot, iconSize);
                MeshFactory.SetLayerRecursive(icon.gameObject, gameObject.layer);
                icon.localPosition = Vector3.up * (iconSize * 0.6f);
                icons.Add(icon);
                var label = Text3D.Create("Name", slot, IngredientInfo.Name(ingredient), 1.3f, Color.white, FiestaPalette.Ink, 2, 0.006f, true);
                label.transform.localPosition = new Vector3(0f, -0.12f, -0.05f);
                var count = Text3D.Create("Count", slot, "x0", 2f, FiestaPalette.Yellow, FiestaPalette.Ink, 2, 0.008f, true);
                count.transform.localPosition = new Vector3(0f, -0.36f, -0.05f);
                counts.Add(count);
            }
            Refresh();
        }

        public void Refresh()
        {
            for (int i = 0; i < counts.Count; i++)
            {
                int amount = SaveSystem.Pantry((Ingredient)i);
                counts[i].Text = "x" + amount;
                counts[i].Color = amount > 0 ? FiestaPalette.Yellow : new Color(0.75f, 0.75f, 0.75f);
                icons[i].localScale = Vector3.one * (amount > 0 ? 1f : 0.7f);
            }
        }
    }
}
