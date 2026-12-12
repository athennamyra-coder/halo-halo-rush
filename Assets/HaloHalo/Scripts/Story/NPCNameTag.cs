using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HaloHaloRush
{
    public class NPCNameTag : MonoBehaviour
    {
        public const float CanvasScale = 0.01f;
        public static readonly Vector2 TagSize = new Vector2(200f, 42f);

        public string displayName = "Taga-baryo";
        public float height = 2.15f;
        public float visibleDistance = 12f;
        public Color nameColor = new Color(1f, 0.86f, 0.2f);
        public Color plateColor = new Color(0.2f, 0.1f, 0.3f, 0.85f);

        Canvas canvas;
        RectTransform root;
        TextMeshProUGUI nameText;
        RectTransform prompt;
        CanvasGroup group;
        VillagerNpc npc;
        float alpha;

        public static NPCNameTag Attach(GameObject owner, string name, float height, Color nameColor)
        {
            var existing = owner.GetComponentInChildren<NPCNameTag>(true);
            if (existing) return existing;
            var go = new GameObject("NameTag");
            go.transform.SetParent(owner.transform, false);
            var tag = go.AddComponent<NPCNameTag>();
            tag.displayName = name;
            tag.height = height;
            tag.nameColor = nameColor;
            return tag;
        }

        void Start()
        {
            npc = GetComponentInParent<VillagerNpc>();
            transform.localPosition = Vector3.up * height;
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 5;
            root = (RectTransform)transform;
            root.sizeDelta = TagSize;
            root.localScale = Vector3.one * CanvasScale;
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            var plate = UILayout.NewRect("Plate", root);
            UILayout.Stretch(plate);
            var image = plate.gameObject.AddComponent<Image>();
            image.sprite = MapSprites.Rounded;
            image.type = Image.Type.Sliced;
            image.color = plateColor;
            image.raycastTarget = false;
            nameText = UILayout.Text(root, "Name", displayName, 28f, nameColor, TextAlignmentOptions.Center, true, true);
            UILayout.Stretch(nameText.rectTransform, 10f, 10f, 2f, 2f);
            nameText.enableAutoSizing = true;
            nameText.fontSizeMin = 14f;
            nameText.fontSizeMax = 28f;
            nameText.textWrappingMode = TextWrappingModes.NoWrap;
            var fitter = plate.gameObject.AddComponent<LayoutElement>();
            fitter.ignoreLayout = true;

            prompt = UILayout.NewRect("Prompt", root);
            UILayout.Place(prompt, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(200f, 30f));
            var promptImage = prompt.gameObject.AddComponent<Image>();
            promptImage.sprite = MapSprites.Rounded;
            promptImage.type = Image.Type.Sliced;
            promptImage.color = new Color(1f, 0.82f, 0.18f, 0.95f);
            promptImage.raycastTarget = false;
            var promptText = UILayout.Text(prompt, "Text", "E / Click: Kausapin", 20f, new Color(0.2f, 0.1f, 0.3f), TextAlignmentOptions.Center, true, false);
            UILayout.Stretch(promptText.rectTransform, 6f, 6f, 1f, 1f);
            promptText.enableAutoSizing = true;
            promptText.fontSizeMin = 12f;
            promptText.fontSizeMax = 20f;
            prompt.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (!canvas) return;
            var cam = Camera.main;
            if (!cam) return;
            var story = StoryDirector.Instance;
            bool busy = story && (story.Busy || story.InCutscene);
            float distance = Vector3.Distance(cam.transform.position, transform.position);
            bool show = !busy && distance <= visibleDistance;
            alpha = Mathf.MoveTowards(alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 5f);
            group.alpha = alpha;
            canvas.enabled = alpha > 0.01f;
            bool nearest = show && story && npc && story.NearestNpc == npc;
            if (prompt && prompt.gameObject.activeSelf != nearest) prompt.gameObject.SetActive(nearest);
            if (!canvas.enabled) return;
            Vector3 forward = cam.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(forward.normalized, Vector3.up);
        }
    }
}
