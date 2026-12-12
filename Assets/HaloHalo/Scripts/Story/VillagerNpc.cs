using UnityEngine;

namespace HaloHaloRush
{
    public class VillagerNpc : MonoBehaviour
    {
        public string displayName = "Taga-baryo";
        public bool isNena;
        public float talkRadius = 2.8f;
        public float faceRadius = 6f;
        public Transform promptAnchor;
        public Transform portrait;
        public Color shirtColor = Color.white;
        public Color shortsColor = Color.white;
        public int greetingIndex;

        Quaternion restRotation;
        float bob;
        StoryCharacter character;
        Quaternion facing;
        bool wasNear;

        public Vector3 Position => transform.position;

        void Start()
        {
            restRotation = transform.rotation;
            facing = restRotation;
            character = GetComponent<StoryCharacter>();
            var block = new MaterialPropertyBlock();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                string n = r.name.ToLowerInvariant();
                if (n.Contains("shirt"))
                {
                    r.GetPropertyBlock(block);
                    block.SetColor("_BaseColor", shirtColor);
                    r.SetPropertyBlock(block);
                }
                else if (n.Contains("shorts"))
                {
                    r.GetPropertyBlock(block);
                    block.SetColor("_BaseColor", shortsColor);
                    r.SetPropertyBlock(block);
                }
            }
        }

        void Update()
        {
            if (character) return;
            var manager = HubManager.Instance;
            if (!manager || !manager.Player) return;
            Vector3 toPlayer = manager.Player.transform.position - transform.position;
            toPlayer.y = 0f;
            bool near = toPlayer.magnitude < faceRadius;
            if (near && !wasNear && toPlayer.sqrMagnitude > 0.01f) facing = Quaternion.Euler(0f, Quaternion.LookRotation(toPlayer.normalized, Vector3.up).eulerAngles.y, 0f);
            if (!near) facing = restRotation;
            wasNear = near;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, 180f * Time.deltaTime);
            bob += Time.deltaTime;
        }
    }
}
