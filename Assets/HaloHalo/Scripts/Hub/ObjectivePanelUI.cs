using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HaloHaloRush
{
    public class ObjectivePanelUI : MonoBehaviour
    {
        public static readonly Vector2 PanelSize = new Vector2(560f, 220f);
        public const float TitleSize = 34f;
        public const float CounterSize = 24f;
        public const float ObjectiveSize = 26f;
        public const float ObjectiveMinSize = 22f;
        public const float DistanceSize = 24f;

        Canvas canvas;
        RectTransform panel;
        TextMeshProUGUI title;
        TextMeshProUGUI found;
        TextMeshProUGUI stars;
        TextMeshProUGUI objective;
        TextMeshProUGUI distance;
        Image arrow;
        Image starIcon;
        float pulse;

        public RectTransform Panel => panel;

        public static ObjectivePanelUI Create(Transform parent)
        {
            var canvas = UILayout.CreateCanvas("ObjectiveCanvas", 30, parent);
            var ui = canvas.gameObject.AddComponent<ObjectivePanelUI>();
            ui.canvas = canvas;
            ui.Build(UILayout.SafeArea(canvas));
            return ui;
        }

        void Build(RectTransform safe)
        {
            panel = UILayout.NewRect("LayuninPanel", safe);
            UILayout.Place(panel, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, PanelSize);
            UILayout.Panel(panel, UILayout.PanelColor, UILayout.PanelRim);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(28, 28, 22, 22);
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var header = UILayout.NewRect("Row1_Header", panel);
            var headerLayout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 10f;
            headerLayout.childAlignment = TextAnchor.MiddleLeft;
            headerLayout.childControlWidth = true;
            headerLayout.childControlHeight = true;
            headerLayout.childForceExpandWidth = false;
            headerLayout.childForceExpandHeight = false;
            header.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;
            title = UILayout.Text(header, "Title", "LAYUNIN", TitleSize, new Color(1f, 0.3f, 0.6f), TextAlignmentOptions.MidlineLeft, true, true);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            var titleElement = title.gameObject.AddComponent<LayoutElement>();
            titleElement.flexibleWidth = 1f;
            found = UILayout.Text(header, "Found", "Natuklasan 0/12", CounterSize, new Color(0.12f, 0.55f, 0.25f), TextAlignmentOptions.MidlineRight, true, false);
            found.textWrappingMode = TextWrappingModes.NoWrap;
            starIcon = UILayout.Icon(header, "StarIcon", MapSprites.Star, new Color(1f, 0.78f, 0.12f), new Vector2(26f, 26f));
            stars = UILayout.Text(header, "Stars", "0", CounterSize, new Color(0.75f, 0.5f, 0.05f), TextAlignmentOptions.MidlineRight, true, false);
            stars.textWrappingMode = TextWrappingModes.NoWrap;

            objective = UILayout.Text(panel, "Row2_Objective", "", ObjectiveSize, UILayout.Ink, TextAlignmentOptions.TopLeft, false, false);
            objective.textWrappingMode = TextWrappingModes.Normal;
            objective.lineSpacing = 10f;
            objective.maxVisibleLines = 3;
            objective.overflowMode = TextOverflowModes.Ellipsis;
            objective.enableAutoSizing = true;
            objective.fontSizeMin = ObjectiveMinSize;
            objective.fontSizeMax = ObjectiveSize;
            var objectiveElement = objective.gameObject.AddComponent<LayoutElement>();
            objectiveElement.preferredHeight = 94f;
            objectiveElement.minHeight = 94f;
            objectiveElement.flexibleHeight = 1f;

            var row3 = UILayout.NewRect("Row3_Distance", panel);
            var row3Layout = row3.gameObject.AddComponent<HorizontalLayoutGroup>();
            row3Layout.spacing = 8f;
            row3Layout.childAlignment = TextAnchor.MiddleLeft;
            row3Layout.childControlWidth = true;
            row3Layout.childControlHeight = true;
            row3Layout.childForceExpandWidth = false;
            row3Layout.childForceExpandHeight = false;
            row3.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;
            arrow = UILayout.Icon(row3, "Arrow", MapSprites.Arrow, new Color(0.56f, 0.3f, 0.9f), new Vector2(22f, 22f));
            distance = UILayout.Text(row3, "Distance", "", DistanceSize, new Color(0.45f, 0.22f, 0.75f), TextAlignmentOptions.MidlineLeft, true, false);
            distance.textWrappingMode = TextWrappingModes.NoWrap;
            distance.overflowMode = TextOverflowModes.Truncate;
            distance.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        }

        public void SetObjective(string text, bool changed)
        {
            objective.text = text;
            if (changed) pulse = 1f;
        }

        public void SetCounters(int itemsFound, int itemsTotal, int starCount)
        {
            found.text = "Natuklasan " + itemsFound + "/" + itemsTotal;
            stars.text = starCount.ToString();
        }

        public void SetDistance(string text, Vector3? direction, Transform viewer)
        {
            distance.text = text;
            bool show = !string.IsNullOrEmpty(text);
            arrow.gameObject.SetActive(show && direction.HasValue);
            if (direction.HasValue && viewer)
            {
                Vector3 local = viewer.InverseTransformDirection(direction.Value);
                float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -angle);
            }
        }

        public void SetVisible(bool visible)
        {
            if (canvas) canvas.enabled = visible;
        }

        void Update()
        {
            if (pulse <= 0f) return;
            pulse = Mathf.MoveTowards(pulse, 0f, Time.unscaledDeltaTime * 1.5f);
            panel.localScale = Vector3.one * (1f + Mathf.Sin(pulse * Mathf.PI * 3f) * 0.04f * pulse);
        }
    }
}
