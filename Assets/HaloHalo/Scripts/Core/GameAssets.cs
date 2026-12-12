using TMPro;
using UnityEngine;

namespace HaloHaloRush
{
    [CreateAssetMenu(menuName = "Halo-Halo Rush/Game Assets", fileName = "HaloHaloAssets")]
    public class GameAssets : ScriptableObject
    {
        static GameAssets instance;

        public static GameAssets Instance
        {
            get
            {
                if (!instance) instance = Resources.Load<GameAssets>("HaloHaloAssets");
                return instance;
            }
        }

        [Header("Fonts")]
        public TMP_FontAsset titleFont;
        public TMP_FontAsset bodyFont;

        [Header("Audio")]
        public AudioClip menuMusic;
        public AudioClip raceMusic;
        public AudioClip countdownClip;
        public AudioClip goClip;
        public AudioClip pickupClip;
        public AudioClip checkpointClip;
        public AudioClip bonkClip;

        [Header("Ingredients")]
        public GameObject[] ingredientModels = new GameObject[IngredientInfo.Count];

        [Header("Effects")]
        public GameObject confettiPrefab;
        public Material particleSoft;
        public Material particleSpark;
        public Material particleLeaf;
        public Material dustMaterial;

        [Header("UI Materials")]
        public Material panelMaterial;
        public Material panelEdgeMaterial;
        public Material starGoldMaterial;
        public Material starEmptyMaterial;
        public Material lockMaterial;
        public Material flagStringMaterial;
        public Material[] flagMaterials;

        [Header("Hub")]
        public Material minimapMaterial;
        public Material fadeMaterial;
        public Material portalMaterial;
        public Material goldMaterial;
        public Texture2D[] roadPreviews = new Texture2D[5];
        public GameObject driverModel;
        public RuntimeAnimatorController driverController;

        public Texture2D RoadPreview(int level)
        {
            int index = level - 1;
            return roadPreviews != null && index >= 0 && index < roadPreviews.Length ? roadPreviews[index] : null;
        }

        public GameObject IngredientModel(Ingredient ingredient)
        {
            int index = (int)ingredient;
            if (ingredientModels == null || index >= ingredientModels.Length) return null;
            return ingredientModels[index];
        }
    }
}
