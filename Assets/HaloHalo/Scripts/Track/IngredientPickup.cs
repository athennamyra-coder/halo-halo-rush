using UnityEngine;

namespace HaloHaloRush
{
    public class IngredientPickup : MonoBehaviour
    {
        public Ingredient ingredient;
        public Transform model;
        public float spinSpeed = 120f;
        public float bobHeight = 0.25f;

        bool collected;
        Vector3 modelOrigin;
        float phase;

        public bool Collected => collected;

        void Start()
        {
            if (model) modelOrigin = model.localPosition;
            phase = Random.value * 10f;
        }

        public static IngredientPickup Spawn(Ingredient ingredient, Vector3 position, Transform parent)
        {
            var go = new GameObject("Ingredient_" + ingredient);
            go.transform.SetParent(parent, true);
            go.transform.position = position;
            var pickup = go.AddComponent<IngredientPickup>();
            pickup.ingredient = ingredient;
            var collider = go.AddComponent<SphereCollider>();
            collider.isTrigger = true;
            collider.radius = 2.25f;
            collider.center = Vector3.up * 1.25f;
            var assets = GameAssets.Instance;
            var prefab = assets ? assets.IngredientModel(ingredient) : null;
            if (prefab)
            {
                var visual = Instantiate(prefab, go.transform);
                visual.transform.localPosition = Vector3.up * 1.35f;
                visual.transform.localScale *= 1.75f;
                pickup.model = visual.transform;
            }
            var sparkle = ParticleFactory.IdleSparkle(go.transform, IngredientInfo.Color(ingredient));
            sparkle.transform.localPosition = Vector3.up * 1.35f;
            var sparkleShape = sparkle.shape;
            sparkleShape.radius *= 1.5f;
            return pickup;
        }

        void Update()
        {
            if (!model) return;
            model.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
            model.localPosition = modelOrigin + Vector3.up * Mathf.Sin(Time.time * 2.4f + phase) * bobHeight;
        }

        void OnTriggerEnter(Collider other)
        {
            TryCollect(other);
        }

        void OnTriggerStay(Collider other)
        {
            TryCollect(other);
        }

        void TryCollect(Collider other)
        {
            if (collected) return;
            if (!KartLookup.FromCollider(other)) return;
            var manager = LevelManager.Instance;
            if (!manager || !manager.CanCollect) return;
            collected = true;
            manager.HandleIngredientCollected(this);
            ParticleFactory.PickupBurst(model ? model.position : transform.position + Vector3.up, IngredientInfo.Color(ingredient));
            Destroy(gameObject);
        }
    }
}
