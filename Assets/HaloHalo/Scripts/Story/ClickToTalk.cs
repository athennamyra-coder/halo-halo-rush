using UnityEngine;

namespace HaloHaloRush
{
    [RequireComponent(typeof(VillagerNpc))]
    public class ClickToTalk : ClickInteractable
    {
        VillagerNpc npc;

        void Awake()
        {
            npc = GetComponent<VillagerNpc>();
            hoverIcon = CursorIcon.Talk;
            range = npc.talkRadius;
        }

        protected override Collider BuildVolume(GameObject holder)
        {
            var fitter = GetComponent<CharacterHeightFitter>();
            float height = fitter ? fitter.targetHeight : 1.7f;
            var capsule = holder.AddComponent<CapsuleCollider>();
            capsule.direction = 1;
            capsule.radius = 0.5f;
            capsule.height = height + 0.7f;
            capsule.center = Vector3.up * capsule.height * 0.5f;
            return capsule;
        }

        protected override void OnClicked()
        {
            var story = StoryDirector.Instance;
            if (story) story.TalkTo(npc);
        }
    }
}
