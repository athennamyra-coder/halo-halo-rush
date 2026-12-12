using UnityEngine;

namespace HaloHaloRush
{
    [RequireComponent(typeof(LevelEntrance))]
    public class ClickToEnter : ClickInteractable
    {
        LevelEntrance entrance;

        protected override Vector3 InteractionPoint => entrance.DoorPosition;
        protected override Vector3 RingPosition => entrance.DoorPosition;

        protected override bool CanInteract
        {
            get
            {
                if (!entrance || !entrance.IsActive) return false;
                if (entrance.IsSecret) return HubSave.SecretDiscovered;
                return entrance.kind != EntranceKind.Main || StorySave.EntranceDiscovered(entrance.levelNumber);
            }
        }

        void Awake()
        {
            entrance = GetComponent<LevelEntrance>();
            hoverIcon = CursorIcon.Hand;
            range = 4f;
            ringRadius = 1.1f;
        }

        protected override Collider BuildVolume(GameObject holder)
        {
            holder.transform.position = entrance.DoorPosition;
            holder.transform.rotation = transform.rotation;
            var box = holder.AddComponent<BoxCollider>();
            box.center = Vector3.up * 1.2f;
            box.size = new Vector3(2.4f, 2.6f, 1.2f);
            return box;
        }

        protected override void OnClicked()
        {
            var manager = HubManager.Instance;
            if (manager) manager.TryEnter(entrance, false);
        }
    }
}
