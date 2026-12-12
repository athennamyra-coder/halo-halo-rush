using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HaloHaloRush
{
    public struct DialogueLine
    {
        public string speaker;
        public string text;
        public Transform speakerAnchor;
        public Sprite portrait;

        public DialogueLine(string speaker, string text, Transform speakerAnchor = null, Sprite portrait = null)
        {
            this.speaker = speaker;
            this.text = GameConstants.FillPlayer(text); // {player} -> the player's name (Nelar)
            this.speakerAnchor = speakerAnchor;
            this.portrait = portrait;
        }
    }

    public class DialogueUI : MonoBehaviour
    {
        public static readonly Vector2 BoxSize = new Vector2(1500f, 300f);
        public static readonly Vector2 PortraitSize = new Vector2(240f, 240f);
        public static readonly Vector2 NamePlateSize = new Vector2(320f, 56f);
        public const float BottomOffset = 0f;
        public const float TextSize = 34f;
        public const float TextMinSize = 28f;
        public const float TextMaxSize = 38f;
        public const float LineSpacing = 30f;
        public const int MaxLinesPerPage = 3;
        public const float CharactersPerSecond = 45f;

        readonly List<DialogueLine> lines = new List<DialogueLine>();
        Canvas canvas;
        RectTransform box;
        RectTransform textArea;
        Image portrait;
        RectTransform portraitFrame;
        RectTransform namePlate;
        TextMeshProUGUI nameText;
        TextMeshProUGUI bodyText;
        RectTransform nextIndicator;
        CanvasGroup nextGroup;
        CanvasGroup group;
        int index = -1;
        int page;
        float typed;
        int pageStart;
        int pageEnd;
        float inputDelay;
        float appear;
        Action onFinished;

        public static DialogueUI Instance { get; private set; }
        public bool IsOpen => index >= 0;
        public bool IsTyping => index >= 0 && pageStart + Mathf.FloorToInt(typed) < pageEnd;
        public Transform CurrentSpeaker => index >= 0 && index < lines.Count ? lines[index].speakerAnchor : null;

        public static DialogueUI Ensure()
        {
            if (Instance) return Instance;
            var canvas = UILayout.CreateCanvas("DialogueCanvas", 60);
            Instance = canvas.gameObject.AddComponent<DialogueUI>();
            Instance.canvas = canvas;
            Instance.Build(UILayout.SafeArea(canvas));
            return Instance;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Build(RectTransform safe)
        {
            box = UILayout.NewRect("DialogueBox", safe);
            UILayout.Place(box, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, BottomOffset), BoxSize);
            UILayout.Panel(box, UILayout.PanelColor, new Color(1f, 0.3f, 0.6f), 7f);
            var hitArea = box.GetComponent<Image>();
            if (hitArea) hitArea.raycastTarget = true;
            box.gameObject.AddComponent<DialogueClickAdvance>();
            group = box.gameObject.AddComponent<CanvasGroup>();
            group.interactable = true;
            group.blocksRaycasts = true;
            var layout = box.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(40, 40, 32, 32);
            layout.spacing = 24f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            portraitFrame = UILayout.NewRect("Portrait", box);
            var frameElement = portraitFrame.gameObject.AddComponent<LayoutElement>();
            frameElement.preferredWidth = PortraitSize.x;
            frameElement.preferredHeight = PortraitSize.y;
            frameElement.minWidth = PortraitSize.x;
            frameElement.minHeight = PortraitSize.y;
            UILayout.Panel(portraitFrame, new Color(1f, 0.86f, 0.55f), new Color(1f, 0.78f, 0.12f), 6f);
            var mask = portraitFrame.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;
            var portraitRect = UILayout.NewRect("Image", portraitFrame);
            UILayout.Stretch(portraitRect);
            portrait = portraitRect.gameObject.AddComponent<Image>();
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;

            textArea = UILayout.NewRect("TextArea", box);
            var areaElement = textArea.gameObject.AddComponent<LayoutElement>();
            areaElement.flexibleWidth = 1f;
            areaElement.preferredHeight = BoxSize.y - 64f;
            areaElement.minHeight = BoxSize.y - 64f;

            namePlate = UILayout.NewRect("NamePlate", textArea);
            UILayout.Place(namePlate, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(0f, 32f), NamePlateSize);
            UILayout.Panel(namePlate, new Color(0.56f, 0.3f, 0.9f), new Color(1f, 0.82f, 0.18f), 5f);
            nameText = UILayout.Text(namePlate, "Name", "", 28f, new Color(1f, 0.86f, 0.2f), TextAlignmentOptions.Center, true, true);
            UILayout.Stretch(nameText.rectTransform, 12f, 12f, 4f, 4f);
            nameText.enableAutoSizing = true;
            nameText.fontSizeMin = 20f;
            nameText.fontSizeMax = 28f;
            nameText.textWrappingMode = TextWrappingModes.NoWrap;

            bodyText = UILayout.Text(textArea, "Body", "", TextSize, UILayout.Ink, TextAlignmentOptions.TopLeft, false, false);
            var bodyRect = bodyText.rectTransform;
            bodyRect.anchorMin = new Vector2(0f, 1f);
            bodyRect.anchorMax = new Vector2(1f, 1f);
            bodyRect.pivot = new Vector2(0.5f, 1f);
            bodyRect.anchoredPosition = new Vector2(0f, -36f);
            bodyText.textWrappingMode = TextWrappingModes.Normal;
            bodyText.lineSpacing = LineSpacing;
            bodyText.enableAutoSizing = false;
            bodyText.fontSize = TextSize;
            bodyText.overflowMode = TextOverflowModes.Page;
            bodyRect.sizeDelta = new Vector2(0f, PageHeight(TextSize));

            nextIndicator = UILayout.NewRect("Next", textArea);
            UILayout.Place(nextIndicator, new Vector2(1f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(140f, 32f));
            var nextLayout = nextIndicator.gameObject.AddComponent<HorizontalLayoutGroup>();
            nextLayout.childAlignment = TextAnchor.MiddleRight;
            nextLayout.spacing = 6f;
            nextLayout.childControlWidth = true;
            nextLayout.childControlHeight = true;
            nextLayout.childForceExpandWidth = false;
            nextLayout.childForceExpandHeight = false;
            var triangle = UILayout.Icon(nextIndicator, "Triangle", MapSprites.Triangle, new Color(0.56f, 0.3f, 0.9f), new Vector2(18f, 18f));
            triangle.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            var nextLabel = UILayout.Text(nextIndicator, "Label", "Next", 22f, new Color(0.56f, 0.3f, 0.9f), TextAlignmentOptions.MidlineRight, true, false);
            nextLabel.textWrappingMode = TextWrappingModes.NoWrap;
            nextGroup = nextIndicator.gameObject.AddComponent<CanvasGroup>();
            box.gameObject.SetActive(false);
        }

        float PageHeight(float size)
        {
            float lineHeight = size * (1.2f + LineSpacing / 100f);
            return lineHeight * MaxLinesPerPage + size * 0.25f;
        }

        public void Play(IEnumerable<DialogueLine> script, Action finished)
        {
            lines.Clear();
            lines.AddRange(script);
            onFinished = finished;
            index = -1;
            appear = 0f;
            box.gameObject.SetActive(true);
            NextLine();
        }

        void NextLine()
        {
            index++;
            inputDelay = 0.15f;
            if (index >= lines.Count)
            {
                index = -1;
                box.gameObject.SetActive(false);
                var callback = onFinished;
                onFinished = null;
                callback?.Invoke();
                return;
            }
            var line = lines[index];
            nameText.text = line.speaker;
            namePlate.gameObject.SetActive(!string.IsNullOrEmpty(line.speaker));
            var sprite = line.portrait ? line.portrait : DialogueData.Instance ? DialogueData.Instance.PortraitFor(line.speaker) : null;
            portrait.sprite = sprite;
            portraitFrame.gameObject.SetActive(sprite != null);
            bodyText.text = line.text;
            bodyText.pageToDisplay = 1;
            bodyText.maxVisibleCharacters = 0;
            page = 0;
            LayoutRebuilder.ForceRebuildLayoutImmediate(box);
            bodyText.ForceMeshUpdate();
            BeginPage();
            GameAudio.Play(Sfx.Hover, 0.5f, 0.8f);
        }

        void BeginPage()
        {
            var info = bodyText.textInfo;
            typed = 0f;
            if (info.pageCount <= 0)
            {
                pageStart = 0;
                pageEnd = info.characterCount;
                return;
            }
            var pageInfo = info.pageInfo[Mathf.Clamp(page, 0, info.pageCount - 1)];
            pageStart = pageInfo.firstCharacterIndex;
            pageEnd = pageInfo.lastCharacterIndex + 1;
            bodyText.pageToDisplay = page + 1;
            bodyText.maxVisibleCharacters = pageStart;
        }

        public void SkipAll()
        {
            if (index < 0) return;
            index = lines.Count - 1;
            NextLine();
        }

        void Update()
        {
            if (index < 0) return;
            float dt = Time.unscaledDeltaTime;
            var parentRect = (RectTransform)box.parent;
            float width = Mathf.Min(BoxSize.x, parentRect.rect.width);
            if (!Mathf.Approximately(box.sizeDelta.x, width)) box.sizeDelta = new Vector2(width, BoxSize.y);
            appear = Mathf.MoveTowards(appear, 1f, dt * 5f);
            float eased = 1f - Mathf.Pow(1f - appear, 3f);
            group.alpha = eased;
            box.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, eased);

            int before = Mathf.FloorToInt(typed);
            int pageLength = pageEnd - pageStart;
            typed = Mathf.Min(pageLength, typed + CharactersPerSecond * dt);
            int after = Mathf.FloorToInt(typed);
            if (after > before && after % 3 == 0 && after < pageLength) GameAudio.Play(Sfx.Hover, 0.12f, 1.4f + UnityEngine.Random.value * 0.2f);
            bodyText.maxVisibleCharacters = pageStart + after;
            bool pageDone = after >= pageLength;
            nextGroup.alpha = pageDone ? 0.55f + Mathf.Sin(Time.unscaledTime * 6f) * 0.45f : 0f;

            inputDelay -= dt;
            if (inputDelay > 0f) return;
            bool advance = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.JoystickButton0);
            if (advance) Advance();
        }

        public void Advance()
        {
            if (index < 0 || inputDelay > 0f) return;
            inputDelay = 0.1f;
            int pageLength = pageEnd - pageStart;
            if (Mathf.FloorToInt(typed) < pageLength)
            {
                typed = pageLength;
                return;
            }
            if (page + 1 < bodyText.textInfo.pageCount)
            {
                page++;
                BeginPage();
                GameAudio.Play(Sfx.Hover, 0.4f, 1f);
                return;
            }
            NextLine();
        }
    }
}
