using UnityEngine;

namespace HaloHaloRush
{
    [RequireComponent(typeof(Collider))]
    public class MessageTrigger : MonoBehaviour
    {
        public string conversationId;
        public bool important;
        public string prompt;
        public float promptTime = DirectionPrompt.DefaultTime;
        public bool once = true;
        public bool onlyForward = true;

        bool fired;

        void Start()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            if (fired && once) return;
            var kart = KartLookup.FromCollider(other);
            if (!kart) return;
            var manager = LevelManager.Instance;
            if (!manager || manager.State != RaceState.Racing) return;
            if (onlyForward && Vector3.Dot(kart.Rigidbody.linearVelocity, transform.forward) < -0.5f) return;
            fired = true;
            if (!string.IsNullOrEmpty(prompt)) DirectionPrompt.Show(prompt, promptTime);
            if (string.IsNullOrEmpty(conversationId)) return;
            // Zone messages (Tito Berto hints etc.) go to the phone through MessageService.
            MessageService.SendKey(conversationId, 0, important);
        }
    }
}
