using UnityEngine;

namespace HaloHaloRush
{
    public class ClickToDeliver : ClickInteractable
    {
        public Vector3 volumeCenter = new Vector3(0f, 1.3f, 0.75f);
        public Vector3 volumeSize = new Vector3(5.6f, 2.8f, 2.4f);
        public Vector3 frontOffset = new Vector3(0f, 0f, -1.2f);

        protected override Vector3 InteractionPoint => transform.TransformPoint(frontOffset);
        protected override Vector3 RingPosition => transform.TransformPoint(frontOffset);

        void Awake()
        {
            hoverIcon = CursorIcon.Hand;
            range = 3.2f;
            ringRadius = 1.4f;
        }

        protected override Collider BuildVolume(GameObject holder)
        {
            var box = holder.AddComponent<BoxCollider>();
            box.center = volumeCenter;
            box.size = volumeSize;
            return box;
        }

        protected override void OnClicked()
        {
            var story = StoryDirector.Instance;
            if (story && story.nena) story.TalkTo(story.nena);
        }
    }
}
